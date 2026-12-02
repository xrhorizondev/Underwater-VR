import bpy,json
from pathlib import Path
from mathutils.bvhtree import BVHTree
P=Path('D:/GIT Project/Underwater-VR/ArtSource/BottlenoseDolphin')
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(P.parents[1]/'Assets/UnderwaterArt/BottlenoseDolphin/Bottlenose.fbx'))
s=bpy.context.scene;obj=next(o for o in s.objects if o.type=='MESH');rig=next(o for o in s.objects if o.type=='ARMATURE');obj.data.calc_loop_triangles()
report={'triangles':len(obj.data.loop_triangles),'bones':len(rig.data.bones),'actions':[(a.name,list(a.frame_range)) for a in bpy.data.actions],'unweightedVertices':sum(not v.groups for v in obj.data.vertices),'materialSlots':len(obj.data.materials)}
poses=[]
for f in range(1,32,3):
 s.frame_set(f);ev=obj.evaluated_get(bpy.context.evaluated_depsgraph_get());m=ev.to_mesh();poses.append([list(v.co) for v in m.vertices]);ev.to_mesh_clear()
report['sampledPoses']=len(poses);report['maxDeformation']=max(sum((a-b)**2 for a,b in zip(v,w))**.5 for pose in poses[1:] for v,w in zip(poses[0],pose));assert report['unweightedVertices']==0 and report['maxDeformation']>.03
(P/'RoundtripValidation.json').write_text(json.dumps(report,indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(P/'Bottlenose_Roundtrip.blend'));print(json.dumps(report))
