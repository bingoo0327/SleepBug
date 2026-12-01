import bpy, json
print("SCENE engine", bpy.context.scene.render.engine)
print("VT", bpy.context.scene.view_settings.view_transform, "look", bpy.context.scene.view_settings.look, "exposure", bpy.context.scene.view_settings.exposure)
print("WORLD", bpy.context.scene.world.name if bpy.context.scene.world else None)
if bpy.context.scene.world and bpy.context.scene.world.use_nodes:
    for n in bpy.context.scene.world.node_tree.nodes:
        if n.bl_idname=='ShaderNodeBackground':
            print("WORLD BG", list(n.inputs['Color'].default_value), n.inputs['Strength'].default_value)
for o in bpy.data.objects:
    print("OBJ", o.name, o.type, o.location[:], o.rotation_euler[:], o.scale[:])
    if o.type=='MESH':
        me=o.data
        print("  mesh", me.name, "verts", len(me.vertices), "polys", len(me.polygons), "uv", [u.name for u in me.uv_layers])
        print("  colors", [(c.name,c.domain,c.data_type) for c in me.color_attributes], "active", me.color_attributes.active_color.name if me.color_attributes.active_color else None)
        for m in me.materials:
            print("  MAT", m.name)
            if m.use_nodes:
                for n in m.node_tree.nodes: print("   node", n.bl_idname, n.name, [ (i.name, list(i.default_value) if hasattr(i.default_value,'__len__') else i.default_value) for i in n.inputs if i.name in ('Base Color','Roughness','Metallic','Strength','Color','Emission Color')])
                for l in m.node_tree.links: print("   link", l.from_node.name, l.from_socket.name, "->", l.to_node.name, l.to_socket.name)
    if o.type=='LIGHT':
        l=o.data
        print("  LIGHT", l.type, l.energy, l.size if hasattr(l,'size') else '', list(l.color))
    if o.type=='CAMERA':
        c=o.data
        print("  CAM", c.type, c.ortho_scale, c.sensor_fit, o.location[:], o.rotation_euler[:])
print("IMAGES", [i.name for i in bpy.data.images])
print("MATERIALS", [m.name for m in bpy.data.materials])
