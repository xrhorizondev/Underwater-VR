# Keep each tail joint's mean pose and phase; reduce the excessive caudal bend.
from mathutils import Quaternion
rig=next(o for o in s.objects if o.type=='ARMATURE');action=rig.animation_data.action
factors={'spine.003':.90,'spine.004':.80,'spine.005':.65,'spine.006':.60,'spine.007':.55,'fluke.L':.80,'fluke.R':.80,'fluke.L.001':.80,'fluke.R.001':.80};samples={name:[] for name in factors}
for frame in range(1,152):
 s.frame_set(frame)
 for name in factors:samples[name].append(rig.pose.bones[name].rotation_quaternion.copy())
means={}
for name,quats in samples.items():
 anchor=quats[0];values=[[component*(-1 if anchor.dot(q)<0 else 1) for component in q] for q in quats[:-1]];q=Quaternion(tuple(sum(v[i] for v in values)/len(values) for i in range(4)));q.normalize();means[name]=q
for layer in action.layers:
 for strip in layer.strips:
  for bag in strip.channelbags:
   for curve in list(bag.fcurves):
    if any(curve.data_path=='pose.bones["'+name+'"].rotation_quaternion' for name in factors):bag.fcurves.remove(curve)
for frame in range(1,152):
 s.frame_set(frame)
 for name,factor in factors.items():
  bone=rig.pose.bones[name];bone.rotation_quaternion=means[name].slerp(samples[name][frame-1],factor);bone.keyframe_insert(data_path='rotation_quaternion',frame=frame,group=name)
for layer in action.layers:
 for strip in layer.strips:
  for bag in strip.channelbags:
   for curve in bag.fcurves:
    if any(curve.data_path=='pose.bones["'+name+'"].rotation_quaternion' for name in factors):
     for key in curve.keyframe_points:key.interpolation='LINEAR'
(P/'MotionFollowup/TailBendFactors.json').write_text(json.dumps(factors,indent=2))
s.frame_set(1)
