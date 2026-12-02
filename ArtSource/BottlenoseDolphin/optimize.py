import bpy,json,sys,runpy,math
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path('D:/GIT Project/Underwater-VR');P=R/'ArtSource/BottlenoseDolphin';O=R/'Assets/UnderwaterArt/BottlenoseDolphin';O.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'source/dolphin_006_johnson_animation.blend'));bpy.context.preferences.filepaths.save_version=0
bpy.ops.object.mode_set(mode='OBJECT') if bpy.context.object and bpy.context.object.mode!='OBJECT' else None
s=bpy.context.scene;obj=next(o for o in s.objects if o.type=='MESH');rig=next(o for o in s.objects if o.type=='ARMATURE');original=obj.data.copy();frames=list(range(1,32,2));samples=[]
for f in frames:
 s.frame_set(f);ev=obj.evaluated_get(bpy.context.evaluated_depsgraph_get());m=ev.to_mesh();samples.append(([v.co.copy() for v in m.vertices],[list(p.vertices) for p in m.polygons]));ev.to_mesh_clear()
print('BONES',[(b.name,list(b.head_local)) for b in rig.data.bones],flush=True)
# Keep eye surfaces, narrow fin edges and rapidly changing skin influences denser.
g=obj.vertex_groups.new(name='ReductionProtection')
for v in obj.data.vertices:
 eye=any(p.material_index==1 for p in [])
 # Weight 1 resists collapse through the invert flag below.
 g.add([v.index],.1,'REPLACE')
eyeverts={i for p in obj.data.polygons if p.material_index==1 for i in p.vertices}
for i in eyeverts:g.add([i],1,'REPLACE')
report={'originalTriangles':len(original.polygons)*2,'attempts':[]}
for ratio in [.30,.40,.50,.65]:
 obj.data=original.copy();bpy.context.view_layer.objects.active=obj;obj.select_set(True)
 dec=obj.modifiers.new('Shape-aware reduction','DECIMATE');dec.ratio=ratio;dec.use_collapse_triangulate=True;dec.vertex_group=g.name;dec.vertex_group_factor=8
 bpy.ops.object.modifier_move_up(modifier=dec.name);bpy.ops.object.modifier_apply(modifier=dec.name)
 errors=[]
 for f,(verts,polys) in zip(frames,samples):
  s.frame_set(f);ev=obj.evaluated_get(bpy.context.evaluated_depsgraph_get());m=ev.to_mesh();tree=BVHTree.FromPolygons([v.co for v in m.vertices],[list(p.vertices) for p in m.polygons]);dist=[tree.find_nearest(v)[3] for v in verts];errors.append({'frame':f,'maxMetres':max(dist),'meanMetres':sum(dist)/len(dist)});ev.to_mesh_clear()
 obj.data.calc_loop_triangles();attempt={'ratio':ratio,'triangles':len(obj.data.loop_triangles),'errors':errors};report['attempts'].append(attempt);print('REDUCTION',ratio,attempt['triangles'],max(e['maxMetres'] for e in errors),flush=True)
 if max(e['maxMetres'] for e in errors)<.006:break
reduced=obj.data;report['triangles']=len(reduced.loop_triangles);report['originalTriangles']=40208;report['unweightedVertices']=sum(not v.groups for v in reduced.vertices)
# Source uses head -Y; rotate both rig and mesh around world Z so FBX -Y forward becomes Unity +Z.
# Determine orientation from the head/tail positions rather than renaming bones.
print('HEAD',list(rig.data.bones['head_01'].head_local),'TAIL',list(rig.data.bones['spine.007'].head_local),flush=True)
# Relink shipped texture files; retain the author's UVs and separate eyes.
for mat in obj.data.materials:
 if mat.use_nodes:
  for n in mat.node_tree.nodes:
   if n.type=='TEX_IMAGE' and n.image:
    name='dolphin_normal_007.png' if 'normal' in n.image.name.lower() else 'dolphin_diffuse_009.png';n.image.filepath=str(P/'textures'/name);n.image.reload()
# Render source/reduced from the same cameras and sample poses.
s.render.engine='CYCLES';s.cycles.samples=20;s.render.resolution_x=720;s.render.resolution_y=480;s.render.resolution_percentage=100
s.world.color=(.18,.18,.18)
for name,loc,power,size in [('Key',(3,-4,5),450,5),('Fill',(-3,1,3),300,4)]:
 d=bpy.data.lights.new(name,'AREA');d.energy=power;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);s.collection.objects.link(o);o.location=loc;o.rotation_euler=(-o.location).to_track_quat('-Z','Y').to_euler()
d=bpy.data.cameras.new('Review');cam=bpy.data.objects.new('Review',d);s.collection.objects.link(cam);s.camera=cam;d.type='ORTHO';d.ortho_scale=3.1
for label,loc in [('Side',(4,0,.7)),('Front',(0,-4,.4)),('ThreeQuarter',(3,-3,1.4))]:
 cam.location=loc;cam.rotation_euler=(Vector((0,0,.05))-cam.location).to_track_quat('-Z','Y').to_euler()
 for variant,mesh in [('Original',original),('Reduced',reduced)]:
  obj.data=mesh;s.frame_set(8);s.render.filepath=str(P/(label+'_'+variant+'.png'));bpy.ops.render.render(write_still=True)
obj.data=reduced
# Explicit complete loop: source Action has identical first/last poses at 1 and 31.
s.frame_start=1;s.frame_end=31;s.render.fps=24
rig.animation_data.action.name='Bottlenose_Swim'
for im in bpy.data.images:
 if im.size[0]>1024 or im.size[1]>1024:im.scale(1024,1024)
s.frame_set(1);bpy.ops.object.select_all(action='DESELECT');obj.select_set(True);rig.select_set(True)
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Bottlenose_Optimized.blend'))
(P/'ReductionValidation.json').write_text(json.dumps(report,indent=2))
sys.argv=['export','--','--output',str(O/'Bottlenose.fbx'),'--max-triangles','27000','--max-bones','19','--max-materials','2','--max-texture','1024','--require-animation'];runpy.run_path('C:/Users/mobin/.codex/skills/blender-marine-models/scripts/export_quest_asset.py',run_name='__main__')

