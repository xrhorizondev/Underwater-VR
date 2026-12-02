import bpy,math,sys,runpy,json
from pathlib import Path
from mathutils import Vector,Quaternion,Matrix
root=Path('D:/GIT Project/Underwater-VR');out=root/'ArtSource/ReferenceMatchedMoray';renders=root/'Renders/ReferenceMatchedMoray'
bpy.ops.wm.open_mainfile(filepath=str(out/'ReferenceMatchedMoray.blend'))
rig=bpy.data.objects['TripoMorayRig'];skin=bpy.data.objects['Supplied moray skin'];rig.animation_data_clear()
# UV/material splits may have duplicate positions with different influences.
# Preserve those splits and their normals, but make skinning continuous.
from collections import defaultdict
# Feather the lip hinge so opening the jaw does not stretch one tiny triangle
# between a rigid jaw vertex and a rigid head vertex.
head=skin.vertex_groups['Head'];jaw=skin.vertex_groups['Jaw']
neighbours=[set() for _ in skin.data.vertices]
for e in skin.data.edges:
 a,b=e.vertices;neighbours[a].add(b);neighbours[b].add(a)
position_groups=defaultdict(list)
for v in skin.data.vertices:position_groups[tuple(round(c,5) for c in v.co)].append(v.index)
for indices in position_groups.values():
 for i in indices:neighbours[i].update(j for j in indices if j!=i)
def weight(v,index):return next((g.weight for g in v.groups if g.group==index),0)
totals=[weight(v,head.index)+weight(v,jaw.index) for v in skin.data.vertices]
jaws=[weight(v,jaw.index) for v in skin.data.vertices]
for _ in range(8):
 result=jaws.copy()
 for i,adjacent in enumerate(neighbours):
  eligible=[j for j in adjacent if totals[j]>.95]
  if totals[i]>.95 and eligible:result[i]=.5*jaws[i]+.5*sum(jaws[j]/totals[j] for j in eligible)/len(eligible)*totals[i]
 for indices in position_groups.values():
  eligible=[i for i in indices if totals[i]>.95]
  if len(eligible)>1:
   average=sum(result[i]/totals[i] for i in eligible)/len(eligible)
   for i in eligible:result[i]=average*totals[i]
 jaws=result
for v in skin.data.vertices:
 if totals[v.index]>.95:
  head.add([v.index],max(0,totals[v.index]-jaws[v.index]),'REPLACE');jaw.add([v.index],jaws[v.index],'REPLACE')
seams=defaultdict(list)
for v in skin.data.vertices:seams[tuple(round(c,5) for c in v.co)].append(v)
for vertices in seams.values():
 if len(vertices)<2:continue
 weights=defaultdict(float)
 for v in vertices:
  for g in v.groups:weights[g.group]+=g.weight/len(vertices)
 weights=sorted(weights.items(),key=lambda item:item[1],reverse=True)[:4]
 total=sum(w for _,w in weights)
 if total<=0:continue
 for v in vertices:
  for group in skin.vertex_groups:group.remove([v.index])
  for group,w in weights:skin.vertex_groups[group].add([v.index],w/total,'REPLACE')
for action in list(bpy.data.actions):bpy.data.actions.remove(action)
scene=bpy.context.scene
spine=[rig.pose.bones[f'Spine{i:02d}'] for i in range(12)]
restframes=[p.bone.matrix_local.to_quaternion() for p in spine]
directions=[(p.bone.tail_local-p.bone.head_local).normalized() for p in spine]
for frame in range(1,62):
 phase=(frame-1)/60*math.tau
 for p in rig.pose.bones:p.rotation_mode='QUATERNION';p.rotation_quaternion=Quaternion();p.location=(0,0,0);p.scale=(1,1,1)
 bpy.context.view_layer.update()
 for i,p in enumerate(spine):
  t=i/11;wave=phase-t*math.tau
  neutral=Vector((0,1,0))
  lateral=Quaternion((0,0,1),math.radians(4+24*t**1.35)*math.sin(wave))
  lift=Quaternion((1,0,0),math.radians(.5+1.5*t*t)*math.sin(wave+.7))
  target=lift@lateral@neutral
  orientation=directions[i].rotation_difference(target)@restframes[i]
  pose=orientation.to_matrix().to_4x4();pose.translation=p.head
  local=p.bone.convert_local_to_pose(pose,p.bone.matrix_local,parent_matrix=p.parent.matrix,parent_matrix_local=p.parent.bone.matrix_local,invert=True)
  p.rotation_quaternion=local.to_quaternion();bpy.context.view_layer.update()
 # A small head sway follows the anterior spine; the jaw breathes on the
 # same loop. Both were previously keyed only at the neutral rotation.
 rig.pose.bones['Head'].rotation_quaternion=Quaternion((0,0,1),math.radians(4)*math.sin(phase))
 rig.pose.bones['Jaw'].rotation_quaternion=Quaternion((1,0,0),-math.radians(.5+1.5*(.5-.5*math.cos(phase))))
 for p in rig.pose.bones:p.keyframe_insert(data_path='rotation_quaternion',frame=frame)
action=rig.animation_data.action;action.name='ReferenceSwim'
# Baked quaternions must not overshoot between samples or reverse hemisphere.
for layer in action.layers:
 for strip in layer.strips:
  for bag in strip.channelbags:
   for fc in bag.fcurves:
    for key in fc.keyframe_points:key.interpolation='LINEAR'
rig.animation_data.action=None
track=rig.animation_data.nla_tracks.new();track.name='ReferenceSwim';track.strips.new('ReferenceSwim',1,action)
scene.frame_start=1;scene.frame_end=60;scene.render.fps=30
scene.camera.location=(-1.5,-.08,.75);scene.camera.rotation_euler=(Vector((0,0,-.005))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
scene.render.resolution_x=800;scene.render.resolution_y=356;scene.cycles.samples=6
for screen in bpy.data.screens:
 for area in screen.areas:
  if area.type=='VIEW_3D':area.spaces.active.region_3d.view_perspective='CAMERA';area.spaces.active.shading.type='MATERIAL'
scene.frame_set(1);bpy.ops.wm.save_as_mainfile(filepath=str(out/'MorayReferenceFinal.blend'))
sys.argv=['export_quest_asset.py','--','--output',str(out/'MorayReferenceFinal.fbx'),'--collection','TripoMorayAsset','--max-triangles','20000','--max-bones','16','--max-materials','2','--max-texture','4096','--require-animation']
runpy.run_path('C:/Users/mobin/.codex/skills/blender-marine-models/scripts/export_quest_asset.py',run_name='__main__')
for i,frame in enumerate(range(1,61,8)):
 scene.frame_set(frame);scene.render.filepath=str(renders/f'Final{i:03d}.png');bpy.ops.render.render(write_still=True)
scene.frame_set(1);print('REFERENCE_FINAL_DONE',flush=True)


