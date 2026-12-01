import bpy, bmesh, sys, json, os, math, time
from mathutils import Vector, Matrix, noise

# ---------------------------------------------------------------- args
argv = sys.argv
args = argv[argv.index("--") + 1:] if "--" in argv else []
glb, outdir, obj_name, file_base, rot_deg, report_path = (
    args[0], args[1], args[2], args[3], float(args[4]), args[5])

TARGET_TRIS = 1400
MAX_TRIS = 1500
MIN_TRIS = 800
TARGET_H = 3.20
MAX_W = 2.40
BOTTOM_LEVEL = 0.300
TOP_LEVEL = 0.090
NOISE_AMP = 0.022

def log(*a):
    print("[BUILD]", *a, flush=True)

def tris_of(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)

def mesh_bounds(me, mat=None):
    xs = [v.co.x for v in me.vertices]
    ys = [v.co.y for v in me.vertices]
    zs = [v.co.z for v in me.vertices]
    return (min(xs), min(ys), min(zs)), (max(xs), max(ys), max(zs))

def obj_world_bounds(o):
    cs = [o.matrix_world @ Vector(c) for c in o.bound_box]
    mn = [min(c[j] for c in cs) for j in range(3)]
    mx = [max(c[j] for c in cs) for j in range(3)]
    return mn, mx, [mx[j] - mn[j] for j in range(3)]

def has_tex(mat):
    if not mat or not mat.use_nodes:
        return False
    return any(n.bl_idname == 'ShaderNodeTexImage' and n.image for n in mat.node_tree.nodes)

start = time.time()
warnings = []
report = {
    "source_glb": glb,
    "output_dir": outdir,
    "object_name": obj_name,
    "file_base": file_base,
    "blender": bpy.app.version_string,
    "rotation_z_deg": rot_deg,
}

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.unit_settings.system = 'METRIC'
sc.unit_settings.scale_length = 1.0
bpy.ops.import_scene.gltf(filepath=glb)

# ---------------------------------------------------------------- inspect
orig_objects = []
orig_tris = 0
for o in bpy.data.objects:
    d = {"name": o.name, "type": o.type,
         "parent": o.parent.name if o.parent else None}
    if o.type == 'MESH':
        me = o.data
        t = tris_of(o)
        orig_tris += t
        mn, mx, dim = obj_world_bounds(o)
        d.update({
            "mesh": me.name, "verts": len(me.vertices), "tris": t,
            "materials": [m.name if m else None for m in me.materials],
            "has_image_texture": any(has_tex(m) for m in me.materials),
            "uv_layers": [u.name for u in me.uv_layers],
            "bbox_min": [round(v, 4) for v in mn],
            "bbox_max": [round(v, 4) for v in mx],
            "bbox_dim": [round(v, 4) for v in dim],
        })
    orig_objects.append(d)
report["original_objects"] = orig_objects
report["original_object_count"] = len(bpy.data.objects)
report["original_mesh_object_count"] = sum(1 for o in bpy.data.objects if o.type == 'MESH')
report["original_tris"] = orig_tris
log("original objects:", len(bpy.data.objects), "tris:", orig_tris)
for d in orig_objects:
    log("  obj", d)

# ---------------------------------------------------------------- join / weld / split components
meshes = [o for o in bpy.data.objects if o.type == 'MESH']
bpy.ops.object.select_all(action='DESELECT')
for o in meshes:
    o.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
if len(meshes) > 1:
    bpy.ops.object.join()
main = bpy.context.view_layer.objects.active
bpy.ops.object.select_all(action='DESELECT')
main.select_set(True)
bpy.context.view_layer.objects.active = main
bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
# drop empties / non-mesh helpers
for o in list(bpy.data.objects):
    if o.type != 'MESH':
        bpy.data.objects.remove(o, do_unlink=True)

bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.remove_doubles(threshold=1e-5)
bpy.ops.mesh.separate(type='LOOSE')
bpy.ops.object.mode_set(mode='OBJECT')

comps = [o for o in bpy.data.objects if o.type == 'MESH']
comp_stats = []
for o in comps:
    mn, mx, dim = obj_world_bounds(o)
    comp_stats.append({
        "name": o.name, "tris": tris_of(o), "verts": len(o.data.vertices),
        "bbox_min": [round(v, 4) for v in mn], "bbox_max": [round(v, 4) for v in mx],
        "dim": [round(v, 4) for v in dim],
        "center": [round((mn[j] + mx[j]) / 2, 4) for j in range(3)],
    })
