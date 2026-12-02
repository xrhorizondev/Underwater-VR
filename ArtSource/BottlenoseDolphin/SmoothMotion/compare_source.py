import bpy,json,math
from pathlib import Path
from mathutils import Quaternion
P=Path('D:/GIT Project/Underwater-VR/ArtSource/BottlenoseDolphin');data=[]
for name,path in [('source',P/'source/dolphin_006_johnson_animation.blend'),('before',P.parents[1]/'.utmp/DolphinSmoothBackup/Bottlenose.fbx'),('after',P.parents[1]/'Assets/UnderwaterArt/BottlenoseDolphin/Bottlenose.fbx')]:
 if name=='source':bpy.ops.wm.open_mainfile(filepath=str(path))
 else:bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(path))
 rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE');a=rig.animation_data.action;start,end=a.frame_range;poses=[]
 for i in range(241):
  frame=start+(end-start)*i/240;bpy.context.scene.frame_set(int(frame),subframe=frame%1);poses.append({b.name:(rig.matrix_world@b.matrix).to_quaternion().copy() for b in rig.pose.bones})
 data.append((name,poses))
source=data[0][1];report={}
for name,poses in data[1:]:
 errors={}
 for bone in source[0]:
  errors[bone]=[]
  for i in range(241):
   src=source[i][bone]@source[0][bone].inverted();q=poses[i][bone]@poses[0][bone].inverted();dot=abs(src.dot(q));errors[bone].append(math.degrees(2*math.acos(min(1,dot))))
 report[name]={'maxAngularErrorDegrees':max(max(v) for v in errors.values()),'meanAngularErrorDegrees':sum(sum(v) for v in errors.values())/sum(len(v) for v in errors.values()),'perBoneMax':{n:max(v) for n,v in errors.items()}}
(P/'SmoothMotion/SourceMotionComparison.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2))
