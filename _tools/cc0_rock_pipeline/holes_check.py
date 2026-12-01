import bpy, bmesh, sys, json
args = sys.argv[sys.argv.index("--")+1:]
bpy.ops.wm.open_mainfile(filepath=args[0])
obj = [o for o in bpy.data.objects if o.type=='MESH'][0]
me=obj.data
bm=bmesh.new(); bm.from_mesh(me)
bm.verts.ensure_lookup_table(); bm.edges.ensure_lookup_table()
bedges=[e for e in bm.edges if e.is_boundary]
print("boundary edges", len(bedges), "verts", bm.verts.__len__(), "faces", len(bm.faces))
# group into loops via linked boundary edges
unused=set(bedges); loops=[]
while unused:
    e=unused.pop(); loop=[e]; stack=[e]
    while stack:
        cur=stack.pop()
        for v in cur.verts:
            for le in v.link_edges:
                if le in unused and le.is_boundary:
                    unused.remove(le); loop.append(le); stack.append(le)
    loops.append(loop)
print("boundary loops", len(loops))
for i,L in enumerate(sorted(loops,key=len,reverse=True)[:20]):
    vs=set()
    for e in L: vs.update(e.verts)
    xs=[v.co.x for v in vs]; ys=[v.co.y for v in vs]; zs=[v.co.z for v in vs]
    print(f"loop{i} edges={len(L)} verts={len(vs)} x=({min(xs):.3f},{max(xs):.3f}) y=({min(ys):.3f},{max(ys):.3f}) z=({min(zs):.3f},{max(zs):.3f})")
bm.free()
