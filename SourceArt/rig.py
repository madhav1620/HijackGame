import bpy,struct
from pathlib import Path
from mathutils import Vector,Quaternion

scene=bpy.context.scene
geo=[o for o in scene.objects if o.type in ('MESH','CURVE')]
arm=bpy.data.armatures.new('Sunny fitted skeleton')
rig=bpy.data.objects.new('Sunny | KayKit retarget',arm)
scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active=rig
rig.select_set(True)
names=['hips','spine','upperleg.r','lowerleg.r','foot.r','upperarm.r','lowerarm.r',
       'upperleg.l','lowerleg.l','foot.l','upperarm.l','lowerarm.l','hand.r','hand.l','head','fingers.r','fingers.l']
names.extend(['thumb.r','thumb.l'])
parents=[-1,0,0,2,3,1,5,0,7,8,1,10,6,11,1,12,13,12,13]
positions=[(0,.93,0),(0,.93,0)]
for s in [-1,1]:
    positions.extend([(s*.096,.93,0),(s*.15,.455,0),(s*.186,.1,0),(s*.238,1.424,0),(s*.392,1.199,.051)])
positions.extend([(-.485,1.093,.203),(.485,1.093,.203),(0,1.49,.035),(-.529,1.023,.276),(.529,1.023,.276)])
positions.extend([(-.48,1.06,.245),(.48,1.06,.245)])
def point(x,y,z):return Vector((10*x,-10*z,10*y-8.28))
bpy.ops.object.mode_set(mode='EDIT')
for i,name in enumerate(names):
    bone=arm.edit_bones.new(name)
    bone.head=point(*positions[i])
    child={1:14,2:3,3:4,5:6,6:12,7:8,8:9,10:11,11:13,12:15,13:16}.get(i)
    if child:bone.tail=point(*positions[child])
    else:bone.tail=bone.head+Vector((0,-1.5,-.45) if i in [4,9] else (0,-.9,-.32) if i>=15 else (0,0,2.4 if i==14 else .78))
    if i:bone.parent=arm.edit_bones[names[parents[i]]]
bpy.ops.object.mode_set(mode='OBJECT')

def weights(x,y,z):
    j=2 if x<0 else 7
    hand=12 if x<0 else 13
    x=abs(x)
    if y>1.46 and x<.13:return 1,14,(y-1.46)/.062
    if y>.78 and x>max(.209,.239+(1.36-y)*.36):
        if x<.32:return 1,j+3,(x-.21)/.108
        if x<.506 and z>.224:return hand,hand+5,min((z-.224)/.055,(.506-x)/.032)
        if z>.245 and x>.49:return hand,hand+3,(z-.245)/.054
        if z>.135:return j+4,hand,(z-.142)/.093
        return j+3,j+4,((x-.392)*.48+(1.199-y)*.67+(z-.051)*.56+.065)/.13
    if y>.905:return 0,1,(y-.905)/.18
    if y>.75:return j,0,(y-.75)/.155
    if y>.3:return j+1,j,(y-.38)/.15
    return j+2,j+1,(y-.085)/.08

for obj in geo:
    if obj.type=='CURVE':
        world=obj.matrix_world.copy()
        obj.parent=rig
        obj.parent_type='BONE'
        obj.parent_bone='head'
        bpy.context.view_layer.update()
        obj.matrix_world=world
        continue
    groups=[obj.vertex_groups.new(name=n) for n in names]
    for v in obj.data.vertices:
        x,z,y=v.co
        a,b,t=weights(x*.1,(y+8.28)*.1,-z*.1)
        t=min(1,max(0,t))
        t=t*t*(3-2*t)
        if t<1:groups[a].add([v.index],1-t,'REPLACE')
        if t>0:groups[b].add([v.index],t,'REPLACE')
    mod=obj.modifiers.new('Sunny skin','ARMATURE')
    mod.object=rig
    obj.modifiers.move(len(obj.modifiers)-1,0)

preview=Path.home()/'SunnyRun'/'RigPreview.bin'
frames=list(struct.iter_unpack('<79f',preview.read_bytes()))
assert len(frames)==710
scene.render.fps=60
scene.frame_start=1
scene.frame_end=61
rig.animation_data_create()
for label,start,end in [('Walk',24,85),('Crouch',87,120),('Right corner',132,218),('Left crouched corner',232,318),('Low cover',330,380),('Jump',420,490),('Idle',500,705)]:
    act=bpy.data.actions.new(label)
    act.use_fake_user=True
    rig.animation_data.action=act
    previous={}
    for frame,row in enumerate(frames[start:end],1):
        for i,name in enumerate(names):
            p=rig.pose.bones[name]
            basis=p.bone.matrix_local.to_quaternion()
            if i==0:
                p.location=basis.inverted()@(point(*row[:3])-point(*positions[0]))
                p.keyframe_insert('location',frame=frame)
            x,y,z,w=row[3+i*4:7+i*4]
            q=basis.inverted()@Quaternion((w,x,-z,y))@basis
            if i in previous and q.dot(previous[i])<0:q.negate()
            previous[i]=q
            p.rotation_quaternion=q
            p.keyframe_insert('rotation_quaternion',frame=frame)
rig.animation_data.action=bpy.data.actions['Walk']
scene.frame_set(1)
dest=Path.home()/'finished product'/'models'/'protagonistic'/'Sunny_Rigged.blend'
bpy.ops.wm.save_as_mainfile(filepath=str(dest))
