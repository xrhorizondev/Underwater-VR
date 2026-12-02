import bpy
bpy.ops.wm.open_mainfile(filepath='D:/GIT Project/Underwater-VR/ArtSource/SuppliedSharkDolphin/Dolphin_Reduced.blend')
for o in bpy.context.scene.objects:
 if o.type=='ARMATURE':print('OLD_BONES',[b.name for b in o.data.bones])
