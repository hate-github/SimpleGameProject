# Рывки внутри клипов: какая кость за один кадр поворачивается больше чем на 22° (24.12.2026).
#   blender -b --factory-startup -P рывки_клипов.py -- <папка с fbx, путь латиницей>
# Шаг, удар и бросок дают 23–55° — это их скорость; у разговора и жеста больше 25° быть не должно.
import bpy,sys,math,os
д=sys.argv[-1]
for f in sorted(os.listdir(д)):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(д,f))
    a=[o for o in bpy.context.scene.objects if o.type=='ARMATURE'][0]; act=a.animation_data.action
    cur=[]
    try: cur=list(act.fcurves)
    except AttributeError:
        for l in act.layers:
            for st in l.strips:
                for cb in st.channelbags: cur+=list(cb.fcurves)
    к={}
    for c in cur:
        if 'rotation_quaternion' in c.data_path: к.setdefault(c.data_path.split('"')[1].split(':')[-1],{})[c.array_index]=c
    f0,f1=[int(x) for x in act.frame_range]; пл=[]
    import mathutils
    for n,c in к.items():
        if len(c)<4: continue
        п=None
        for i in range(f0,f1+1):
            q=mathutils.Quaternion([c[j].evaluate(i) for j in range(4)]).normalized()
            if п:
                у=math.degrees(п.rotation_difference(q).angle); у=min(у,360-у)
                if у>22: пл.append((i,n,round(у)))
            п=q
    print('W',f,f1-f0,len(пл),sorted(пл,key=lambda x:-x[2])[:4])
