import bpy
print("ENGINES:", [i.identifier for i in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items])
print("HAS_FBX:", hasattr(bpy.ops.export_scene, 'fbx'))
try:
    props = bpy.ops.export_scene.fbx.get_rna_type().properties
    for p in props:
        if p.identifier in ('axis_forward','axis_up','apply_unit_scale','apply_scale_options','mesh_smooth_type','colors_type','use_selection','object_types','use_mesh_modifiers','global_scale','bake_space_transform','use_triangles','color_attributes','use_vertex_colors','prioritize_active_color','add_leaf_bones','bake_anim'):
            vals = [e.identifier for e in p.enum_items] if p.type=='ENUM' else p.default if hasattr(p,'default') else '?'
            print("FBXOPT", p.identifier, p.type, vals)
except Exception as e:
    print("FBXERR", e)
print("CYCLES_DEV:", bpy.context.preferences.addons.get('cycles') is not None)
mesh = bpy.data.meshes.new("t")
print("CA types:", [e.identifier for e in bpy.types.ColorAttribute.bl_rna.properties['data_type'].enum_items] if 'data_type' in bpy.types.ColorAttribute.bl_rna.properties else 'n/a')
print("domains:", [e.identifier for e in bpy.types.ColorAttribute.bl_rna.properties['domain'].enum_items])
print("active_color_index" , hasattr(mesh.color_attributes,'active_color_index'), hasattr(mesh.color_attributes,'render_color_index'))
