import bpy,math,sys,runpy
from pathlib import Path
from mathutils import Vector
root=Path('D:/GIT Project/Underwater-VR');out=root/'ArtSource/ReferenceMatchedMoray';renders=root/'Renders/ReferenceMatchedMoray'
bpy.ops.wm.open_mainfile(filepath=str(out/'ReferenceMatchedMoray.blend'))
rig=bpy.data.objects['TripoMorayRig'];action=rig.animation_data.action
for layer in action.layers:
 for strip in layer.strips:
  for bag in strip.channelbags:
   for fc in bag.fcurves:
    if 'Spine' in fc.data_path:
     factor=3 if fc.array_index==0 else (1.35 if fc.array_index==2 else 1)
     for k in fc.keyframe_points:k.co.y*=factor
     fc.update()
rig.animation_data.action=None
track=rig.animation_data.nla_tracks.new();track.name='ReferenceSwim';track.strips.new('ReferenceSwim',1,action)
scene=bpy.context.scene;scene.camera.location=(-1.5,-.08,.75);scene.camera.rotation_euler=(Vector((0,0,-.005))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
scene.render.resolution_x=800;scene.render.resolution_y=356;scene.cycles.samples=8
scene.frame_set(1);bpy.ops.wm.save_as_mainfile(filepath=str(out/'MorayReference.blend'))
sys.argv=['export_quest_asset.py','--','--output',str(out/'MorayReference.fbx'),'--collection','TripoMorayAsset','--max-triangles','20000','--max-bones','16','--max-materials','2','--max-texture','4096','--require-animation']
runpy.run_path('C:/Users/mobin/.codex/skills/blender-marine-models/scripts/export_quest_asset.py',run_name='__main__')
for frame in range(1,41):
 scene.frame_set(frame);scene.render.filepath=str(renders/f'Matched{frame:03d}.png');bpy.ops.render.render(write_still=True)
scene.frame_set(1);bpy.ops.wm.save_as_mainfile(filepath=str(out/'MorayReference.blend'))
print('REFINED_REFERENCE_COMPLETE',flush=True)
