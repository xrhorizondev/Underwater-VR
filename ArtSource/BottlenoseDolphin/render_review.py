import bpy,json
from pathlib import Path
from mathutils import Vector
P=Path('D:/GIT Project/Underwater-VR/ArtSource/BottlenoseDolphin')
bpy.ops.wm.open_mainfile(filepath=str(P/'Bottlenose_Optimized.blend'));s=bpy.context.scene;obj=next(o for o in s.objects if o.type=='MESH');reduced=obj.data
with bpy.data.libraries.load(str(P/'source/dolphin_006_johnson_animation.blend'),link=False) as (data,loaded):loaded.meshes=['Mesh'] if 'Mesh' in data.meshes else [data.meshes[0]]
original=loaded.meshes[0]
original.materials.clear()
for mat in reduced.materials:original.materials.append(mat)
s.render.resolution_x=900;s.render.resolution_y=600;s.cycles.samples=24;cam=s.camera
for label,view,frame in [('Side',(4,0,.3),8),('Front',(0,-4,.1),8),('OtherSide',(-4,0,.5),8),('ThreeQuarter',(3,-3,1.4),8),('Stroke0',(4,0,.4),1),('StrokeHalf',(4,0,.4),16),('StrokeEnd',(4,0,.4),31)]:
 s.frame_set(frame);ev=obj.evaluated_get(bpy.context.evaluated_depsgraph_get());m=ev.to_mesh();vs=[ev.matrix_world@v.co for v in m.vertices];center=sum(vs,Vector())/len(vs);lo=Vector(tuple(min(v[i] for v in vs) for i in range(3)));hi=Vector(tuple(max(v[i] for v in vs) for i in range(3)));center=(lo+hi)/2;ev.to_mesh_clear();cam.data.ortho_scale=3.15;cam.location=center+Vector(view);cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler()
 for variant,mesh in [('Original',original),('Reduced',reduced)]:
  obj.data=mesh;s.render.filepath=str(P/(label+'_'+variant+'.png'));bpy.ops.render.render(write_still=True)
obj.data=reduced

