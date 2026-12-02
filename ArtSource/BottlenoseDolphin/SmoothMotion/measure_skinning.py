import bpy,json
from pathlib import Path
P=Path('D:/GIT Project/Underwater-VR/ArtSource/BottlenoseDolphin');bpy.ops.wm.open_mainfile(filepath=str(P/'Bottlenose_Optimized.blend'));s=bpy.context.scene;o=next(o for o in s.objects if o.type=='MESH');mod=next(m for m in o.modifiers if m.type=='ARMATURE');report=[]
for frame in range(1,32):
 s.frame_set(frame);poses=[]
 for dq in [True,False]:
  mod.use_deform_preserve_volume=dq;bpy.context.view_layer.update();ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get());m=ev.to_mesh();poses.append([v.co.copy() for v in m.vertices]);ev.to_mesh_clear()
 dist=[(a-b).length for a,b in zip(*poses)];report.append({'frame':frame,'maxError':max(dist),'meanError':sum(dist)/len(dist)})
(P/'SmoothMotion/SkinningDifference.json').write_text(json.dumps(report,indent=2));print('SKINNING_ERROR_MAX',max(x['maxError'] for x in report))
