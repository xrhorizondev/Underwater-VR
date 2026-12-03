using UnityEngine;
namespace Underwater {
// A sheltering moray withdraws along the substrate without an aerial escape routine.
public sealed class CurledMorayEncounter:MonoBehaviour {
 public enum Phase {Resting,Rising,Uncurling,Swimming,Curling,Settling}
 public MorayReferenceMotion referenceMotion;
 public Animation animationPlayer;public AnimationClip restClip,swimClip;public SkinnedMeshRenderer skin;
 public Collider[] touchVolumes;public Bounds restBounds,travelBounds;
 public float swimSpeed=.48f,escapeDistance=2.7f,contactPadding=.025f;
 public Phase State{get;private set;}=Phase.Resting;
 public Vector3 Destination{get;private set;}public int CompletedEscapes{get;private set;}
 public float LastTravel{get;private set;}public float AnimationClock=>clock;public string LastPlanFailure{get;private set;}
 ReefSphereBody body;ReefAnimalClearance clearance;ReefCreatureInfo info;Transform[] bones;
 Vector3[] bonePositions,boneScales;Quaternion[] restingRotations;Vector3 retreatStart;float clock,stateTime,cooldown,travelDuration;bool ready,contactLatch;
 public float ReactionWeight{get;private set;}
 Vector3 localTravelForward;
 public Vector3 ForwardDirection=>Vector3.ProjectOnPlane(transform.TransformDirection(localTravelForward),Vector3.up).normalized;
 void FitForwardDirection(){
  // Use the visible head/neck, since the imported model can be rotated inside its actor.
  Transform head=null,neck=null;float nearest=float.PositiveInfinity;
  foreach(var bone in bones)if(bone.name=="Head"){head=bone;break;}
  if(head)foreach(var bone in bones)if(bone.name.StartsWith("Spine")){float distance=(head.position-bone.position).sqrMagnitude;if(distance>.000001f&&distance<nearest){nearest=distance;neck=bone;}}
  var forward=head&&neck?head.position-neck.position:transform.forward;
  localTravelForward=transform.InverseTransformDirection(forward.normalized);
 }
 Vector3[] sandVertices,sandPoints;BoneWeight[] sandWeights;Matrix4x4[] sandBindposes,sandMatrices;
 readonly Vector3[] sandSupports=new Vector3[12];readonly bool[] sandFound=new bool[12];
 void FitSandSupport(){
  // Cache mesh data once, then follow the animated underside without frame allocations.
  if(sandVertices==null){var mesh=skin.sharedMesh;sandVertices=mesh.vertices;sandWeights=mesh.boneWeights;sandBindposes=mesh.bindposes;sandMatrices=new Matrix4x4[bones.Length];sandPoints=new Vector3[sandVertices.Length];clearance.groundSupportPoints=sandSupports;clearance.clearance=.008f;}
  var vertices=sandVertices;var weights=sandWeights;var matrices=sandMatrices;var inverse=transform.worldToLocalMatrix;for(int i=0;i<matrices.Length;i++)matrices[i]=inverse*bones[i].localToWorldMatrix*sandBindposes[i];var points=sandPoints;var bounds=new Bounds();
  for(int i=0;i<vertices.Length;i++){var w=weights[i];var p=vertices[i];points[i]=matrices[w.boneIndex0].MultiplyPoint3x4(p)*w.weight0+matrices[w.boneIndex1].MultiplyPoint3x4(p)*w.weight1+matrices[w.boneIndex2].MultiplyPoint3x4(p)*w.weight2+matrices[w.boneIndex3].MultiplyPoint3x4(p)*w.weight3;if(i==0)bounds=new Bounds(points[i],Vector3.zero);else bounds.Encapsulate(points[i]);}
  int axis=bounds.size.x>bounds.size.z?0:2;var supports=sandSupports;var found=sandFound;System.Array.Clear(found,0,found.Length);
  foreach(var p in points){int bin=Mathf.Clamp(Mathf.FloorToInt((p[axis]-bounds.min[axis])/Mathf.Max(.001f,bounds.size[axis])*12),0,11);if(!found[bin]||p.y<supports[bin].y){supports[bin]=p;found[bin]=true;}}
  for(int i=0;i<12;i++)if(!found[i])supports[i]=bounds.center-Vector3.up*bounds.extents.y;
  restBounds=bounds;clearance.animatedBody=bounds;

 }
 void FollowSand(){
  FitSandSupport();
  if(clearance.RequiredHeight(transform.position,transform.rotation,out var height))transform.position=new Vector3(transform.position.x,height,transform.position.z);
 }
 public void Initialize(){if(ready)return;ready=true;body=GetComponent<ReefSphereBody>();clearance=GetComponent<ReefAnimalClearance>();info=GetComponent<ReefCreatureInfo>();animationPlayer.enabled=false;animationPlayer.playAutomatically=false;if(referenceMotion){referenceMotion.externallyDriven=true;referenceMotion.resting=true;referenceMotion.Sample(0);}else restClip.SampleAnimation(animationPlayer.gameObject,0);bones=skin.bones;bonePositions=new Vector3[bones.Length];boneScales=new Vector3[bones.Length];restingRotations=new Quaternion[bones.Length];for(int i=0;i<bones.Length;i++){bonePositions[i]=bones[i].localPosition;boneScales[i]=bones[i].localScale;restingRotations[i]=bones[i].localRotation;}clearance.animatedBody=restBounds;FitSandSupport();if(clearance.RequiredHeight(transform.position,transform.rotation,out var groundY))transform.position=new Vector3(transform.position.x,groundY,transform.position.z);body.centerOffset=restBounds.center;}
 void Update(){var d=Diver.Instance;if(!d||d.MenuOpen||!ReefSimulationRange.Active(transform))return;Step(Mathf.Min(Time.deltaTime,.05f),d.LeftPalm,d.RightPalm,d.LeftFingertip,d.RightFingertip);if(d.Head&&(HandDistance(d.Head.position)<.205f||HandDistance(d.Head.position-Vector3.up*.35f)<.25f))RequestTouch(d.Head.position);if(!UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.Head).isValid&&Input.GetMouseButtonDown(0)&&d.Head)TryDesktopTouch(d.Head.GetComponent<Camera>().ScreenPointToRay(Input.mousePosition));}
 public bool TryDesktopTouch(Ray ray,float maxDistance=2){Initialize();if(Diver.Instance&&Diver.Instance.MenuOpen)return false;if(!Physics.Raycast(ray,out var hit,maxDistance,(1<<2)|(1<<8)|(1<<9),QueryTriggerInteraction.Collide))return false;if(touchVolumes!=null)foreach(var c in touchVolumes)if(c&&c==hit.collider)return RequestTouch(hit.point);return false;}
 public float HandDistance(Vector3 hand){float distance=float.PositiveInfinity;if(touchVolumes!=null)foreach(var c in touchVolumes)if(c&&c.enabled&&c.gameObject.activeInHierarchy)distance=Mathf.Min(distance,Vector3.Distance(hand,c.ClosestPoint(hand)));return distance;}
 public bool CanEscape(Vector3 source){Initialize();return Plan(source);}
 bool Plan(Vector3 source){
  // Try shorter routes ahead if blocked; never divert sideways or reverse.
  if(localTravelForward.sqrMagnitude<.000001f)FitForwardDirection();
  var direction=ForwardDirection;
  if(direction.sqrMagnitude<.01f){LastPlanFailure="No horizontal forward direction";return false;}
  foreach(float distance in new[]{Mathf.Clamp(escapeDistance,1.2f,2.7f),1.2f,.7f}){
   var goal=transform.position+direction*distance;var previous=transform.position;bool valid=true;
   for(int i=1;i<=24;i++){var point=Vector3.Lerp(transform.position,goal,i/24f);if(!clearance.RequiredHeight(point,transform.rotation,out var height)){valid=false;break;}point.y=height;
    var delta=point-previous;if(Mathf.Abs(delta.y)>Mathf.Max(.025f,distance/24f*.65f)||!body.Clear(point)||Physics.SphereCast(previous+transform.TransformVector(body.centerOffset),body.radius,delta.normalized,out _,delta.magnitude+.015f,ReefSphereBody.SolidMask,QueryTriggerInteraction.Ignore)){valid=false;break;}previous=point;
   }
   if(!valid)continue;Destination=previous;LastPlanFailure="";return true;
  }
  LastPlanFailure="Forward sand route obstructed";return false;
 }
 public bool RequestTouch(Vector3 source){Initialize();if(State!=Phase.Resting||cooldown>0)return false;if(!Plan(source))return false;retreatStart=transform.position;travelDuration=Vector3.Distance(retreatStart,Destination)/Mathf.Clamp(swimSpeed,.12f,.55f);stateTime=0;LastTravel=0;State=Phase.Swimming;info?.Reveal();return true;}
 public void Step(float dt,Vector3? left=null,Vector3? right=null,Vector3? leftTip=null,Vector3? rightTip=null){
  Initialize();if(dt<=0)return;stateTime+=dt;cooldown=Mathf.Max(0,cooldown-dt);
  float nearest=float.PositiveInfinity;Vector3 source=transform.position;
  Check(left,ref nearest,ref source);Check(right,ref nearest,ref source);Check(leftTip,ref nearest,ref source);Check(rightTip,ref nearest,ref source);
  if(nearest>.1f)contactLatch=false;if(nearest<=contactPadding&&!contactLatch)contactLatch=RequestTouch(source);
  // Idle breathing uses time; swimming advances with actual travel below.
  if(State==Phase.Resting)clock+=dt;
  float finish=travelDuration+1.6f;
  ReactionWeight=State==Phase.Resting?0:Mathf.SmoothStep(0,1,stateTime/.9f)*(1-Mathf.SmoothStep(0,1,(stateTime-finish)/1.4f));

  if(referenceMotion){referenceMotion.externallyDriven=true;referenceMotion.resting=State==Phase.Resting;referenceMotion.Sample(clock,ReactionWeight);}else (State==Phase.Resting?restClip:(swimClip?swimClip:restClip)).SampleAnimation(animationPlayer.gameObject,Mathf.Repeat(clock,(State==Phase.Resting?restClip:(swimClip?swimClip:restClip)).length));
  for(int i=0;i<bones.Length;i++){bones[i].localPosition=bonePositions[i];bones[i].localScale=boneScales[i];}
  if(!referenceMotion&&State!=Phase.Resting)for(int i=0;i<bones.Length;i++)bones[i].localRotation=Quaternion.Slerp(restingRotations[i],bones[i].localRotation,ReactionWeight);
  FollowSand();
  if(State==Phase.Resting)return;
  var before=transform.position;float t=Mathf.Clamp01((stateTime-.8f)/(travelDuration+.8f));var target=Vector3.Lerp(retreatStart,Destination,t*t*(3-2*t));
  if(clearance.RequiredHeight(target,transform.rotation,out var height))target.y=height;
  body.Move(Vector3.ClampMagnitude(target-transform.position,Mathf.Clamp(swimSpeed,.12f,.55f)*dt));LastTravel+=(transform.position-before).magnitude;clock+=Vector3.ProjectOnPlane(transform.position-before,Vector3.up).magnitude/.48f;
  if(stateTime>=finish)State=Phase.Settling;
  if(stateTime>=finish+1.4f){State=Phase.Resting;ReactionWeight=0;if(referenceMotion)referenceMotion.Sample(clock,0);else restClip.SampleAnimation(animationPlayer.gameObject,Mathf.Repeat(clock,restClip.length));CompletedEscapes++;cooldown=6;}
  FollowSand();
 }
 void Check(Vector3? hand,ref float nearest,ref Vector3 source){if(!hand.HasValue)return;float d=HandDistance(hand.Value);if(d<nearest){nearest=d;source=hand.Value;}}
}
}
