import bpy,math
from pathlib import Path
P=Path('D:/GIT Project/Underwater-VR/ArtSource/BottlenoseDolphin');bpy.ops.wm.open_mainfile(filepath=str(P/'Bottlenose_Optimized.blend'));r=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
for b in r.pose.bones:
 print(b.name,b.rotation_mode,'constraints',[(c.name,c.type) for c in b.constraints])
for f in [1,8,16,23,31]:
 bpy.context.scene.frame_set(f);print('FRAME',f,[(b.name,tuple(round(x,3) for x in b.matrix_basis.to_quaternion())) for b in r.pose.bones if b.name in ['spine.003','spine.004','spine.005','spine.006','spine.007']])
