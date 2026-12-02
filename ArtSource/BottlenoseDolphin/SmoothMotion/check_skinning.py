import bpy
bpy.ops.wm.open_mainfile(filepath='D:/GIT Project/Underwater-VR/ArtSource/BottlenoseDolphin/source/dolphin_006_johnson_animation.blend')
for o in bpy.context.scene.objects:
 for m in o.modifiers:
  if m.type=='ARMATURE':print('SKINNING',o.name,'preserve_volume',m.use_deform_preserve_volume,'envelopes',m.use_bone_envelopes)
