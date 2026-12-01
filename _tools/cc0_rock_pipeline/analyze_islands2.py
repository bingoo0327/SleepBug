import bpy, bmesh, sys, json, os, math, colorsys
from mathutils import Vector

argv = sys.argv
args = argv[argv.index("--") + 1:] if "--" in argv else []
glb, out_json = args[0], args[1]
prefix = args[2] if len(args) > 2 else None

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=glb)
meshes = [o for o in bpy.data.objects if o.type == 'MESH']
bpy.ops.object.select_all(action='DESELECT')
for o in meshes: o.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
if len(meshes) > 1:
    bpy.ops.object.join()
body = bpy.context.view_layer.objects.active
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.remove_doubles(threshold=1e-5)
bpy.ops.mesh.separate(type='LOOSE')
bpy.ops.object.mode_set(mode='OBJECT')

islands = [o for o in bpy.data.objects if o.type == 'MESH']
def tris(o):
    o.data.calc_loop_triangles()
    return len(o.data.loop_triangles)
islands.sort(key=tris, reverse=True)

report = {"file": glb, "island_count": len(islands), "islands": []}
for i, o in enumerate(islands):
    o.name = f"isl_{i:03d}"
    me = o.data
    cs = [o.matrix_world @ Vector(c) for c in o.bound_box]
    mn = [min(c[j] for c in cs) for j in range(3)]
    mx = [max(c[j] for c in cs) for j in range(3)]
    dim = [mx[j]-mn[j] for j in range(3)]
    bm = bmesh.new(); bm.from_mesh(me)
    bnd = sum(1 for e in bm.edges if e.is_boundary)
    bm.free()
    report["islands"].append({
        "index": i, "tris": tris(o), "verts": len(me.vertices), "faces": len(me.polygons),
        "bbox_min": [round(v,4) for v in mn], "bbox_max": [round(v,4) for v in mx],
        "dim": [round(v,4) for v in dim],
        "center": [round((mn[j]+mx[j])/2,4) for j in range(3)],
        "boundary_edges": bnd,
    })

n = len(islands)
for i, o in enumerate(islands):
    mat = bpy.data.materials.new(f"isl_{i:03d}")
    r,g,b = colorsys.hsv_to_rgb((i*0.61803398875) % 1.0, 0.8, 0.95)
    mat.diffuse_color = (r,g,b,1)
    o.data.materials.clear(); o.data.materials.append(mat)

print(json.dumps(report, indent=1, ensure_ascii=False))
with open(out_json, "w", encoding="utf-8") as f:
    json.dump(report, f, indent=2, ensure_ascii=False)

if prefix:
    allc = []
    for o in islands:
        allc += [o.matrix_world @ Vector(c) for c in o.bound_box]
    mn = Vector((min(c.x for c in allc), min(c.y for c in allc), min(c.z for c in allc)))
    mx = Vector((max(c.x for c in allc), max(c.y for c in allc), max(c.z for c in allc)))
    ctr=(mn+mx)/2; size=max((mx-mn).x,(mx-mn).y,(mx-mn).z)
    sc=bpy.context.scene; sc.render.engine='BLENDER_WORKBENCH'
    sc.display.shading.light='FLAT'; sc.display.shading.color_type='MATERIAL'
    sc.display.shading.show_cavity=True
    sc.render.resolution_x=900; sc.render.resolution_y=900
    sc.world=bpy.data.worlds.new("W"); sc.world.color=(0.15,0.15,0.18)
    cd=bpy.data.cameras.new("C"); cam=bpy.data.objects.new("C",cd)
    sc.collection.objects.link(cam); sc.camera=cam; cd.type='ORTHO'; cd.ortho_scale=size*1.15
    def look(o,t):
        o.rotation_euler=(o.location-t).to_track_quat('Z','Y').to_euler()
    for name,loc in {"top":ctr+Vector((0,0,size*3)),"tq":ctr+Vector((size*1.4,-size*1.4,size*0.9)),"front":ctr+Vector((0,-size*3,0))}.items():
        cam.location=loc; look(cam,ctr)
        sc.render.filepath=f"{prefix}_{name}.png"; bpy.ops.render.render(write_still=True)
print("DONE")
