import bpy, math, struct
from pathlib import Path
from mathutils import Vector

root=Path.home()/'Downloads'/'KayKit_Character_Animations_1.1'/'KayKit_Character_Animations_1.1'/'Animations'/'gltf'/'Rig_Medium'
scene=bpy.context.scene
scene.render.fps=30
out=Path.home()/'SunnyRun'/'Assets'/'KayMotion.bytes'
data=bytearray()
for pack,clips in [('General',['Idle_A']),('MovementBasic',['Walking_A','Jump_Full_Short']),('MovementAdvanced',['Crouching','Sneaking'])]:
    before=set(bpy.data.actions)
    bpy.ops.import_scene.gltf(filepath=str(root/f'Rig_Medium_{pack}.glb'))
    rig=next(o for o in bpy.context.selected_objects if o.type=='ARMATURE')
    anim=rig.animation_data
    anim.use_nla=False
    for clip in clips:
        action=next(a for a in set(bpy.data.actions)-before if a.name.startswith(clip))
        anim.action=action
        anim.action_slot=action.slots[0]
        start,end=action.frame_range
        print(clip,start,end)
        for i in range(61):
            f=start+(end-start)*i/60
            scene.frame_set(int(f),subframe=f-int(f))
            def point(n):
                return rig.matrix_world@rig.pose.bones[n].head
            if i==0 and clip=='Idle_A':
                print([(b.name,tuple(round(x,3) for x in point(b.name))) for b in rig.pose.bones])
            for side in ['.l','.r']:
                def limb(a,b):return (point(b+side)-point(a+side)).normalized()
                upper=limb('upperarm','lowerarm')
                lower=limb('lowerarm','hand')
                thigh=limb('upperleg','lowerleg')
                shin=limb('lowerleg','foot')
                angles=[math.atan2(upper.y,-upper.z),upper.angle(lower),math.atan2(thigh.y,-thigh.z),thigh.angle(shin)]
                vals=[round(math.degrees(x),3) for x in angles]
                if i%15==0 and side=='.l': print(i,vals)
                data.extend(struct.pack('<4f',*vals))
out.write_bytes(data)
