# Run in Blender with Sunny_Portrait.blend loaded. Unity faces +Z.
import bpy, struct
from pathlib import Path
dest=Path(__file__).resolve().parent
graph=bpy.context.evaluated_depsgraph_get()
with (dest/'Sunny.bytes').open('wb') as out:
    def put(fmt,*args):out.write(struct.pack('<'+fmt,*args))
    for o in bpy.context.scene.objects:
        if o.type not in ('MESH','CURVE'):continue
        print(o.name,o.dimensions[:],o.bound_box[0][:])
        if o.type=='CURVE':
            # Retain a sample of strands as thicker ribbons for real-time use.
            step=6 if 'quiff' in o.name or 'crop' in o.name else 3
            verts=[];faces=[]
            for sp in list(o.data.splines)[::step]:
                points=list(sp.points)
                if len(points)>6:points=points[:-1:3]+[points[-1]]
                for i,a in enumerate(points):
                    x,y,z,_=a.co
                    r=o.data.bevel_depth*a.radius*step*.75
                    j=len(verts)
                    verts.extend([(x-r,y-r,z),(x+r,y+r,z),(x+r,y-r,z),(x-r,y+r,z)])
                    if i:
                        for k in [j,j+2]:
                            faces.extend([(k-4,k-3,k),(k,k-3,k+1),(k,k-3,k-4),(k+1,k-3,k)])
            put('ii',5,len(verts))
            for x,y,z in verts:put('5f',x*.1,(z+8.28)*.1,-y*.1,0,0)
            put('i',len(faces)*3)
            for tri in faces:put('3i',*tri)
            continue
        for m in o.modifiers:
            if m.type=='SUBSURF':m.levels=1 if 'portrait' in o.name else 0
        bpy.context.view_layer.update()
        obj=o.evaluated_get(graph);d=obj.to_mesh();d.calc_loop_triangles()
        for idx,mat in enumerate(d.materials):
            key={'Warm umber':0,'Espresso':1,'male_casualsuit01':2,'Ivory cotton':3,'shoes01':4}[mat.name]
            for node in mat.node_tree.nodes:
                if node.type=='TEX_IMAGE':(dest.parent/f'Tex{key}.png').write_bytes(node.image.packed_file.data)
            verts={};faces=[]
            for tri in d.loop_triangles:
                if tri.material_index!=idx:continue
                for l in tri.loops:
                    x,y,z=d.vertices[d.loops[l].vertex_index].co
                    uv=d.uv_layers.active.data[l].uv
                    point=(x*.1,(z+8.28)*.1,-y*.1,*uv)
                    faces.append(verts.setdefault(point,len(verts)))
            put('ii',key,len(verts))
            for pt in verts:put('5f',*pt)
            put('i',len(faces));put(str(len(faces))+'i',*faces)
        obj.to_mesh_clear()
