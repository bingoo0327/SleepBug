import bpy, sys, json, os
from mathutils import Vector

argv = sys.argv
args = argv[argv.index("--") + 1:] if "--" in argv else []
path = args[0]
out_json = args[1] if len(args) > 1 else None

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=path)

def tri_count(mesh):
    mesh.calc_loop_triangles()
    return len(mesh.loop_triangles)

def world_bbox(obj):
    cs = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
    mn = Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs)))
    mx = Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs)))
    return mn, mx, mx - mn

report = {
    "file": path,
    "file_bytes": os.path.getsize(path),
    "blender": bpy.app.version_string,
    "objects": [],
    "materials": [],
    "images": [],
}
total_tris = 0
for obj in bpy.data.objects:
    e = {
        "name": obj.name,
        "type": obj.type,
        "parent": obj.parent.name if obj.parent else None,
        "location": [round(v, 4) for v in obj.location],
        "scale": [round(v, 4) for v in obj.scale],
    }
    if obj.type == 'MESH':
        me = obj.data
        t = tri_count(me)
        total_tris += t
        mn, mx, dim = world_bbox(obj)
        e.update({
            "mesh": me.name,
            "verts": len(me.vertices),
            "tris": t,
            "materials": [m.name if m else None for m in me.materials],
            "uv_layers": [u.name for u in me.uv_layers],
            "color_attrs": [ (a.name, a.domain, a.data_type) for a in me.color_attributes ],
            "bbox_min": [round(v, 4) for v in mn],
            "bbox_max": [round(v, 4) for v in mx],
            "bbox_dim": [round(v, 4) for v in dim],
        })
    report["objects"].append(e)

for mat in bpy.data.materials:
    md = {"name": mat.name, "use_nodes": mat.use_nodes, "node_types": [], "images": []}
    if mat.use_nodes:
        for n in mat.node_tree.nodes:
            md["node_types"].append(f"{n.bl_idname}:{n.name}")
            if n.bl_idname == 'ShaderNodeTexImage' and n.image:
                md["images"].append({"node": n.name, "image": n.image.name, "size": list(n.image.size), "packed": bool(n.image.packed_file)})
    report["materials"].append(md)

for img in bpy.data.images:
    report["images"].append({"name": img.name, "size": list(img.size), "packed": bool(img.packed_file), "filepath": img.filepath})

report["total_objects"] = len(bpy.data.objects)
report["total_tris"] = total_tris
report["scene_bbox"] = None
meshes = [o for o in bpy.data.objects if o.type == 'MESH']
if meshes:
    allc = []
    for o in meshes:
        allc += [o.matrix_world @ Vector(c) for c in o.bound_box]
    mn = [min(c[i] for c in allc) for i in range(3)]
    mx = [max(c[i] for c in allc) for i in range(3)]
    report["scene_bbox"] = {"min": [round(v,4) for v in mn], "max": [round(v,4) for v in mx],
                            "dim": [round(mx[i]-mn[i],4) for i in range(3)]}

txt = json.dumps(report, indent=2, ensure_ascii=False)
print("=== INSPECT " + path + " ===")
print(txt)
print("=== END ===")
if out_json:
    with open(out_json, "w", encoding="utf-8") as f:
        f.write(txt)
