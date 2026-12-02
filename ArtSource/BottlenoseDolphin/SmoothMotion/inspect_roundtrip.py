import bpy
from pathlib import Path
P=Path('D:/GIT Project/Underwater-VR/ArtSource/BottlenoseDolphin')
for name,path in [('source',P/'Bottlenose_Smooth.blend'),('fbx',P.parents[1]/'Assets/UnderwaterArt/BottlenoseDolphin/Bottlenose.fbx')]:
 if name=='source':bpy.ops.wm.open_mainfile(filepath=str(path))
 else:bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(path))
 print(name)
 for o in bpy.context.scene.objects:
  if o.type in {'MESH','ARMATURE'}:
   print(o.name,'matrix',o.matrix_world[:])
   if o.type=='ARMATURE':print('action',o.animation_data.action.frame_range)
   if o.type=='MESH' and o.data.shape_keys:print('shapes',o.data.shape_keys.animation_data.action.frame_range,'values',[(k.name,k.value) for k in o.data.shape_keys.key_blocks])
