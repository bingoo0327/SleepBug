import bpy, sys
from mathutils import Vector
args = sys.argv[sys.argv.index("--")+1:]
glb, out = args[0], args[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=glb)
ms=[o for o in bpy.data.objects if o.type=='MESH']
allc=[]
for o in ms: allc += [o.matrix_world @ Vector(c) for c in o.bound_box]
mn=Vector((min(c.x for c in allc),min(c.y for c in allc),min(c.z for c in allc)))
mx=Vector((max(c.x for c in allc),max(c.y for c in allc),max(c.z for c in allc)))
ctr=(mn+mx)/2; size=max((mx-mn).x,(mx-mn).y,(mx-mn).z)
sc=bpy.context.scene; sc.render.engine='BLENDER_WORKBENCH'
sc.display.shading.light='STUDIO'; sc.display.shading.color_type='MATERIAL'; sc.display.shading.show_cavity=True
sc.render.resolution_x=640; sc.render.resolution_y=640
sc.world=bpy.data.worlds.new("W"); sc.world.color=(0.9,0.9,0.95)
cd=bpy.data.cameras.new("C"); cam=bpy.data.objects.new("C",cd); sc.collection.objects.link(cam); sc.camera=cam
cd.type='ORTHO'; cd.ortho_scale=size*1.35
cam.location = ctr + Vector((size*3,0,0))
cam.rotation_euler = (cam.location-ctr).to_track_quat('Z','Y').to_euler()
sc.render.filepath=out; bpy.ops.render.render(write_still=True)
print("SIDE DONE")