comp_stats.sort(key=lambda x: x["tris"], reverse=True)
log("components after weld:", len(comp_stats))
for i, c in enumerate(comp_stats):
    log(f"  comp{i:02d} tris={c['tris']} dim={c['dim']} min={c['bbox_min']}")

# main rock = biggest triangle count
main = max(comps, key=lambda o: tris_of(o))
main_tris = tris_of(main)
report["components"] = comp_stats
report["component_count"] = len(comp_stats)
report["kept_component_tris"] = main_tris

# label + delete the rest
scene_mn = [min(c["bbox_min"][j] for c in comp_stats) for j in range(3)]
scene_mx = [max(c["bbox_max"][j] for c in comp_stats) for j in range(3)]
scene_h = scene_mx[2] - scene_mn[2]
disc = max(comp_stats, key=lambda c: c["dim"][0] * c["dim"][1])
disc_area = disc["dim"][0] * disc["dim"][1]

def label(c):
    dx, dy, dz = c["dim"]
    if c["tris"] <= 5:
        return "碎片/退化三角 (debris sliver)"
    if c["name"] == disc["name"]:
        return "水面圆盘 (water disc)"
    if dx < 0.16 and dy < 0.16 and dz < 0.40:
        return "草叶/草簇 (grass blade/tuft)"
    if dz < 0.32 and dx * dy > 0.15 * disc_area:
        return "水环/涟漪 (water ring/ripple)"
    if dz < 0.65 and c["bbox_max"][2] > scene_mn[2] + 0.70 * scene_h:
        return "顶部苔草片 (moss/grass cap)"
    if max(dx, dy, dz) < 0.80:
        return "漂浮碎石/卵石 (loose pebble)"
    return "装饰岩块/杂物 (decoration rock)"

deleted = []
for o in comps:
    if o is main:
        continue
    st = next(c for c in comp_stats if c["name"] == o.name)
    st["label"] = label(st)
    deleted.append(st)
    bpy.data.objects.remove(o, do_unlink=True)

kept = next(c for c in comp_stats if c["name"] == main.name)
kept["label"] = "岩石主体 (main rock)"
report["kept_component"] = kept
report["deleted_components"] = deleted
report["deleted_component_count"] = len(deleted)
report["deleted_tris"] = sum(c["tris"] for c in deleted)
from collections import Counter
report["deleted_summary"] = dict(Counter(c["label"] for c in deleted))
log("deleted components:", len(deleted), report["deleted_summary"])

main.name = obj_name
main.data.name = obj_name
bpy.ops.object.select_all(action='DESELECT')
main.select_set(True)
bpy.context.view_layer.objects.active = main

# clean loose geometry
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.delete_loose(use_verts=True, use_edges=True, use_faces=False)
bpy.ops.object.mode_set(mode='OBJECT')

