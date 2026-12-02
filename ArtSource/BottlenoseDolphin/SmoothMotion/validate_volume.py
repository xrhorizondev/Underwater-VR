import bpy,json
from pathlib import Path
from mathutils.bvhtree import BVHTree
P=Path('D:/GIT Project/Underwater-VR/ArtSource/BottlenoseDolphin');reference=[]
bpy.ops.wm.open_mainfile(filepath=str(P/'Bottlenose_Optimized.blend'));s=bpy.context.scene;o=next(o for o in s.objects if o.type=='MESH')
for i in range(121):
 f=1+30*i/120;s.frame_set(int(f),subframe=f%1);ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get());m=ev.to_mesh();reference.append(([v.co.copy() for v in m.vertices],[ev.matrix_world@v.co for v in m.vertices]));ev.to_mesh_clear()
report={}
for name in ['smooth','roundtrip']:
 if name=='smooth':bpy.ops.wm.open_mainfile(filepath=str(P/'Bottlenose_Smooth.blend'))
 else:bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(P.parents[1]/'Assets/UnderwaterArt/BottlenoseDolphin/Bottlenose.fbx'))
 s=bpy.context.scene;o=next(o for o in s.objects if o.type=='MESH');rig=next(o for o in s.objects if o.type=='ARMATURE');start,end=rig.animation_data.action.frame_range;errors=[]
 for i,(localverts,worldverts) in enumerate(reference):
  f=start+(end-start)*i/120;s.frame_set(int(f),subframe=f%1);ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get());m=ev.to_mesh()
  if name=='smooth':errors.extend((v.co-p).length for v,p in zip(m.vertices,localverts))
  else:
   tree=BVHTree.FromPolygons([ev.matrix_world@v.co for v in m.vertices],[list(p.vertices) for p in m.polygons]);errors.extend(tree.find_nearest(v)[3] for v in worldverts)
  ev.to_mesh_clear()
 report[name]={'maxDeformationErrorMetres':max(errors),'meanDeformationErrorMetres':sum(errors)/len(errors),'blendShapeCount':len(o.data.shape_keys.key_blocks)-1 if o.data.shape_keys else 0,'shapeAnimation':bool(o.data.shape_keys and o.data.shape_keys.animation_data and o.data.shape_keys.animation_data.action)}
print(json.dumps(report,indent=2));(P/'SmoothMotion/VolumeValidation.json').write_text(json.dumps(report,indent=2))

