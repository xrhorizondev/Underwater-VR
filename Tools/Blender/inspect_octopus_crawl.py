import bpy,json
from pathlib import Path
root=Path('D:/GIT Project/Underwater-VR')
bpy.ops.wm.open_mainfile(filepath=str(root/'ArtSource/OctopusRepair/Octopus.blend'))
rig=next(o for o in bpy.data.objects if o.type=='ARMATURE')
obj=next(o for o in bpy.data.objects if o.type=='MESH')
report={'rig':str(rig.matrix_world),'mesh':str(obj.matrix_world),'bounds':[list(obj.matrix_world@v.co) for v in []],'bones':[],'poses':{}}
for b in rig.data.bones:
 report['bones'].append({'name':b.name,'parent':b.parent.name if b.parent else None,'head':list(rig.matrix_world@b.head_local),'tail':list(rig.matrix_world@b.tail_local)})
for frame in [1,61,121,181,241]:
 bpy.context.scene.frame_set(frame)
 report['poses'][frame]={b.name:list(rig.matrix_world@b.head) for b in rig.pose.bones}
report['meshBounds']=[list(obj.matrix_world@__import__('mathutils').Vector(c)) for c in obj.bound_box]
out=root/'.utmp/OctopusRecording/rig.json';out.parent.mkdir(exist_ok=True,parents=True);out.write_text(json.dumps(report,indent=2))
print('OCTOPUS_RIG_INSPECTED',len(rig.data.bones),flush=True)