# ---------------------------------------------------------------- cap holes (open waterline / removed-vegetation holes)
def cap_holes(obj, cut_frac=0.05):
    me = obj.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    bm.edges.ensure_lookup_table()
    bm.faces.ensure_lookup_table()

    def boundary_loops():
        be = [e for e in bm.edges if e.is_boundary]
        unused = set(be)
        out = []
        while unused:
            e = unused.pop()
            loop = [e]
            stack = [e]
            while stack:
                cur = stack.pop()
                for v in cur.verts:
                    for le in v.link_edges:
                        if le in unused and le.is_boundary:
                            unused.remove(le)
                            loop.append(le)
                            stack.append(le)
            out.append(loop)
        return be, out

    def loop_verts(L):
        vs = set()
        for e in L:
            vs.update(e.verts)
        return vs

    def order_loop(L):
        eset = set(L)
        adj = {}
        for e in L:
            for v in e.verts:
                adj.setdefault(v, []).append(e)
        start = L[0].verts[0]
        order = [start]
        cur = start
        prev = None
        while True:
            nxt = None
            for e in adj.get(cur, []):
                if e is not prev and e in eset:
                    nxt = e
                    break
            if nxt is None:
                return None
            nv = nxt.other_vert(cur)
            if nv is start:
                return order if len(order) >= 3 else None
            order.append(nv)
            prev = nxt
            cur = nv
            if len(order) > len(L) + 4:
                return None

    # cut a clean horizontal base where the original model met the water disc
    zmin0 = min(v.co.z for v in bm.verts)
    zmax0 = max(v.co.z for v in bm.verts)
    zcut = zmin0 + cut_frac * (zmax0 - zmin0)
    geom = list(bm.verts) + list(bm.edges) + list(bm.faces)
    bmesh.ops.bisect_plane(bm, geom=geom, dist=1e-6,
                           plane_co=(0, 0, zcut), plane_no=(0, 0, 1),
                           clear_inner=True, clear_outer=False)
    bm.verts.ensure_lookup_table()
    bm.edges.ensure_lookup_table()
    bm.faces.ensure_lookup_table()

    boundary, loops = boundary_loops()
    if not boundary:
        bm.free()
        return {"boundary_edges": 0, "loops": 0, "new_faces": 0}

    zh = zmax0 - zmin0
    zmin_cut = min(v.co.z for v in bm.verts)
    cands = []
    for L in loops:
        vs = loop_verts(L)
        if min(v.co.z for v in vs) <= zmin_cut + 0.01 * max(zh, 1e-6):
            cands.append((len(L), L, vs))

    flat = None
    extrude_info = None
    side_faces = []
    if cands:
        cands.sort(key=lambda x: x[0], reverse=True)
        n, L, vs = cands[0]
        xs = [v.co.x for v in vs]; ys = [v.co.y for v in vs]
        flat = {"edges": n, "verts": len(vs),
                "xy_dim": [round(max(xs) - min(xs), 4), round(max(ys) - min(ys), 4)],
                "z_span": [round(min(v.co.z for v in vs), 4), round(max(v.co.z for v in vs), 4)]}
        # solid rock pedestal: drop the open bottom rim straight to the ground
        ret = bmesh.ops.extrude_edge_only(bm, edges=L)
        new_verts = [g for g in ret["geom"] if isinstance(g, bmesh.types.BMVert)]
        for v in new_verts:
            v.co.z = zmin0
        side_faces = [g for g in ret["geom"] if isinstance(g, bmesh.types.BMFace)]
        extrude_info = {"top_edges": n, "new_verts": len(new_verts),
                        "side_quads": len(side_faces)}
        bm.normal_update()
        bm.verts.ensure_lookup_table()
        bm.edges.ensure_lookup_table()
        bm.faces.ensure_lookup_table()
        boundary, loops = boundary_loops()

    centroid = Vector((0, 0, 0))
    for v in bm.verts:
        centroid += v.co
    centroid /= len(bm.verts)
    new_faces = []
    failed = []
    for L in sorted(loops, key=len, reverse=True):
        vs = order_loop(L)
        if not vs:
            failed.append(len(L))
            continue
        f = None
        try:
            f = bm.faces.new(vs)
        except ValueError:
            try:
                f = bm.faces.new(list(reversed(vs)))
            except ValueError:
                failed.append(len(L))
                continue
        new_faces.append(f)
    bm.normal_update()
    for f in side_faces + new_faces:
        c = f.calc_center_median()
        if f.normal.dot(c - centroid) < 0:
            f.normal_flip()
    bm.to_mesh(me)
    bm.free()
    me.update()
    return {"remaining_boundary_edges": len(boundary), "loops_at_fill": len(loops),
            "new_faces": len(new_faces), "failed_loops": failed,
            "cut_frac": cut_frac, "cut_z": round(zcut, 4),
            "bottom_flat": flat, "base_extrude": extrude_info}

pre_dec_tris = tris_of(main)
base_mesh = main.data.copy()

# ---------------------------------------------------------------- decimate then cap (capping after decimation keeps the cap intact)
def decimate_to(obj, ratio):
    mod = obj.modifiers.new("Decimate", 'DECIMATE')
    mod.decimate_type = 'COLLAPSE'
    mod.ratio = ratio
    mod.use_collapse_triangulate = True
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=mod.name)

attempts = []
final_tris = None
cap_info = None
target = 1450
for attempt in range(8):
    main.data = base_mesh.copy()
    ratio = target / pre_dec_tris
    decimate_to(main, ratio)
    dec_tris = tris_of(main)
    ci = cap_holes(main, cut_frac=0.05)
    mod = main.modifiers.new("Triangulate", 'TRIANGULATE')
    mod.quad_method = 'BEAUTY'
    mod.ngon_method = 'BEAUTY'
    mod.keep_custom_normals = False
    bpy.ops.object.modifier_apply(modifier=mod.name)
    cnt = tris_of(main)
    attempts.append({"attempt": attempt + 1, "target": target, "ratio": round(ratio, 6),
                     "decimated_tris": dec_tris, "cap_new_faces": ci.get("new_faces", 0),
                     "final_tris": cnt})
    log(f"  attempt {attempt+1} target={target} ratio={ratio:.6f} decimated={dec_tris} capped={cnt}")
    if MIN_TRIS <= cnt <= MAX_TRIS:
        final_tris = cnt
        cap_info = ci
        break
    if cnt > MAX_TRIS:
        target -= max(60, cnt - TARGET_TRIS)
    else:
        target += (TARGET_TRIS - cnt)
    if target < 400:
        break

