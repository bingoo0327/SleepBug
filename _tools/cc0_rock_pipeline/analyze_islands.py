import bpy, sys, json, os, math, colorsys
from mathutils import Vector

argv = sys.argv
args = argv[argv.index("--") + 1:] if "--" in argv else []
glb, out_json = args[0], args[1]
out_prefix = args[2] if len(args) > 2 else None

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=glb)

# find mesh objects
orig_meshes = [o for o in bpy.data.objects if o.type == 'MESH']
# apply transforms so island bboxes are in world space, then separate loose
bpy.ops.object.select_all(action='DESELECT')
for o in orig_meshes:
    o.select_set(True)
bpy.context.view_layer.objects.active = orig_meshes[0]
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bpy.ops.object.join()
body = bpy.context.view_layer.objects.active
body.name = "BODY"

bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.separate(type='LOOSE')
bpy.ops.object.mode_set(mode='OBJECT')

islands = [o for o in bpy.data.objects if o.type == 'MESH']
# sort by tri count desc for stable ids
def tris(o):
    o.data.calc_loop_triangles()
    return len(o.data.loop_triangles)
islands.sort(key=tris, reverse=True)

report = {"file": glb, "island_count": len(islands), "islands": []}
for i, o in enumerate(islands):
    o.name = f"island_{i:03d}"
    me = o.data
    t = tris(o)
    cs = [o.matrix_world @ Vector(c) for c in o.bound_box]
    mn = [min(c[j] for c in cs) for j in range(3)]
    mx = [max(c[j] for c in cs) for j in range(3)]
    dim = [mx[j]-mn[j] for j in range(3)]
    # boundary edges
    boundary = sum(1 for e in me.edges if e.is_boundary) if hasattr(me.edges[0], 'is_boundary') else -1
    report["islands"].append({
        "index": i, "name": o.name, "verts": len(me.vertices), "tris": t,
        "bbox_min": [round(v,4) for v in mn], "bbox_max": [round(v,4) for v in mx],
        "dim": [round(v,4) for v in dim],
        "center": [round((mn[j]+mx[j])/2,4) for j in range(3)],
    })

# assign distinct materials for visual island map
n = len(islands)
for i, o in enumerate(islands):
    mat = bpy.data.materials.new(f"isl_{i:03d}")
    r,g,b = colorsys.hsv_to_rgb((i*0.61803398875) % 1.0, 0.75, 0.9)
    mat.diffuse_color = (r,g,b,1)
    o.data.materials.clear()
    o.data.materials.append(mat)

print(json.dumps(report, indent=2, ensure_ascii=False))
with open(out_json, "w", encoding="utf-8") as f:
    json.dump(report, f, indent=2, ensure_ascii=False)

if out_prefix and len(islands) > 0:
    # overview render
    allc = []
    for o in islands:
        allc += [o.matrix_world @ Vector(c) for c in o.bound_box]
    mn = Vector((min(c.x for c in allc), min(c.y for c in allc), min(c.z for c in allc)))
    mx = Vector((max(c.x for c in allc), max(c.y for c in allc), max(c.z for c in allc)))
    ctr = (mn+mx)/2
    size = max((mx-mn).x, (mx-mn).y, (mx-mn).z)
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'FLAT'
    scene.display.shading.color_type = 'MATERIAL'
    scene.display.shading.show_cavity = True
    scene.render.resolution_x = 900
    scene.render.resolution_y = 900
    scene.world = bpy.data.worlds.new("W")
    scene.world.color = (0.15,0.15,0.18)
    cam_data = bpy.data.cameras.new("Cam"); cam = bpy.data.objects.new("Cam", cam_data)
    scene.collection.objects.link(cam); scene.camera = cam
    cam_data.type='ORTHO'; cam_data.ortho_scale = size*1.15
    def look_at(obj, target):
        d = obj.location - target
        obj.rotation_euler = d.to_track_quat('Z','Y').to_euler()
    views = {"top": ctr+Vector((0,0,size*3)), "tq": ctr+Vector((size*1.4,-size*1.4,size*0.9)),
             "front": ctr+Vector((0,-size*3,0))}
    for name, loc in views.items():
        cam.location = loc; look_at(cam, ctr)
        scene.render.filepath = f"{out_prefix}_{name}.png"
        bpy.ops.render.render(write_still=True)
print("ISLANDS DONE")
