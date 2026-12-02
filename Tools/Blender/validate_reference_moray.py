import bpy,json
from pathlib import Path
root=Path('D:/GIT Project/Underwater-VR/ArtSource/ReferenceMatchedMoray')
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(root/'MorayReferenceFinal.fbx'))
rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE');skin=next(o for o in bpy.context.scene.objects if o.type=='MESH')
print("IMPORTED_ACTIONS",[a.name for a in bpy.data.actions]);action=next(a for a in bpy.data.actions if a.name.startswith(rig.name+'|'));rig.animation_data_create();rig.animation_data.action=action
if len(action.slots):rig.animation_data.action_slot=action.slots[0]
for track in rig.animation_data.nla_tracks:track.mute=True
bpy.context.scene.render.fps=30
first,last=action.frame_range
def points(frame):
 bpy.context.scene.frame_set(round(frame));bpy.context.view_layer.update();obj=skin.evaluated_get(bpy.context.evaluated_depsgraph_get());m=obj.to_mesh();p=[obj.matrix_world@v.co for v in m.vertices];obj.to_mesh_clear();return p
start=points(first);end=points(last);middle=points((first+last)/2)
seam=max((a-b).length for a,b in zip(start,end));motion=max((a-b).length for a,b in zip(start,middle))
assert seam<.0001 and motion>.02,(seam,motion)
report={'status':'passed','clip':action.name,'loopSeamMeters':seam,'halfCycleMotionMeters':motion,'frames':[first,last],'bones':len(rig.data.bones),'materials':len(skin.data.materials)}
(root/'FBXRoundtrip.json').write_text(json.dumps(report,indent=2));print('ROUNDTRIP_PASS',report)