if final_tris is None:
    raise RuntimeError("decimation+capping could not land in [800,1500]")
report["pre_decimation_tris"] = pre_dec_tris
report["decimation_attempts"] = attempts
report["decimation_ratio"] = attempts[-1]["ratio"]
report["hole_fill"] = cap_info
report["final_tris_after_cap"] = final_tris
log("hole fill:", cap_info)

# remove backup + orphans
if base_mesh.name in bpy.data.meshes:
    bpy.data.meshes.remove(base_mesh)
try:
    bpy.data.orphans_purge(do_recursive=True)
except Exception as e:
    warnings.append(f"orphans_purge: {e}")

me = main.data
# ---------------------------------------------------------------- strip UV / textures / custom normals
while len(me.uv_layers):
    me.uv_layers.remove(me.uv_layers[0])
try:
    bpy.context.view_layer.objects.active = main
    bpy.ops.mesh.customdata_custom_splitnormals_clear()
except Exception as e:
    warnings.append(f"clear custom normals: {e}")
    try:
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.mesh.customdata_custom_splitnormals_clear()
        bpy.ops.object.mode_set(mode='OBJECT')
    except Exception as e2:
        warnings.append(f"clear custom normals (edit): {e2}")

# ---------------------------------------------------------------- normalize
def normalize(me, rot_deg):
    (mnx, mny, mnz), (mxx, mxy, mxz) = mesh_bounds(me)
    me.transform(Matrix.Translation((-(mnx + mxx) / 2, -(mny + mxy) / 2, -mnz)))
    if abs(rot_deg) > 1e-9:
        me.transform(Matrix.Rotation(math.radians(rot_deg), 4, 'Z'))
    (mnx, mny, mnz), (mxx, mxy, mxz) = mesh_bounds(me)
    me.transform(Matrix.Translation((-(mnx + mxx) / 2, -(mny + mxy) / 2, -mnz)))
    (mnx, mny, mnz), (mxx, mxy, mxz) = mesh_bounds(me)
    h = mxz - mnz
    w = mxx - mnx
    d = mxy - mny
    s = min(TARGET_H / h, MAX_W / w)
    me.transform(Matrix.Scale(s, 4))
    (mnx, mny, mnz), (mxx, mxy, mxz) = mesh_bounds(me)
    me.transform(Matrix.Translation((-(mnx + mxx) / 2, -(mny + mxy) / 2, -mnz)))
    return s, h, w, d

scale, pre_h, pre_w, pre_d = normalize(me, rot_deg)
main.location = (0, 0, 0)
main.rotation_euler = (0, 0, 0)
main.scale = (1, 1, 1)
bpy.context.view_layer.update()
mn, mx, dim = obj_world_bounds(main)
report["normalization"] = {
    "uniform_scale": round(scale, 6),
    "pre_scale_h": round(pre_h, 4),
    "pre_scale_w": round(pre_w, 4),
    "pre_scale_d": round(pre_d, 4),
    "final_bbox_min": [round(v, 4) for v in mn],
    "final_bbox_max": [round(v, 4) for v in mx],
    "final_dim_xyz": [round(v, 4) for v in dim],
    "target_height": TARGET_H, "max_width": MAX_W,
}
log("normalized dim:", report["normalization"]["final_dim_xyz"])

# ---------------------------------------------------------------- vertex colors
height = dim[2]
col = me.color_attributes.new(name="Col", type='FLOAT_COLOR', domain='POINT')
# make it active / render
try:
    idx = me.color_attributes.find("Col")
    me.color_attributes.active_color_index = idx
    me.color_attributes.render_color_index = idx
except Exception as e:
    warnings.append(f"color attr active index: {e}")
    try:
        me.color_attributes.active_color = col
    except Exception as e2:
        warnings.append(f"color attr active: {e2}")

noise.seed_set(20261129)
rng_seed = 20261129
def hash01(x, y, z):
    v = math.sin(x * 127.1 + y * 311.7 + z * 74.7 + rng_seed * 0.0001) * 43758.5453
    return v - math.floor(v)

