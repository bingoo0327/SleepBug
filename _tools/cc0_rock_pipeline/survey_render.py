import bpy, sys, math, os
from mathutils import Vector

argv = sys.argv
args = argv[argv.index("--") + 1:] if "--" in argv else []
glb, out_png = args[0], args[1]

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=glb)

meshes = [o for o in bpy.data.objects if o.type == 'MESH']
allc = []
for o in meshes:
    allc += [o.matrix_world @ Vector(c) for c in o.bound_box]
mn = Vector((min(c.x for c in allc), min(c.y for c in allc), min(c.z for c in allc)))
mx = Vector((max(c.x for c in allc), max(c.y for c in allc), max(c.z for c in allc)))
ctr = (mn + mx) / 2
size = max((mx - mn).x, (mx - mn).y, (mx - mn).z)

scene = bpy.context.scene
scene.render.engine = 'BLENDER_WORKBENCH'
scene.display.shading.light = 'STUDIO'
scene.display.shading.color_type = 'MATERIAL'
scene.display.shading.show_cavity = True
scene.display.shading.show_shadows = True
scene.render.resolution_x = 640
scene.render.resolution_y = 640
scene.render.film_transparent = False
scene.world = bpy.data.worlds.new("W")
scene.world.color = (0.9, 0.9, 0.95)

cam_data = bpy.data.cameras.new("Cam")
cam = bpy.data.objects.new("Cam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam
cam_data.type = 'ORTHO'
cam_data.ortho_scale = size * 1.35

def look_at(obj, target):
    d = obj.location - target
    obj.rotation_euler = d.to_track_quat('Z', 'Y').to_euler()

# three-quarter
cam.location = ctr + Vector((size*1.6, -size*1.6, size*0.75))
look_at(cam, ctr)
scene.render.filepath = out_png
bpy.ops.render.render(write_still=True)

# top view
cam.location = ctr + Vector((0, 0, size*3))
look_at(cam, ctr)
scene.render.filepath = out_png.replace(".png", "_top.png")
bpy.ops.render.render(write_still=True)

# side view
cam.location = ctr + Vector((0, -size*3, 0))
look_at(cam, ctr)
scene.render.filepath = out_png.replace(".png", "_side.png")
bpy.ops.render.render(write_still=True)
print("SURVEY DONE", out_png)
