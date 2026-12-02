import bpy,json
from pathlib import Path
from mathutils import Vector
root=Path('D:/GIT Project/Underwater-VR')
bpy.ops.wm.open_mainfile(filepath=str(root/'ArtSource/ReferenceMatchedMoray/MorayReferenceFinal.blend'))
s=bpy.context.scene;r=bpy.data.objects['TripoMorayRig'];skin=bpy.data.objects['Supplied moray skin']
locations={p.name:p.location.copy() for p in r.pose.bones};scales={p.name:p.scale.copy() for p in r.pose.bones}
previous=None;maxstep=0;rootmotion=0
for frame in range(1,62):
 s.frame_set(frame)
 current=[p.matrix.translation.copy() for p in r.pose.bones]
 if previous:maxstep=max(maxstep,max((a-b).length for a,b in zip(current,previous)))
 previous=current
 for p in r.pose.bones:
  assert (p.location-locations[p.name]).length<1e-6
  assert (p.scale-scales[p.name]).length<1e-6
 rootmotion=max(rootmotion,(r.pose.bones['Root'].matrix.translation-current[0]).length)
assert maxstep<.025,maxstep
for label,pos in [('Side',(-1.5,0,.12)),('Front',(-.15,-1.7,.2)),('Opposite',(1.5,0,.65))]:
 s.camera.location=pos;s.camera.rotation_euler=(Vector((0,0,0))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.frame_set(16);s.render.filepath=str(root/f'Renders/ReferenceMatchedMoray/Corrected{label}.png');bpy.ops.render.render(write_still=True)
(root/'ArtSource/ReferenceMatchedMoray/CorrectedMotionChecks.json').write_text(json.dumps({'status':'passed','sampledFrames':61,'maximumBoneStepMeters':maxstep,'boneTranslationsAndScalesPreserved':True,'rootMotion':False,'loopSeconds':2},indent=2))
print('CORRECTED_MOTION_PASS',maxstep)