for i, v in enumerate(me.vertices):
    t = min(max(v.co.z / height, 0.0), 1.0)
    base = BOTTOM_LEVEL * (1.0 - t) + TOP_LEVEL * t
    n1 = noise.noise(v.co * 5.0)          # low frequency
    n2 = hash01(round(v.co.x, 4), round(v.co.y, 4), round(v.co.z, 4)) - 0.5
    level = base + NOISE_AMP * n1 + 0.010 * n2
    level = min(max(level, 0.056), 0.350)
    r = 0.90 * level
    g = 0.93 * level
    b = level
    col.data[i].color = (r, g, b, 1.0)

# report actual color range
cr = [col.data[i].color[0] for i in range(len(me.vertices))]
cg = [col.data[i].color[1] for i in range(len(me.vertices))]
cb = [col.data[i].color[2] for i in range(len(me.vertices))]
report["vertex_colors"] = {
    "name": "Col", "domain": "POINT", "data_type": "FLOAT_COLOR",
    "r_min": round(min(cr), 4), "r_max": round(max(cr), 4),
    "g_min": round(min(cg), 4), "g_max": round(max(cg), 4),
    "b_min": round(min(cb), 4), "b_max": round(max(cb), 4),
    "overall_min": round(min(min(cr), min(cg), min(cb)), 4),
    "overall_max": round(max(max(cr), max(cg), max(cb)), 4),
    "r_over_b": round(sum(cr) / sum(cb), 4),
    "g_over_b": round(sum(cg) / sum(cb), 4),
    "gradient": {"bottom": BOTTOM_LEVEL, "top": TOP_LEVEL, "noise_amp": NOISE_AMP},
}
log("vertex colors:", report["vertex_colors"])

# ---------------------------------------------------------------- material
for m in list(bpy.data.materials):
    bpy.data.materials.remove(m)
for img in list(bpy.data.images):
    if img.type != 'RENDER_RESULT':
        bpy.data.images.remove(img)

mat = bpy.data.materials.new(obj_name + "_mat")
mat.use_nodes = True
nt = mat.node_tree
nt.nodes.clear()
out = nt.nodes.new("ShaderNodeOutputMaterial"); out.location = (420, 0)
bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled"); bsdf.location = (120, 0)
vcol = nt.nodes.new("ShaderNodeVertexColor"); vcol.location = (-200, 0)
vcol.layer_name = "Col"
nt.links.new(vcol.outputs["Color"], bsdf.inputs["Base Color"])
nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
bsdf.inputs["Roughness"].default_value = 0.9
bsdf.inputs["Metallic"].default_value = 0.0
if "Specular IOR Level" in bsdf.inputs:
    bsdf.inputs["Specular IOR Level"].default_value = 0.25
me.materials.clear()
me.materials.append(mat)

# flat shading
for p in me.polygons:
    p.use_smooth = False
me.update()

# ---------------------------------------------------------------- final stats
final_tris = tris_of(main)
report["final_tris"] = final_tris
report["final_verts"] = len(me.vertices)
report["final_polys"] = len(me.polygons)
mn, mx, dim = obj_world_bounds(main)
report["final_bbox"] = {
    "min": [round(v, 4) for v in mn], "max": [round(v, 4) for v in mx],
    "dim": [round(v, 4) for v in dim],
}
report["uv_layers"] = [u.name for u in me.uv_layers]
report["images"] = [i.name for i in bpy.data.images if i.type != 'RENDER_RESULT']
report["materials"] = [m.name for m in bpy.data.materials]
report["smooth_faces"] = sum(1 for p in me.polygons if p.use_smooth)

if not (MIN_TRIS <= final_tris <= MAX_TRIS):
    raise RuntimeError(f"final tris out of range: {final_tris}")

# ---------------------------------------------------------------- export FBX
fbx_path = os.path.join(outdir, file_base + "_game.fbx")
bpy.ops.object.select_all(action='DESELECT')
main.select_set(True)
bpy.context.view_layer.objects.active = main
bpy.ops.export_scene.fbx(
    filepath=fbx_path,
    use_selection=True,
    object_types={'MESH'},
    axis_forward='-Z',
    axis_up='Y',
    apply_unit_scale=False,
    apply_scale_options='FBX_SCALE_NONE',
    bake_space_transform=False,
    use_mesh_modifiers=True,
    use_triangles=True,
    colors_type='LINEAR',
    prioritize_active_color=True,
    mesh_smooth_type='FACE',
    add_leaf_bones=False,
    bake_anim=False,
    use_custom_props=False,
    path_mode='AUTO',
    embed_textures=False,
    global_scale=1.0,
)
log("exported fbx", fbx_path, os.path.getsize(fbx_path), "bytes")

