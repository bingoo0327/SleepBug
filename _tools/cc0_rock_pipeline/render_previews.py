import bpy, sys, json, os, time, math
from mathutils import Vector

argv = sys.argv
args = argv[argv.index("--") + 1:] if "--" in argv else []
blend_path, outdir, obj_name, file_base, report_path = args[0:5]

t0 = time.time()
bpy.ops.wm.open_mainfile(filepath=blend_path)
sc = bpy.context.scene
obj = bpy.data.objects[obj_name]
me = obj.data
orig_mat = me.materials[0] if len(me.materials) else None

# render settings (match house style)
sc.render.engine = 'CYCLES'
sc.cycles.device = 'CPU'
sc.cycles.samples = 48
sc.cycles.use_denoising = True
sc.cycles.max_bounces = 6
sc.render.resolution_percentage = 100
sc.render.film_transparent = False
sc.render.image_settings.file_format = 'PNG'
sc.render.image_settings.color_mode = 'RGB'
sc.render.image_settings.color_depth = '8'
sc.render.image_settings.compression = 15
sc.view_settings.view_transform = 'Standard'
sc.view_settings.look = 'None'
sc.view_settings.exposure = 0.0
sc.view_settings.gamma = 1.0

def frame_info(cam, w, h):
    aw = cam.data.ortho_scale
    fit = cam.data.sensor_fit
    if fit == 'VERTICAL':
        half_h = aw / 2.0
        half_w = aw * (w / h) / 2.0
    elif fit == 'HORIZONTAL':
        half_w = aw / 2.0
        half_h = aw * (h / w) / 2.0
    else:
        if w >= h:
            half_w = aw / 2.0
            half_h = aw * (h / w) / 2.0
        else:
            half_h = aw / 2.0
            half_w = aw * (w / h) / 2.0
    inv = cam.matrix_world.inverted()
    xs, ys = [], []
    for v in me.vertices:
        p = inv @ (obj.matrix_world @ v.co)
        xs.append(p.x); ys.append(p.y)
    left = 0.5 + min(xs) / (2 * half_w)
    right = 0.5 + max(xs) / (2 * half_w)
    bottom = 0.5 + min(ys) / (2 * half_h)
    top = 0.5 + max(ys) / (2 * half_h)
    return {
        "resolution": [w, h],
        "ortho_scale": round(aw, 4),
        "sensor_fit": fit,
        "model_top_edge_from_bottom_pct": round(top * 100, 2),
        "model_top_margin_from_top_pct": round((1.0 - top) * 100, 2),
        "model_bottom_margin_from_bottom_pct": round(bottom * 100, 2),
        "model_left_pct": round(left * 100, 2),
        "model_right_pct": round(right * 100, 2),
        "left_margin_pct": round(left * 100, 2),
        "right_margin_pct": round((1.0 - right) * 100, 2),
        "left_margin_m": round(half_w + min(xs), 4),
        "right_margin_m": round(half_w - max(xs), 4),
        "top_margin_m": round((half_h - (max(ys))) , 4),
        "bottom_margin_m": round((half_h + min(ys)), 4),
    }

def bg_check(path):
    img = bpy.data.images.load(path, check_existing=False)
    w, h = img.size
    # byte PNG pixels come back as raw 8-bit values / 255 (no linearisation)
    px0 = list(img.pixels[0:4])
    idx = ((h - 1) * w + (w - 1)) * 4
    px1 = list(img.pixels[idx:idx + 4])
    bpy.data.images.remove(img)
    def rgb255(p):
        return [round(max(0.0, min(1.0, p[i])) * 255) for i in range(3)]
    return {"bottom_left_rgb": rgb255(px0), "top_right_rgb": rgb255(px1),
            "expected_rgb": [10, 20, 28]}

results = {}
def render_view(name, cam, w, h, mat=None):
    old = me.materials[0] if len(me.materials) else None
    if mat is not None:
        me.materials[0] = mat
    sc.camera = cam
    sc.render.resolution_x = w
    sc.render.resolution_y = h
    path = os.path.join(outdir, name + ".png")
    sc.render.filepath = path
    fi = frame_info(cam, w, h)
    t = time.time()
    bpy.ops.render.render(write_still=True)
    secs = time.time() - t
    if mat is not None:
        me.materials[0] = old
    d = {"file": path, "bytes": os.path.getsize(path), "render_seconds": round(secs, 2),
         "frame": fi, "background_pixel": bg_check(path)}
    results[name] = d
    print("[PREVIEW]", name, json.dumps(fi, ensure_ascii=False), "bg", d["background_pixel"], flush=True)

cam_front = bpy.data.objects["cam_front"]
cam_tq = bpy.data.objects["cam_threequarter"]
cam_portrait = bpy.data.objects["cam_portrait"]

render_view("preview_front", cam_front, 512, 512)
render_view("preview_threequarter", cam_tq, 512, 512)
render_view("preview_portrait", cam_portrait, 1080, 1920)

# ---------------------------------------------------------------- silhouette material
sil = bpy.data.materials.new("silhouette_preview")
sil.use_nodes = True
nt = sil.node_tree
nt.nodes.clear()
out = nt.nodes.new("ShaderNodeOutputMaterial"); out.location = (500, 0)
mix = nt.nodes.new("ShaderNodeMixShader"); mix.location = (300, 0)
bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled"); bsdf.location = (0, -150)
bsdf.inputs["Base Color"].default_value = (0.0, 0.0, 0.0, 1.0)
bsdf.inputs["Roughness"].default_value = 1.0
bsdf.inputs["Metallic"].default_value = 0.0
if "Specular IOR Level" in bsdf.inputs:
    bsdf.inputs["Specular IOR Level"].default_value = 0.0
em = nt.nodes.new("ShaderNodeEmission"); em.location = (0, 150)
em.inputs["Color"].default_value = (0.020, 0.045, 0.085, 1.0)
em.inputs["Strength"].default_value = 0.85
lw = nt.nodes.new("ShaderNodeLayerWeight"); lw.location = (-400, 200)
lw.inputs["Blend"].default_value = 0.5
ramp = nt.nodes.new("ShaderNodeValToRGB"); ramp.location = (-200, 200)
ramp.color_ramp.elements[0].position = 0.74
ramp.color_ramp.elements[0].color = (0, 0, 0, 1)
ramp.color_ramp.elements[1].position = 0.99
ramp.color_ramp.elements[1].color = (1, 1, 1, 1)
nt.links.new(lw.outputs["Facing"], ramp.inputs["Fac"])
nt.links.new(ramp.outputs["Color"], mix.inputs["Fac"])
nt.links.new(bsdf.outputs["BSDF"], mix.inputs[1])
nt.links.new(em.outputs["Emission"], mix.inputs[2])
nt.links.new(mix.outputs["Shader"], out.inputs["Surface"])

render_view("silhouette_portrait", cam_portrait, 1080, 1920, mat=sil)

report = {
    "blend": blend_path, "object": obj_name,
    "final_tris": len(me.loop_triangles) if (me.calc_loop_triangles() or True) else 0,
    "views": results,
    "total_seconds": round(time.time() - t0, 2),
}
with open(report_path, "w", encoding="utf-8") as f:
    json.dump(report, f, indent=2, ensure_ascii=False)
print("[PREVIEW] report", report_path, "total", report["total_seconds"], "s", flush=True)
