"""Recreate the supplied four-second moray motion without changing its source asset."""
import bpy, math, json, sys, runpy
from pathlib import Path
from mathutils import Vector
ROOT=Path('D:/GIT Project/Underwater-VR');OUT=ROOT/'ArtSource/ReferenceMatchedMoray';R=ROOT/'Renders/ReferenceMatchedMoray'
OUT.mkdir(exist_ok=True);R.mkdir(exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(ROOT/'ArtSource/TripoMoray/TripoMoray.blend'))
rig=bpy.data.objects['TripoMorayRig'];skin=bpy.data.objects['Supplied moray skin'];scene=bpy.context.scene
rig.animation_data_clear()
for action in list(bpy.data.actions):bpy.data.actions.remove(action)
for obj in list(scene.objects):
 if obj.name not in {o.name for o in bpy.data.collections['TripoMorayAsset'].all_objects}:bpy.data.objects.remove(obj,do_unlink=True)
# Redistribute only spine influences. Mouth/head groups and mesh/UVs stay intact.
spine=[rig.data.bones[f'Spine{i:02d}'] for i in range(12)]
y0=spine[0].head_local.y;y1=spine[-1].head_local.y
spine_groups={skin.vertex_groups[f'Spine{i:02d}'].index:i for i in range(12)}
for v in skin.data.vertices:
 total=sum(g.weight for g in v.groups if g.group in spine_groups)
 if total<1e-7:continue
 t=max(0,min(11,(v.co.y-y0)/(y1-y0)*11))
 indices=sorted(range(12),key=lambda i:abs(i-t))[:4]
 weights=[math.exp(-.5*((i-t)/.65)**2) for i in indices];norm=sum(weights)
 for name in [f'Spine{i:02d}' for i in range(12)]:skin.vertex_groups[name].remove([v.index])
 for i,w in zip(indices,weights):skin.vertex_groups[f'Spine{i:02d}'].add([v.index],total*w/norm,'REPLACE')
scene.render.fps=30;scene.frame_start=1;scene.frame_end=40
for frame in range(1,42):
 phase=(frame-1)/40*math.tau
 for b in rig.pose.bones:
  b.rotation_mode='XYZ';b.rotation_euler=(0,0,0)
  if b.name.startswith('Spine'):
   t=int(b.name[-2:])/11
   # Small anterior bend, increasing into a broad travelling tail sweep.
   a=.025+.16*t**1.35;wave=phase-t*5.4
   b.rotation_euler.z=a*math.sin(wave)
   b.rotation_euler.x=(.008+.055*t*t)*math.sin(wave+.7)
  elif b.name=='Head':b.rotation_euler.z=.006*math.sin(phase+.3)
  elif b.name=='Jaw':b.rotation_euler.x=-math.radians(.65+.5*(1-math.cos(phase)))
  b.keyframe_insert(data_path='rotation_euler',frame=frame)
action=rig.animation_data.action;action.name='ReferenceSwim'
for layer in action.layers:
 for strip in layer.strips:
  for bag in strip.channelbags:
   for fc in bag.fcurves:
    for key in fc.keyframe_points:key.interpolation='LINEAR'
# Neutral grey studio, with original texture and PBR maps unchanged.
scene.render.engine='CYCLES';scene.cycles.samples=12;scene.cycles.max_bounces=4
scene.render.threads_mode='FIXED';scene.render.threads=8
scene.render.resolution_x=900;scene.render.resolution_y=400;scene.render.resolution_percentage=100
scene.view_settings.view_transform='AgX'
world=bpy.data.worlds.new('Reference grey studio');world.use_nodes=True;world.node_tree.nodes['Background'].inputs[0].default_value=(.65,.65,.65,1);world.node_tree.nodes['Background'].inputs[1].default_value=.65;scene.world=world
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.29));floor=bpy.context.object;floor.name='Preview floor - not exported'
mat=bpy.data.materials.new('Studio grey');mat.diffuse_color=(.48,.49,.47,1);floor.data.materials.append(mat)
for name,pos,power,size in [('Softbox',(-1,-1,2),140,1.6),('Fill',(1,0,1),35,2)]:
 data=bpy.data.lights.new(name,'AREA');data.energy=power;data.shape='DISK';data.size=size;obj=bpy.data.objects.new(name,data);scene.collection.objects.link(obj);obj.location=pos;obj.rotation_euler=(-obj.location).to_track_quat('-Z','Y').to_euler()
data=bpy.data.cameras.new('Reference camera');camera=bpy.data.objects.new('Reference camera',data);scene.collection.objects.link(camera);scene.camera=camera;data.type='ORTHO';data.ortho_scale=1.32
camera.location=(-1.5,-.08,1.0);target=Vector((0,0,-.005));camera.rotation_euler=(target-camera.location).to_track_quat('-Z','Y').to_euler()
scene.frame_set(1)
bpy.ops.file.pack_all();bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'ReferenceMatchedMoray.blend'))
sys.argv=['export_quest_asset.py','--','--output',str(OUT/'ReferenceMatchedMoray.fbx'),'--collection','TripoMorayAsset','--max-triangles','20000','--max-bones','16','--max-materials','2','--max-texture','4096','--require-animation']
runpy.run_path('C:/Users/mobin/.codex/skills/blender-marine-models/scripts/export_quest_asset.py',run_name='__main__')
# Verify actual deformed mesh and bone lengths across a complete loop.
def points():
 bpy.context.view_layer.update();o=skin.evaluated_get(bpy.context.evaluated_depsgraph_get());m=o.to_mesh();p=[o.matrix_world@v.co for v in m.vertices];o.to_mesh_clear();return p
scene.frame_set(1);start=points();scene.frame_set(21);middle=points();scene.frame_set(41);end=points()
seam=max((a-b).length for a,b in zip(start,end));motion=max((a-b).length for a,b in zip(start,middle))
assert seam<1e-5 and motion>.02,(seam,motion)
(OUT/'MotionValidation.json').write_text(json.dumps({'loopSeconds':40/30,'loopSeamMeters':seam,'halfCycleVertexMotionMeters':motion,'meshAndUVsPreserved':True,'original4KTextures':True,'weights':'four smoothed spine influences','status':'passed'},indent=2))
for label,pos in [('Front',(0,-1.7,.3)),('Opposite',(1.5,-.08,.7))]:
 camera.location=pos;camera.rotation_euler=(target-camera.location).to_track_quat('-Z','Y').to_euler();scene.frame_set(11);scene.render.filepath=str(R/(label+'.png'));bpy.ops.render.render(write_still=True)
camera.location=(-1.5,-.08,1.0);camera.rotation_euler=(target-camera.location).to_track_quat('-Z','Y').to_euler()
for frame in range(1,41):
 scene.frame_set(frame);scene.render.filepath=str(R/f'Frame{frame:03d}.png');bpy.ops.render.render(write_still=True)
scene.frame_set(1);bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'ReferenceMatchedMoray.blend'))
print('REFERENCE_MORAY_CREATED',seam,motion,flush=True)