# ---------------------------------------------------------------- preview rig (house style)
def look_at(obj, target):
    d = obj.location - target
    obj.rotation_euler = d.to_track_quat('Z', 'Y').to_euler()

world = bpy.data.worlds.new("World")
world.use_nodes = True
bgn = world.node_tree.nodes.get("Background")
# 0x0A141C in linear
bgn.inputs["Color"].default_value = (0.00303527, 0.00699541, 0.01161224, 1.0)
bgn.inputs["Strength"].default_value = 1.0
sc.world = world

def add_light(name, loc, energy, size, color, target):
    ld = bpy.data.lights.new(name, 'AREA')
    ld.energy = energy
    ld.size = size
    ld.color = color
    lo = bpy.data.objects.new(name, ld)
    sc.collection.objects.link(lo)
    lo.location = loc
    look_at(lo, target)
    return lo

target = Vector((0, 0, dim[2] / 2))
add_light("key_light", (-3.0, -4.0, 5.0), 500.0, 5.0, (1.0, 0.98, 0.95), target)
add_light("fill_light", (4.5, -3.0, 2.0), 140.0, 4.0, (0.88, 0.94, 1.0), target)
add_light("rim_light", (1.0, 5.0, 4.5), 550.0, 3.0, (0.80, 0.90, 1.0), target)

def add_camera(name, loc, target, ortho, sensor_fit='AUTO'):
    cd = bpy.data.cameras.new(name)
    cd.type = 'ORTHO'
    cd.ortho_scale = ortho
    cd.sensor_fit = sensor_fit
    co = bpy.data.objects.new(name, cd)
    sc.collection.objects.link(co)
    co.location = loc
    look_at(co, target)
    return co

cz = dim[2] / 2
cam_front = add_camera("cam_front", (0, -6, cz), Vector((0, 0, cz)), 3.90)
cam_tq = add_camera("cam_threequarter", (4.2426, -4.2426, cz), Vector((0, 0, cz)), 3.90)
cam_portrait = add_camera("cam_portrait", (0, -6, 2.52), Vector((0, 0, 2.52)), 5.33, 'VERTICAL')
sc.camera = cam_front

# fit the three-quarter camera so a deep model is not cropped
bpy.context.view_layer.update()
def projected_fit(cam):
    inv = cam.matrix_world.inverted()
    xs, ys = [], []
    for v in me.vertices:
        p = inv @ (main.matrix_world @ v.co)
        xs.append(p.x); ys.append(p.y)
    return max(max(xs) - min(xs), max(ys) - min(ys))
cam_tq.data.ortho_scale = max(3.90, projected_fit(cam_tq) * 1.12)
report["preview_cameras"] = {
    "front_ortho": round(cam_front.data.ortho_scale, 4),
    "threequarter_ortho": round(cam_tq.data.ortho_scale, 4),
    "portrait_ortho": round(cam_portrait.data.ortho_scale, 4),
}

# render defaults (previews)
sc.render.engine = 'CYCLES'
sc.cycles.device = 'CPU'
sc.cycles.samples = 48
sc.cycles.use_denoising = True
sc.render.resolution_x = 512
sc.render.resolution_y = 512
sc.render.resolution_percentage = 100
sc.render.image_settings.file_format = 'PNG'
sc.render.image_settings.color_mode = 'RGB'
sc.render.image_settings.color_depth = '8'
sc.render.film_transparent = False
sc.view_settings.view_transform = 'Standard'
sc.view_settings.look = 'None'
sc.view_settings.exposure = 0.0
sc.view_settings.gamma = 1.0

blend_path = os.path.join(outdir, file_base + "_game.blend")
bpy.ops.wm.save_as_mainfile(filepath=blend_path)
log("saved blend", blend_path, os.path.getsize(blend_path), "bytes")

# ---------------------------------------------------------------- report
report["paths"] = {
    "fbx": fbx_path, "fbx_bytes": os.path.getsize(fbx_path),
    "blend": blend_path, "blend_bytes": os.path.getsize(blend_path),
}
report["warnings"] = warnings
report["build_seconds"] = round(time.time() - start, 2)
with open(report_path, "w", encoding="utf-8") as f:
    json.dump(report, f, indent=2, ensure_ascii=False)
log("build report:", report_path)
log("DONE in", report["build_seconds"], "s")
