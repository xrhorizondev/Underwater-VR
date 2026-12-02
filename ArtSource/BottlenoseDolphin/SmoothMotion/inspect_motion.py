import bpy,json,math
from pathlib import Path
P=Path('D:/GIT Project/Underwater-VR/ArtSource/BottlenoseDolphin');out=[]
for name,path in [('source',P/'source/dolphin_006_johnson_animation.blend'),('optimized',P/'Bottlenose_Optimized.blend'),('fbx',P.parents[1]/'Assets/UnderwaterArt/BottlenoseDolphin/Bottlenose.fbx')]:
 if name=='fbx':bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(path))
 else:bpy.ops.wm.open_mainfile(filepath=str(path))
 rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE');a=rig.animation_data.action;start,end=a.frame_range;poses=[]
 for i in range(121):
  frame=start+(end-start)*i/120;bpy.context.scene.frame_set(int(frame),subframe=frame%1);poses.append({b.name:list(b.matrix.to_quaternion()) for b in rig.pose.bones})
 out.append({'name':name,'range':list(a.frame_range),'fps':bpy.context.scene.render.fps,'poses':poses})
(P/'SmoothMotion/BoneMotion.json').write_text(json.dumps(out))
