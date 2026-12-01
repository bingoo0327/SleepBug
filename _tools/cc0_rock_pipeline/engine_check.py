import bpy
sc = bpy.context.scene
for eng in ['CYCLES','BLENDER_EEVEE','BLENDER_WORKBENCH']:
    try:
        sc.render.engine = eng
        print("OK", eng)
    except Exception as e:
        print("FAIL", eng, e)
sc.render.engine='CYCLES'
print("cycles device enum:", [i.identifier for i in bpy.types.CyclesRenderSettings.bl_rna.properties['device'].enum_items])
print("view transforms:", [i.identifier for i in bpy.types.ColorManagedViewSettings.bl_rna.properties['view_transform'].enum_items][:12])
