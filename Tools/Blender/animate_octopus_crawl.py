"""Grounded eight-arm reach/plant/pull cycle, using the supplied animal's skin.
The recordings are visual references. No video data is embedded in the asset.
"""
import bpy,math,sys,runpy,json
preview='--no-renders' not in sys.argv
from pathlib import Path
from mathutils import Vector,Matrix
ROOT=Path('D:/GIT Project/Underwater-VR');OUT=ROOT/'ArtSource/OctopusCrawl';OUT.mkdir(exist_ok=True)
RENDER=ROOT/'Renders/OctopusCrawl';RENDER.mkdir(exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(ROOT/'ArtSource/OctopusRepair/Octopus.blend'))
rig=next(o for o in bpy.data.objects if o.type=='ARMATURE');obj=next(o for o in bpy.data.objects if o.type=='MESH')
for o in [rig,obj]:o.animation_data_clear()
if obj.data.shape_keys:
 obj.data.shape_keys.animation_data_clear()
 for k in obj.data.shape_keys.key_blocks:k.value=0
for b in rig.pose.bones:b.matrix_basis=Matrix.Identity(4)
bpy.context.view_layer.update()
mw=rig.matrix_world.copy();inv=mw.inverted()
rest={b.name:mw@b.matrix_local for b in rig.data.bones};heads={n:m.translation.copy() for n,m in rest.items()}
chains=[['L_LegA_jnt2.'+str(i).zfill(3) for i in range(start,start+6)] for start in [1,7,13,19,25,31,37,43]]
# Added articulation in the supplied rig used rigid weight bands. Blend across
# neighbouring joints so a low curl cannot open those bands into visible cracks.
group_chain={obj.vertex_groups[n].index:a for a,c in enumerate(chains) for n in c}
for v in obj.data.vertices:
 arm_weights=[(g.group,g.weight) for g in v.groups if g.group in group_chain]
 if not arm_weights:continue
 arm=group_chain[max(arm_weights,key=lambda x:x[1])[0]];chain=chains[arm];point=obj.matrix_world@v.co;best=(1e9,0)
 for j in range(5):
  a,b=heads[chain[j]],heads[chain[j+1]];d=b-a;u=max(0,min(1,(point-a).dot(d)/d.length_squared));distance=(point-a-d*u).length_squared
  if distance<best[0]:best=(distance,j+u)
 s=best[1];total=sum(w for _,w in arm_weights)
 for index,_ in arm_weights:obj.vertex_groups[index].remove([v.index])
 weights=sorted([(math.exp(-((s-j)/.85)**2),j) for j in range(6)],reverse=True)[:4];denom=sum(w for w,j in weights)
 for w,j in weights:obj.vertex_groups[chain[j]].add([v.index],total*w/denom,'REPLACE')
offsets=[0,.5,.25,.75,.125,.625,.375,.875]
curled={}
for arm,chain in enumerate(chains):
 p=heads[chain[0]].copy();curled[chain[0]]=p.copy();sign=1 if arm in [0,2,5,7] else -1
 for j in range(1,6):
  segment=heads[chain[j]]-heads[chain[j-1]];angle=sign*math.radians([90,75,35,65,45,80,55,60][arm])*(j/5)**2
  segment=Matrix.Rotation(angle,3,'Z')@segment;p=p+segment;curled[chain[j]]=p.copy()
ordered=sorted(rig.pose.bones,key=lambda b:len(b.parent_recursive))
action=bpy.data.actions.new('GroundedCrawl');rig.animation_data_create();rig.animation_data.action=action
scene=bpy.context.scene;scene.render.fps=24;scene.frame_start=1;scene.frame_end=97
def pose(t):
 targets={n:p.copy() for n,p in heads.items()}
 for n in targets:
  if 'Leg' in n and n not in {n for chain in chains for n in chain}:targets[n].z=max(.025,min(.045,heads[n].z))
 for arm,chain in enumerate(chains):
  u=(t/4+offsets[arm])%1;stance=.72
  if u<stance:shift=.16*(stance*.5-u);lift=0
  else:
   v=(u-stance)/(1-stance);smooth=v*v*(3-2*v);shift=.16*stance*(smooth-.5);lift=.026*math.sin(math.pi*v)**2
  for j,n in enumerate(chain):
   s=j/5;w=s*s*(3-2*s);p=curled[n].copy();p.z=.022-.005*s+lift*w
   p.y-=shift*w;p.x+=math.sin(s*math.pi)*(.012 if arm%2==0 else -.012)
   targets[n]=p
 rotations={}
 for chain in chains:
  for j,n in enumerate(chain):
   a=chain[min(j+1,5)];b=chain[max(j-1,0)]
   rotations[n]=(heads[a]-heads[b]).rotation_difference(targets[a]-targets[b])
 for pb in ordered:
  n=pb.name;delta=rotations.get(n)
  matrix=rest[n].copy()
  if delta:matrix=Matrix.Translation(targets[n])@delta.to_matrix().to_4x4()@Matrix.Translation(-heads[n])@matrix
  else:matrix.translation=targets[n]
  pb.matrix=inv@matrix
  bpy.context.view_layer.update()
