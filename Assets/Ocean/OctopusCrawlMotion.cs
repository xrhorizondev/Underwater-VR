using System;
using System.Collections.Generic;
using UnityEngine;
namespace Underwater {
// Distance advances the crawl, but planted distal arms stay fixed in the world.
// The low authored pose supplies anatomy; it is never played as a waving loop.
public sealed class OctopusCrawlMotion:MonoBehaviour {
 public Animation player;public float stride=.65f,stanceFraction=.72f,lift=.1f;
 [HideInInspector]public float[] jointClearance;
 public Vector3 mantleStart,mantleEnd;public float mantleRadius=.4f;
 public float Phase{get;private set;}public int PlantedArms{get;private set;}
 public float MaxPlantSlip{get;private set;}public bool Ready=>ready;
 public string LastObstacle{get;private set;}
 public int BlockedArm{get;private set;}=-1;
 public Vector3[] ContactPoints{get;private set;}
 sealed class Arm {public Transform[] joints=new Transform[6];public Vector3[] neutral=new Vector3[6],anchor=new Vector3[6],from=new Vector3[6],points=new Vector3[6];public Quaternion[] rotation=new Quaternion[6];public float previous,lane,lower,upper,replantPhase,recoveryStart,tuck=1,recovery,startTuck,targetTuck;public bool replant,freeing;}
 readonly Arm[] arms=new Arm[8];readonly float[] offsets={0,.5f,.25f,.75f,.125f,.625f,.375f,.875f};
 readonly int[] starts={1,7,13,19,25,31,37,43};
 readonly RaycastHit[] sweepHits=new RaycastHit[32];readonly Collider[] overlapHits=new Collider[32];
 readonly Vector3[] prediction=new Vector3[6];
 CapsuleCollider clearanceProbe;
 OctopusSandContact sandContact;
 readonly float[] contactLifts=new float[48];
 Transform[] bones;Vector3[] positions,scales;Quaternion[] rotations;OctopusGroundClearance ground;bool ready,restPose,lanesReady;Vector3 heading=Vector3.forward,webPivot;
 public Vector3 JointPosition(int arm,int joint)=>arms[arm].points[joint];
 public Vector3 RenderedJointPosition(int arm,int joint)=>arms[arm].joints[joint].position;
 float idleOffset;Transform mantle;Quaternion mantleRest;
 float idleClock,poseDelta=1f/72;
 public void AdvanceIdle(float dt){poseDelta=Mathf.Max(0,dt);idleClock+=poseDelta;}
 public void Initialize(){
  if(ready)return;if(!player)player=GetComponentInChildren<Animation>();if(!player||!player.clip)throw new InvalidOperationException("Octopus crawl needs its imported rig and clip");
  foreach(var old in GetComponentsInChildren<ReefImportedAnimation>())old.enabled=false;
  // This creature keeps one animated mesh at every visible distance.
  foreach(var detail in GetComponentsInChildren<ReefFishDetail>()){
   if(detail.renderLevels!=null)for(int i=0;i<detail.renderLevels.Length;i++)if(detail.renderLevels[i])detail.renderLevels[i].enabled=i==0;
   var skin=detail.GetComponent<SkinnedMeshRenderer>();if(skin&&detail.full)skin.sharedMesh=detail.full;detail.enabled=false;
  }
  foreach(var stable in GetComponentsInChildren<ReefStableLod>())stable.enabled=false;
  foreach(var lod in GetComponentsInChildren<LODGroup>()){lod.ForceLOD(0);lod.enabled=false;}
  foreach(var skin in player.GetComponentsInChildren<SkinnedMeshRenderer>()){skin.quality=SkinQuality.Bone4;skin.updateWhenOffscreen=true;}player.enabled=false;player.playAutomatically=false;player.Stop();player.clip.SampleAnimation(player.gameObject,0);
  ground=GetComponent<OctopusGroundClearance>();bones=player.GetComponentsInChildren<Transform>();positions=new Vector3[bones.Length];scales=new Vector3[bones.Length];rotations=new Quaternion[bones.Length];
  var named=new Dictionary<string,Transform>();for(int i=0;i<bones.Length;i++){positions[i]=bones[i].localPosition;scales[i]=bones[i].localScale;rotations[i]=bones[i].localRotation;named[bones[i].name]=bones[i];}
  ContactPoints=new Vector3[8];
  for(int a=0;a<8;a++){
   var arm=arms[a]=new Arm();arm.previous=offsets[a];arm.recoveryStart=stanceFraction;
   for(int j=0;j<6;j++){
    string name="L_LegA_jnt2."+(starts[a]+j).ToString("000");if(!named.TryGetValue(name,out var joint))throw new InvalidOperationException("Missing octopus joint "+name);
    arm.joints[j]=joint;arm.neutral[j]=transform.InverseTransformPoint(joint.position);arm.rotation[j]=Quaternion.Inverse(transform.rotation)*joint.rotation;
    arm.anchor[j]=arm.from[j]=arm.points[j]=OnSand(joint.position,j,a);}
  }
  webPivot=named.TryGetValue("C_Root_Jnt",out var web)?transform.InverseTransformPoint(web.position):Vector3.zero;
  foreach(var arm in arms){var radial=arm.neutral[0]-webPivot;arm.lane=Mathf.Atan2(radial.x,radial.z)*Mathf.Rad2Deg;}
  for(int a=0;a<8;a++){float left=360,right=360;for(int b=0;b<8;b++)if(a!=b){left=Mathf.Min(left,Mathf.Repeat(arms[a].lane-arms[b].lane,360));right=Mathf.Min(right,Mathf.Repeat(arms[b].lane-arms[a].lane,360));}arms[a].lower=-left*.32f;arms[a].upper=right*.32f;}
  lanesReady=true;for(int a=0;a<8;a++)for(int j=0;j<6;j++)arms[a].anchor[j]=arms[a].from[j]=arms[a].points[j]=OnSand(transform.TransformPoint(arms[a].neutral[j]),j,a);
  var contactJoints=new Transform[48];for(int a=0;a<8;a++)for(int j=0;j<6;j++)contactJoints[a*6+j]=arms[a].joints[j];
  var contactSkin=player.GetComponentInChildren<SkinnedMeshRenderer>();
  if(contactSkin&&ground)sandContact=new OctopusSandContact(contactSkin,player.transform,ground,contactJoints);
  idleOffset=Mathf.Repeat(transform.position.x*.731f+transform.position.z*.317f,1)*Mathf.PI*2;
  if(named.TryGetValue("C_Neck_jnt",out mantle))mantleRest=mantle.localRotation;
  ready=true;ApplyPose();
 }
 Vector3 ArmLane(Vector3 point,int joint,int index){
  if(!lanesReady||joint==0)return point;var arm=arms[index];var local=transform.InverseTransformPoint(point);var radial=local-webPivot;float length=new Vector2(radial.x,radial.z).magnitude;
  float angle=Mathf.Atan2(radial.x,radial.z)*Mathf.Rad2Deg;float delta=Mathf.DeltaAngle(arm.lane,angle);angle=(arm.lane+Mathf.Clamp(delta,arm.lower,arm.upper))*Mathf.Deg2Rad;
  float baseLength=Vector2.Distance(new Vector2(arm.neutral[0].x,arm.neutral[0].z),new Vector2(webPivot.x,webPivot.z));float normalLength=Vector2.Distance(new Vector2(arm.neutral[joint].x,arm.neutral[joint].z),new Vector2(webPivot.x,webPivot.z));length=Mathf.Min(length,Mathf.Lerp(baseLength,normalLength,arm.tuck)+.22f*arm.tuck);
  local.x=webPivot.x+Mathf.Sin(angle)*length;local.z=webPivot.z+Mathf.Cos(angle)*length;return transform.TransformPoint(local);
 }
 bool NeedsReplant(Arm arm){var radial=transform.InverseTransformPoint(arm.anchor[5])-webPivot;float delta=Mathf.DeltaAngle(arm.lane,Mathf.Atan2(radial.x,radial.z)*Mathf.Rad2Deg);return delta<arm.lower*1.1f||delta>arm.upper*1.1f;}
 float ArmFloor(Vector3 point,float radius){
  float floor=ground.SandUpperHeight(point);float width=Mathf.Clamp(radius,.06f,.24f);
  for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){float y=ground.SandUpperHeight(point+new Vector3(x*width,0,z*width));if(!float.IsInfinity(y))floor=Mathf.Max(floor,y);}return floor;
 }
 Vector3 OnSand(Vector3 point,int joint,int arm,Vector3 rootDelta=default(Vector3)){
  point=ArmLane(point-rootDelta,joint,arm)+rootDelta;
  float radius=jointClearance!=null&&jointClearance.Length==48?jointClearance[arm*6+joint]:Mathf.Lerp(.12f,.045f,joint/5f);
  if(joint>=3)radius+=.04f; // Tip curl/rotation margin over the wider terrain route.
  radius+=(1-arms[arm].tuck)*.35f;
  if(ground){float y=ArmFloor(point,radius);if(!float.IsInfinity(y)&&!float.IsNaN(y))point.y=y+radius+.025f;}
  // Reaching must not plant an arm through a rock and pin the next body step.
  if(joint>0&&arms[arm]!=null){
   var origin=transform.TransformPoint(arms[arm].neutral[0])+rootDelta;var reach=point-origin;float length=reach.magnitude;
   if(length>.001f){int count=Physics.SphereCastNonAlloc(origin,.11f,reach/length,sweepHits,length,ReefSphereBody.SolidMask,QueryTriggerInteraction.Ignore);float clear=length;
    for(int h=0;h<count;h++)if(!Sand(sweepHits[h].collider))clear=Mathf.Min(clear,Mathf.Max(0,sweepHits[h].distance-.04f));
    if(clear<length){point=origin+reach/length*clear;if(ground){float floor=ArmFloor(point,radius);if(!float.IsInfinity(floor))point.y=Mathf.Max(point.y,floor+radius+.025f);}}
   }
  }
  return point;
 }
 public void Step(Vector3 actualDisplacement){
  Initialize();if(restPose){restPose=false;for(int a=0;a<8;a++){var arm=arms[a];arm.replant=false;float u=Mathf.Repeat(Phase+offsets[a],1);arm.recoveryStart=u>=stanceFraction?u:stanceFraction;for(int j=0;j<6;j++)arm.anchor[j]=arm.from[j]=arm.points[j];}}var flat=Vector3.ProjectOnPlane(actualDisplacement,Vector3.up);float distance=flat.magnitude;
  if(distance>2)return; // Habitat placement is not a crawl stroke.
  if(distance>.000001f){heading=Vector3.Slerp(heading,flat/distance,Mathf.Clamp01(distance*8));Phase+=distance/Mathf.Max(.1f,stride);foreach(var arm in arms)if(!arm.freeing)arm.tuck=Mathf.MoveTowards(arm.tuck,1,distance*.12f);}
  ApplyPose();
 }
 public void FreeBlockedArm(float dt,bool blocked){
  Initialize();bool active=false;foreach(var arm in arms)if(arm.freeing)active=true;
  if(!active&&(!blocked||BlockedArm<0))return;
  if(blocked&&!active&&BlockedArm>=0){var arm=arms[BlockedArm];arm.freeing=true;arm.recovery=0;arm.startTuck=arm.tuck;arm.targetTuck=Mathf.Max(.55f,arm.tuck-.2f);arm.replant=false;for(int j=0;j<6;j++)arm.from[j]=arm.points[j];}
  for(int a=0;a<arms.Length;a++){var arm=arms[a];if(arm.freeing){arm.recovery=Mathf.Min(1,arm.recovery+Mathf.Max(0,dt)/.7f);arm.tuck=Mathf.Lerp(arm.startTuck,arm.targetTuck,Mathf.SmoothStep(0,1,arm.recovery));if(arm.recovery>=1){arm.freeing=false;float u=Mathf.Repeat(Phase+offsets[a],1);arm.recoveryStart=u>=stanceFraction?u:stanceFraction;for(int j=0;j<6;j++)arm.anchor[j]=arm.from[j]=arm.points[j];}}}
  ApplyPose();
 }
 public void Rest(float dt){
  Initialize();if(!restPose){foreach(var arm in arms){arm.replant=false;for(int j=0;j<6;j++)arm.anchor[j]=arm.from[j]=arm.points[j];}restPose=true;}
  for(int a=0;a<8;a++)for(int j=1;j<6;j++){
   var arm=arms[a];var goal=OnSand(transform.TransformPoint(arm.neutral[j]),j,a);arm.anchor[j]=Vector3.MoveTowards(arm.anchor[j],goal,Mathf.Max(0,dt)*.1f);
  }
  ApplyPose();
 }
 public bool ClearSweep(Vector3 delta){
  Initialize();
  if(!ClearCapsule(transform.TransformPoint(mantleStart),transform.TransformPoint(mantleEnd),mantleRadius,delta,delta)){BlockedArm=-1;LastObstacle="mantle "+LastObstacle;return false;}
  for(int index=0;index<arms.Length;index++){var arm=arms[index];for(int j=0;j<6;j++)prediction[j]=PredictPoint(index,j,delta);for(int j=0;j<5;j++){
   var a=arm.joints[j].position;var b=arm.joints[j+1].position;float radius=Mathf.Lerp(.11f,.035f,j/4f);
   var nextA=prediction[j];var nextB=prediction[j+1];
   if(!ClearCapsule(a,b,radius,nextA-a,nextB-b,false)){BlockedArm=index;LastObstacle="arm "+index+" joint "+j+" "+LastObstacle;return false;}
  }}
  return true;
 }
 Vector3 PredictPoint(int index,int joint,Vector3 delta){
  var arm=arms[index];var flat=Vector3.ProjectOnPlane(delta,Vector3.up);float phase=Phase+flat.magnitude/Mathf.Max(.1f,stride);float u=Mathf.Repeat(phase+offsets[index],1);float weight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.65f,joint/5f));
  var original=transform.TransformPoint(arm.neutral[joint])+delta;var neutral=Vector3.Lerp(original,OnSand(original,joint,index,delta),Mathf.SmoothStep(0,1,joint/2f));
  bool wrapping=u<arm.previous;bool planted=u<stanceFraction&&!arm.replant&&!arm.freeing;
  if(planted){var anchor=wrapping?OnSand(arm.points[joint],joint,index,delta):arm.anchor[joint];return Vector3.Lerp(neutral,anchor,weight);}
  float v=arm.freeing?arm.recovery:arm.replant?Mathf.Clamp01((phase-arm.replantPhase)/.22f):Mathf.Clamp01((u-arm.recoveryStart)/Mathf.Max(.001f,1-arm.recoveryStart));
  var forward=flat.sqrMagnitude>.000001f?Vector3.Slerp(heading,flat.normalized,Mathf.Clamp01(flat.magnitude*8)):heading;
  var reach=OnSand(neutral+forward*stride*stanceFraction*.5f*weight,joint,index,delta);var from=u>=stanceFraction&&arm.previous<stanceFraction?arm.anchor[joint]:arm.from[joint];var point=Vector3.Lerp(from,reach,Mathf.SmoothStep(0,1,v));point.y+=Mathf.Sin(v*Mathf.PI)*Mathf.Sin(v*Mathf.PI)*lift*weight;point=Vector3.Lerp(neutral,point,weight);
  return ArmLane(point-delta,joint,index)+delta;
 }
 bool ClearCapsule(Vector3 a,Vector3 b,float radius,Vector3 deltaA,Vector3 deltaB,bool sweep=true){
   var delta=(deltaA+deltaB)*.5f;
   float distance=delta.magnitude;
   int count=Physics.OverlapCapsuleNonAlloc(a+deltaA,b+deltaB,radius,overlapHits,ReefSphereBody.SolidMask,QueryTriggerInteraction.Ignore);if(count==overlapHits.Length)return false;
   for(int h=0;h<count;h++)if(!Sand(overlapHits[h])&&!NonDeepening(overlapHits[h],a,b,radius,deltaA,deltaB))return false;
   if(!sweep||distance<.000001f)return true;
   count=Physics.CapsuleCastNonAlloc(a,b,radius,delta/distance,sweepHits,distance+.03f,ReefSphereBody.SolidMask,QueryTriggerInteraction.Ignore);if(count==sweepHits.Length)return false;
   for(int h=0;h<count;h++)if(!Sand(sweepHits[h].collider)&&!NonDeepening(sweepHits[h].collider,a,b,radius,deltaA,deltaB))return false;
  return true;
 }
 bool NonDeepening(Collider obstacle,Vector3 a,Vector3 b,float radius,Vector3 deltaA,Vector3 deltaB){
  if(!Penetration(obstacle,a,b,radius,out float before)){LastObstacle=obstacle.name+" new contact";return false;}
  bool intersects=Penetration(obstacle,a+deltaA,b+deltaB,radius,out float after);
  if(!intersects||after<=before+.00001f)return true;LastObstacle=obstacle.name+" penetration "+before+" -> "+after;return false;
 }
 bool Penetration(Collider obstacle,Vector3 a,Vector3 b,float radius,out float depth){
  if(!clearanceProbe){var go=new GameObject("Octopus clearance query"){hideFlags=HideFlags.HideAndDontSave};clearanceProbe=go.AddComponent<CapsuleCollider>();clearanceProbe.enabled=false;}
  clearanceProbe.radius=radius;clearanceProbe.height=Vector3.Distance(a,b)+2*radius;
  return Physics.ComputePenetration(clearanceProbe,(a+b)*.5f,Quaternion.FromToRotation(Vector3.up,b-a),obstacle,obstacle.transform.position,obstacle.transform.rotation,out _,out depth);
 }
 void OnDestroy(){if(clearanceProbe){if(Application.isPlaying)Destroy(clearanceProbe.gameObject);else DestroyImmediate(clearanceProbe.gameObject);}}
 static bool Sand(Collider collider){var mesh=collider as MeshCollider;return mesh&&((mesh.sharedMesh&&mesh.sharedMesh.name.IndexOf("seabed",StringComparison.OrdinalIgnoreCase)>=0)||collider.name.StartsWith("Continuous seabed")||collider.name=="Octopus resting sand support");}
 void ApplyPose(){
  for(int i=0;i<bones.Length;i++){bones[i].localPosition=positions[i];bones[i].localRotation=rotations[i];bones[i].localScale=scales[i];}
  PlantedArms=0;int replanting=0;foreach(var arm in arms)if(arm.replant||arm.freeing)replanting++;
  for(int a=0;a<8;a++){
   var arm=arms[a];float u=Mathf.Repeat(Phase+offsets[a],1);
   if(arm.replant&&Phase-arm.replantPhase>=.22f){
    // A corrective step can finish in the middle of the normal swing. Resume
    // from this pose/time, rather than jumping back to its old takeoff pose.
    arm.replant=false;replanting--;arm.recoveryStart=u>=stanceFraction?u:stanceFraction;
    for(int j=0;j<6;j++)arm.anchor[j]=arm.from[j]=arm.points[j];
   }
   if(u<arm.previous&&!arm.replant&&!arm.freeing){arm.recoveryStart=stanceFraction;for(int j=0;j<6;j++)arm.anchor[j]=arm.points[j];}
   if(u>=stanceFraction&&arm.previous<stanceFraction&&!arm.replant&&!arm.freeing){arm.recoveryStart=stanceFraction;for(int j=0;j<6;j++)arm.from[j]=arm.anchor[j];}
   if(!restPose&&!arm.replant&&!arm.freeing&&replanting==0&&u<stanceFraction&&NeedsReplant(arm)){arm.replant=true;arm.replantPhase=Phase;replanting++;for(int j=0;j<6;j++)arm.from[j]=arm.points[j];}
   bool planted=restPose||u<stanceFraction&&!arm.replant&&!arm.freeing;if(planted)PlantedArms++;
   for(int j=0;j<6;j++){
    float weight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.65f,j/5f));var original=transform.TransformPoint(arm.neutral[j]);var neutral=Vector3.Lerp(original,OnSand(original,j,a),Mathf.SmoothStep(0,1,j/2f));
    Vector3 point;contactLifts[a*6+j]=0;
    if(planted){point=Vector3.Lerp(neutral,arm.anchor[j],weight);if(j==5)MaxPlantSlip=Mathf.Max(MaxPlantSlip,Vector3.Distance(point,arm.anchor[j]));}
    else{float v=arm.freeing?arm.recovery:arm.replant?Mathf.Clamp01((Phase-arm.replantPhase)/.22f):Mathf.Clamp01((u-arm.recoveryStart)/Mathf.Max(.001f,1-arm.recoveryStart));var reach=OnSand(neutral+heading*stride*stanceFraction*.5f*weight,j,a);point=Vector3.Lerp(arm.from[j],reach,Mathf.SmoothStep(0,1,v));point.y+=Mathf.Sin(v*Mathf.PI)*Mathf.Sin(v*Mathf.PI)*lift*weight;point=Vector3.Lerp(neutral,point,weight);point=ArmLane(point,j,a);}
    if(!planted){float v=arm.freeing?arm.recovery:arm.replant?Mathf.Clamp01((Phase-arm.replantPhase)/.22f):Mathf.Clamp01((u-arm.recoveryStart)/Mathf.Max(.001f,1-arm.recoveryStart));contactLifts[a*6+j]=Mathf.Sin(v*Mathf.PI)*Mathf.Sin(v*Mathf.PI)*lift*weight;}
    // Subtle tissue motion keeps planted tips fixed and only lifts the middle arm.
    float breath=idleClock*.85f+idleOffset+a*.79f;
    point.y+=(1+Mathf.Sin(breath+j*.55f))*.015f*Mathf.Sin(j/5f*Mathf.PI);
    // Terrain/lane constraints can change a reach target discontinuously.
    // The tissue reaches that target at a bounded speed instead of flickering.
    arm.points[j]=j==0?point:Vector3.MoveTowards(arm.points[j],point,.8f*poseDelta);
   }
   // Write global poses in chain order; endpoints in the source rig are roots.
   for(int j=0;j<6;j++){
    int lo=Mathf.Max(0,j-1),hi=Mathf.Min(5,j+1);var from=transform.TransformVector(arm.neutral[hi]-arm.neutral[lo]);var to=arm.points[hi]-arm.points[lo];
    arm.joints[j].SetPositionAndRotation(arm.points[j],(j==0?Quaternion.identity:Quaternion.FromToRotation(from,to))*transform.rotation*arm.rotation[j]);
   }
   ContactPoints[a]=arm.points[5];arm.previous=u;
  }
  if(mantle)mantle.localRotation=mantleRest*Quaternion.Euler(Mathf.Sin(idleClock*.85f+idleOffset)*1.8f,0,Mathf.Sin(idleClock*.63f+idleOffset)*1.2f);
  sandContact?.Apply(contactLifts);
 }
}
}
