import bpy,json,math
from pathlib import Path
from collections import Counter
P=Path('D:/GIT Project/Underwater-VR/ArtSource/BottlenoseDolphin');bpy.ops.wm.open_mainfile(filepath=str(P/'Bottlenose_Optimized.blend'));o=next(o for o in bpy.context.scene.objects if o.type=='MESH');rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE');names={b.name for b in rig.data.bones};ids={g.index for g in o.vertex_groups if g.name in names};counts=Counter(sum(g.weight>.001 and g.group in ids for g in v.groups) for v in o.data.vertices);print('INFLUENCES',dict(counts))
data=json.loads((P/'SmoothMotion/BoneMotion.json').read_text());from mathutils import Quaternion
for entry in data:
 poses=entry['poses'];steps={n:[Quaternion(poses[i][n]).rotation_difference(Quaternion(poses[i+1][n])).angle*180/math.pi for i in range(120)] for n in poses[0]};print(entry['name'],'angular max',sorted([(n,max(a),max(abs(a[i+1]-a[i]) for i in range(119))) for n,a in steps.items()],key=lambda x:-x[2])[:6])
