using System.Collections.Generic;
using UnityEngine;

namespace Underwater {
// Fit visible skin to the sand, rather than treating inflated navigation capsules
// as the underside of the animal. Mesh data is reduced once, never baked per frame.
internal sealed class OctopusSandContact {
 struct Sample {public Vector3 vertex;public BoneWeight weight;}
 struct SandPlane {public Vector3 point,normal;public float Height(Vector3 p)=>point.y-(normal.x*(p.x-point.x)+normal.z*(p.z-point.z))/Mathf.Max(.05f,normal.y);}
 readonly SkinnedMeshRenderer skin;
 readonly Transform model;
 readonly Transform mantle;
 readonly bool[] mantleBones;
 readonly OctopusGroundClearance ground;
 readonly Transform[] joints;
 readonly Transform[] bones;
 readonly Vector3[] jointPositions;
 readonly Quaternion[] jointRotations;
 readonly Matrix4x4[] bindposes,matrices;
 readonly Sample[][] samples;
 readonly int[][] sampleBones;
 readonly int[][] descendants;
 readonly bool[] fixedBones;
 readonly Dictionary<Vector2Int,SandPlane> floorCache=new Dictionary<Vector2Int,SandPlane>();
 readonly RaycastHit[] hits=new RaycastHit[16];
 const float ContactGap=.015f,ArmGap=.025f,Cell=.02f;
 public OctopusSandContact(SkinnedMeshRenderer skin,Transform model,OctopusGroundClearance ground,Transform[] joints){
  this.skin=skin;this.model=model;this.ground=ground;bones=skin.bones;
  foreach(var bone in bones)if(bone.name=="C_Head2_jnt")mantle=bone;
  mantleBones=new bool[bones.Length];for(int i=0;i<bones.Length;i++)mantleBones[i]=mantle&&(bones[i]==mantle||bones[i].IsChildOf(mantle));
  var contactJoints=new List<Transform>(joints);foreach(var bone in bones)if(bone.name.Contains("Leg")&&!contactJoints.Contains(bone))contactJoints.Add(bone);
  this.joints=contactJoints.ToArray();joints=this.joints;
  jointPositions=new Vector3[joints.Length];jointRotations=new Quaternion[joints.Length];samples=new Sample[joints.Length+1][];sampleBones=new int[samples.Length][];descendants=new int[joints.Length][];
  for(int i=0;i<joints.Length;i++){var children=new List<int>();for(int j=0;j<joints.Length;j++)if(j!=i&&joints[j].IsChildOf(joints[i]))children.Add(j);descendants[i]=children.ToArray();}
  var mesh=skin.sharedMesh;var vertices=mesh.vertices;var weights=mesh.boneWeights;
  bindposes=mesh.bindposes;matrices=new Matrix4x4[bindposes.Length];RefreshMatrices();
  var slots=new Dictionary<Transform,int>();for(int i=0;i<joints.Length;i++)slots[joints[i]]=i;
  fixedBones=new bool[bones.Length];for(int i=0;i<bones.Length;i++)fixedBones[i]=slots.ContainsKey(bones[i]);
  var grouped=new List<int>[samples.Length];var bounds=new Bounds[samples.Length];var points=new Vector3[vertices.Length];
  for(int i=0;i<grouped.Length;i++)grouped[i]=new List<int>();
  for(int i=0;i<vertices.Length;i++){
   var w=weights[i];int slot=slots.TryGetValue(bones[w.boneIndex0],out int joint)?joint:joints.Length;
   points[i]=Point(new Sample{vertex=vertices[i],weight=w});
   if(grouped[slot].Count==0)bounds[slot]=new Bounds(points[i],Vector3.zero);else bounds[slot].Encapsulate(points[i]);
   grouped[slot].Add(i);
  }
  for(int group=0;group<samples.Length;group++){
   var bins=new Dictionary<Vector2Int,int>();int resolution=group==joints.Length?12:8;var b=bounds[group];
   foreach(int i in grouped[group]){
    var p=points[i];var key=new Vector2Int(Mathf.Clamp((int)((p.x-b.min.x)/Mathf.Max(.001f,b.size.x)*resolution),0,resolution-1),Mathf.Clamp((int)((p.z-b.min.z)/Mathf.Max(.001f,b.size.z)*resolution),0,resolution-1));
    if(!bins.TryGetValue(key,out int previous)||p.y<points[previous].y)bins[key]=i;
   }
   // Include underside/side silhouette extremes as well as the lowest point in
   // each cell: a sucker on a side can become the lowest point as an arm bends.
   int extra=0;for(int x=-2;x<=2;x++)for(int z=-2;z<=2;z++){
    var direction=new Vector3(x,-1,z);float best=float.NegativeInfinity;int chosen=-1;
    foreach(int i in grouped[group]){float score=Vector3.Dot(points[i],direction);if(score>best){best=score;chosen=i;}}
    if(chosen>=0)bins[new Vector2Int(-1,--extra)]=chosen;
   }
   if(group==joints.Length){
    // The mantle, neck and web use different bones even where they overlap in
    // plan view. Keep underside samples for each, so one cannot hide another.
    var bodyBins=new Dictionary<Vector3Int,int>();foreach(int i in grouped[group]){var p=points[i];var key=new Vector3Int(weights[i].boneIndex0,Mathf.FloorToInt(p.x/.06f),Mathf.FloorToInt(p.z/.06f));if(!bodyBins.TryGetValue(key,out int previous)||p.y<points[previous].y)bodyBins[key]=i;}
    foreach(int i in bodyBins.Values)bins[new Vector2Int(-2,--extra)]=i;
   }
   var unique=new HashSet<int>(bins.Values);samples[group]=new Sample[unique.Count];int index=0;foreach(int i in unique)samples[group][index++]=new Sample{vertex=vertices[i],weight=weights[i]};
   var usedBones=new HashSet<int>();foreach(var sample in samples[group]){var w=sample.weight;usedBones.Add(w.boneIndex0);if(w.weight1>0)usedBones.Add(w.boneIndex1);if(w.weight2>0)usedBones.Add(w.boneIndex2);if(w.weight3>0)usedBones.Add(w.boneIndex3);}sampleBones[group]=new int[usedBones.Count];usedBones.CopyTo(sampleBones[group]);
  }
 }
 void RefreshMatrices(){for(int i=0;i<matrices.Length;i++)matrices[i]=bones[i].localToWorldMatrix*bindposes[i];}
 void RefreshMatrices(int group){foreach(int i in sampleBones[group])matrices[i]=bones[i].localToWorldMatrix*bindposes[i];}
 Vector3 Point(Sample sample){var w=sample.weight;var p=sample.vertex;return matrices[w.boneIndex0].MultiplyPoint3x4(p)*w.weight0+matrices[w.boneIndex1].MultiplyPoint3x4(p)*w.weight1+matrices[w.boneIndex2].MultiplyPoint3x4(p)*w.weight2+matrices[w.boneIndex3].MultiplyPoint3x4(p)*w.weight3;}
 float Floor(Vector3 point){
  var key=new Vector2Int(Mathf.FloorToInt(point.x/Cell),Mathf.FloorToInt(point.z/Cell));
  if(floorCache.TryGetValue(key,out var plane))return plane.Height(point);
  var origin=new Vector3((key.x+.5f)*Cell,point.y+2,(key.y+.5f)*Cell);
  int count=Physics.RaycastNonAlloc(origin,Vector3.down,hits,6,ReefSphereBody.SolidMask,QueryTriggerInteraction.Ignore);float floor=float.NegativeInfinity;
  for(int i=0;i<count;i++){var collider=hits[i].collider;var mesh=collider as MeshCollider;if(mesh&&mesh.sharedMesh&&(mesh.sharedMesh.name.IndexOf("seabed",System.StringComparison.OrdinalIgnoreCase)>=0||collider.name.StartsWith("Continuous seabed")||collider.name=="Octopus resting sand support")&&hits[i].point.y>floor){floor=hits[i].point.y;plane=new SandPlane{point=hits[i].point,normal=hits[i].normal};}}
  if(float.IsInfinity(floor)){floor=ground.SandUpperHeight(point);plane=new SandPlane{point=new Vector3(point.x,floor,point.z),normal=Vector3.up};}
  if(!float.IsInfinity(floor)){if(floorCache.Count>=16384)floorCache.Clear();floorCache[key]=plane;return plane.Height(point);}
  return floor;
 }
 float Gap(int group){float gap=float.PositiveInfinity;foreach(var sample in samples[group]){var p=Point(sample);float floor=Floor(p);if(!float.IsInfinity(floor))gap=Mathf.Min(gap,p.y-floor);}return gap;}
 float BodyGap(out float influence){float gap=float.PositiveInfinity;influence=1;foreach(var sample in samples[joints.Length]){var p=Point(sample);float value=p.y-Floor(p);if(value>=gap)continue;gap=value;var w=sample.weight;influence=(fixedBones[w.boneIndex0]?0:w.weight0)+(fixedBones[w.boneIndex1]?0:w.weight1)+(fixedBones[w.boneIndex2]?0:w.weight2)+(fixedBones[w.boneIndex3]?0:w.weight3);}return gap;}
 public void Apply(float[] lifts){
  for(int i=0;i<joints.Length;i++){jointPositions[i]=joints[i].position;jointRotations[i]=joints[i].rotation;}
  RefreshMatrices();float bodyGap=BodyGap(out float bodyInfluence);
  if(!float.IsInfinity(bodyGap))model.position+=Vector3.up*Mathf.Clamp((ContactGap-bodyGap)/Mathf.Max(.1f,bodyInfluence),-.65f,.25f);
  // Preserve the independently planted arm locations when lowering the mantle.
  for(int i=0;i<joints.Length;i++)joints[i].SetPositionAndRotation(jointPositions[i],jointRotations[i]);
  for(int pass=0;pass<3;pass++)for(int i=0;i<joints.Length;i++){
   RefreshMatrices(i);float gap=Gap(i);if(float.IsInfinity(gap))continue;
   // Procedural joints are independent world-space endpoints. Restore children
   // so a proximal correction cannot drag a planted distal segment with it.
   foreach(int j in descendants[i]){jointPositions[j]=joints[j].position;jointRotations[j]=joints[j].rotation;}
   float lift=i<lifts.Length?lifts[i]:0;
   joints[i].position+=Vector3.up*Mathf.Clamp(ArmGap+lift-gap,-.45f,.2f);
   foreach(int j in descendants[i])joints[j].SetPositionAndRotation(jointPositions[j],jointRotations[j]);
  }
  // Neighbouring joints share skin weights. Finish with upward-only corrections
  // so a later segment cannot pull an already fitted underside into the sand.
  for(int finish=0;finish<3;finish++){
  RefreshMatrices();bodyGap=BodyGap(out bodyInfluence);
  if(!float.IsInfinity(bodyGap)){
   for(int i=0;i<joints.Length;i++){jointPositions[i]=joints[i].position;jointRotations[i]=joints[i].rotation;}
   model.position+=Vector3.up*Mathf.Clamp((ContactGap-bodyGap)/Mathf.Max(.1f,bodyInfluence),-.3f,.2f);
   for(int i=0;i<joints.Length;i++)joints[i].SetPositionAndRotation(jointPositions[i],jointRotations[i]);
  }
  for(int i=0;i<joints.Length;i++){
   RefreshMatrices(i);float gap=Gap(i);if(float.IsInfinity(gap)||gap>=ArmGap)continue;
   foreach(int j in descendants[i]){jointPositions[j]=joints[j].position;jointRotations[j]=joints[j].rotation;}
   joints[i].position+=Vector3.up*(ArmGap-gap);
   foreach(int j in descendants[i])joints[j].SetPositionAndRotation(jointPositions[j],jointRotations[j]);
  }
  }
  // The rounded rear mantle has its own support; the lower arm web cannot be
  // used as evidence that this separate part of the body is touching the sand.
  if(mantle)for(int pass=0;pass<3;pass++){
   RefreshMatrices();float gap=float.PositiveInfinity,influence=1;
   foreach(var sample in samples[joints.Length]){var w=sample.weight;if(!mantleBones[w.boneIndex0])continue;var p=Point(sample);float value=p.y-Floor(p);if(value>=gap)continue;gap=value;influence=(mantleBones[w.boneIndex0]?w.weight0:0)+(mantleBones[w.boneIndex1]?w.weight1:0)+(mantleBones[w.boneIndex2]?w.weight2:0)+(mantleBones[w.boneIndex3]?w.weight3:0);}
   if(!float.IsInfinity(gap))mantle.position+=Vector3.up*Mathf.Clamp((ContactGap-gap)/Mathf.Max(.1f,influence),-.25f,.15f);
  }
  // Settling the mantle can pull shared neck vertices down. Lift only that
  // remaining web, preserving the mantle and every planted arm in world space.
  RefreshMatrices();bodyGap=BodyGap(out bodyInfluence);
  if(!float.IsInfinity(bodyGap)&&bodyGap<ContactGap){
   var mantlePosition=mantle?mantle.position:Vector3.zero;
   for(int i=0;i<joints.Length;i++){jointPositions[i]=joints[i].position;jointRotations[i]=joints[i].rotation;}
   model.position+=Vector3.up*Mathf.Clamp((ContactGap-bodyGap)/Mathf.Max(.1f,bodyInfluence),0,.2f);
   if(mantle)mantle.position=mantlePosition;
   for(int i=0;i<joints.Length;i++)joints[i].SetPositionAndRotation(jointPositions[i],jointRotations[i]);
  }
 }
}
}
