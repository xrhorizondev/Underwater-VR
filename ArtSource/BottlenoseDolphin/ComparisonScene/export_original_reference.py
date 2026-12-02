import bpy,runpy,sys,json
from pathlib import Path
R=Path('D:/GIT Project/Underwater-VR');P=R/'ArtSource/BottlenoseDolphin';bpy.ops.wm.open_mainfile(filepath=str(P/'source/dolphin_006_johnson_animation.blend'));s=bpy.context.scene
if bpy.context.object and bpy.context.object.mode!='OBJECT':bpy.ops.object.mode_set(mode='OBJECT')
for im in bpy.data.images:
 if im.source=='FILE':
  im.filepath=str(P/'textures'/('dolphin_normal_007.png' if 'normal' in im.name.lower() else 'dolphin_diffuse_009.png'));im.reload()
# Keep the source Bezier handles and constraints. Five times as many baked samples,
# at five times the frame rate, preserves the duration and the authored poses.
for action in bpy.data.actions:
 for layer in action.layers:
  for strip in layer.strips:
   for bag in strip.channelbags:
    for curve in bag.fcurves:
     for key in curve.keyframe_points:
      key.co.x=1+(key.co.x-1)*5;key.handle_left.x=1+(key.handle_left.x-1)*5;key.handle_right.x=1+(key.handle_right.x-1)*5
     curve.update()
for im in bpy.data.images:
 if im.size[0]>1024 or im.size[1]>1024:im.scale(1024,1024)
 if im.source=='FILE':im.pack()
s.render.fps=120;s.frame_start=1;s.frame_end=151;s.frame_set(1);bpy.context.preferences.filepaths.save_version=0
exec((P/'SmoothMotion/volume_corrections.py').read_text())
bpy.ops.object.select_all(action='DESELECT')
for obj in s.objects:
 if obj.type in {'ARMATURE','MESH'}:obj.select_set(True)
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Bottlenose_OriginalReference.blend'))
sys.argv=['export','--','--output',str(R/'Assets/UnderwaterArt/BottlenoseDolphin/OriginalReference.fbx'),'--max-triangles','40208','--max-bones','19','--max-materials','2','--max-texture','1024','--require-animation'];runpy.run_path('C:/Users/mobin/.codex/skills/blender-marine-models/scripts/export_quest_asset.py',run_name='__main__')
print('SMOOTH_SOURCE_EXPORTED',s.render.fps,s.render.fps_base,s.frame_start,s.frame_end)



