import bpy,json,math
from pathlib import Path
from mathutils import Vector
root=Path('D:/GIT Project/Underwater-VR');asset=root/'ArtSource/OctopusCrawl/OctopusCrawl.fbx'
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(asset))
rig=next(o for o in bpy.data.objects if o.type=='ARMATURE');mesh=next(o for o in bpy.data.objects if o.type=='MESH');scene=bpy.context.scene
def points(frame):
 scene.frame_set(frame);graph=bpy.context.evaluated_depsgraph_get();evaluated=mesh.evaluated_get(graph);data=evaluated.to_mesh()
 try:return [evaluated.matrix_world@v.co for v in data.vertices]
 finally:evaluated.to_mesh_clear()
start,end=map(int,rig.animation_data.action.frame_range)
first=points(start);last=points(end);seam=max((a-b).length for a,b in zip(first,last));all_points=[]
for frame in [start+i*16 for i in range(6)]:all_points+=points(frame)
minimum=Vector([min(p[i] for p in all_points) for i in range(3)]);maximum=Vector([max(p[i] for p in all_points) for i in range(3)])
triangles=sum(len(p.vertices)-2 for p in mesh.data.polygons)
assert len(rig.data.bones)==75 and triangles==58640
assert max(maximum-minimum)<2 and all(math.isfinite(v) for p in all_points for v in p)
assert seam<.0001,('Loop seam',seam)
report={'status':'passed','roundTrip':'FBX imported back into Blender','bones':len(rig.data.bones),'triangles':triangles,'loopSeamMetres':seam,'sampledSizeMetres':list(maximum-minimum),'phases':6}
(root/'ArtSource/OctopusCrawl/RoundTrip.json').write_text(json.dumps(report,indent=2));print(json.dumps(report),flush=True)
