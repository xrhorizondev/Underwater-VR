# Executed inside export_smooth.py after retiming the source Action.
from mathutils import Matrix,Vector
obj=next(o for o in s.objects if o.type=='MESH');rig=next(o for o in s.objects if o.type=='ARMATURE');mod=next(m for m in obj.modifiers if m.type=='ARMATURE');count=10
base=[v.co.copy() for v in obj.data.vertices];deform={g.index:g.name for g in obj.vertex_groups if g.name in rig.pose.bones}
corrections=[]
for phase in range(count):
 frame=1+150*phase/count;s.frame_set(int(frame),subframe=frame%1);positions=[]
 for dq in [True,False]:
  mod.use_deform_preserve_volume=dq;bpy.context.view_layer.update();ev=obj.evaluated_get(bpy.context.evaluated_depsgraph_get());mesh=ev.to_mesh();positions.append([v.co.copy() for v in mesh.vertices]);ev.to_mesh_clear()
 to_mesh=obj.matrix_world.inverted()@rig.matrix_world;from_mesh=to_mesh.inverted();matrices={name:(to_mesh@rig.pose.bones[name].matrix@rig.data.bones[name].matrix_local.inverted()@from_mesh).to_3x3() for name in deform.values()};deltas=[]
 for v,dq,lbs in zip(obj.data.vertices,*positions):
  groups=[(matrices[deform[g.group]],g.weight) for g in v.groups if g.group in deform];total=sum(w for m,w in groups);matrix=Matrix(((0,0,0),(0,0,0),(0,0,0)))
  for m,w in groups:matrix+=m*(w/total)
  deltas.append(matrix.inverted_safe()@(dq-lbs))
 corrections.append(deltas)
mod.use_deform_preserve_volume=False
obj.shape_key_add(name='Basis')
for phase,deltas in enumerate(corrections):
 key=obj.shape_key_add(name='SwimVolume_%02d'%phase)
 for dst,v,delta in zip(key.data,base,deltas):dst.co=v+delta
 for sample in range(count+1):
  key.value=1 if sample%count==phase else 0;key.keyframe_insert(data_path='value',frame=1+150*sample/count)
for layer in obj.data.shape_keys.animation_data.action.layers:
 for strip in layer.strips:
  for bag in strip.channelbags:
   for curve in bag.fcurves:
    for key in curve.keyframe_points:key.interpolation='LINEAR'
s.frame_set(1)