for frame in range(1,98):
 scene.frame_set(frame);pose((frame-1)/24)
 for b in rig.pose.bones:
  b.rotation_mode='QUATERNION';b.keyframe_insert('location',frame=frame);b.keyframe_insert('rotation_quaternion',frame=frame);b.keyframe_insert('scale',frame=frame)
scene.frame_set(1)
closing={b.name:(b.location.copy(),b.rotation_quaternion.copy(),b.scale.copy()) for b in rig.pose.bones}
scene.frame_set(97)
for b in rig.pose.bones:
 b.location,b.rotation_quaternion,b.scale=closing[b.name]
 b.keyframe_insert('location',frame=97);b.keyframe_insert('rotation_quaternion',frame=97);b.keyframe_insert('scale',frame=97)
scene.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'OctopusCrawl.blend'))
sys.argv=['export','--','--output',str(OUT/'OctopusCrawl.fbx'),'--collection','OctopusAsset','--max-triangles','60000','--max-bones','80','--max-materials','1','--max-texture','1024','--require-animation']
runpy.run_path('C:/Users/mobin/.codex/skills/blender-marine-models/scripts/export_quest_asset.py',run_name='__main__')
(OUT/'Gait.json').write_text(json.dumps({'cycleSeconds':4,'strideMetresAtSourceScale':.16,'stanceFraction':.72,'armPhaseOffsets':offsets,'chains':chains,'originalMeshAndEyesRetained':True},indent=2))
if not preview:sys.exit(0)
# Studio checks use the exported cycle's poses, with a floor for contact context.
scene.render.engine='CYCLES';scene.cycles.samples=12;scene.render.resolution_x=800;scene.render.resolution_y=650;scene.render.resolution_percentage=100
world=bpy.data.worlds.new('Crawl studio');world.use_nodes=True;world.node_tree.nodes['Background'].inputs[0].default_value=(.08,.11,.13,1);world.node_tree.nodes['Background'].inputs[1].default_value=.5;scene.world=world
bpy.ops.mesh.primitive_plane_add(size=20,location=(0,0,-.01));floor=bpy.context.object
mat=bpy.data.materials.new('Preview sand');mat.diffuse_color=(.2,.18,.13,1);floor.data.materials.append(mat)
for name,loc,power in [('Key',(1,-1,2),100),('Fill',(-1,0,1),50)]:
 d=bpy.data.lights.new(name,'AREA');d.energy=power;d.size=2;o=bpy.data.objects.new(name,d);scene.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector((0,-.15,.08))-o.location).to_track_quat('-Z','Y').to_euler()
d=bpy.data.cameras.new('Camera');cam=bpy.data.objects.new('Camera',d);scene.collection.objects.link(cam);scene.camera=cam;d.type='ORTHO';d.ortho_scale=1.5
for side,loc in [('Quarter',(1,-1.5,1.1)),('Opposite',(-1,-1.5,1.1)),('Side',(1.5,0,.35))]:
 cam.location=loc;cam.rotation_euler=(Vector((0,-.17,.1))-cam.location).to_track_quat('-Z','Y').to_euler();scene.frame_set(1);scene.render.filepath=str(RENDER/(side+'.png'));bpy.ops.render.render(write_still=True)
cam.location=(.8,-1.3,.9);cam.rotation_euler=(Vector((0,-.17,.1))-cam.location).to_track_quat('-Z','Y').to_euler()
for frame in [1,17,33,49,65,81]:
 scene.frame_set(frame);scene.render.filepath=str(RENDER/('Phase_'+str(frame)+'.png'));bpy.ops.render.render(write_still=True)
print('OCTOPUS_GROUNDED_CRAWL_EXPORTED',flush=True)
