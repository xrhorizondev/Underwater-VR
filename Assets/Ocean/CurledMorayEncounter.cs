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
 void FitSandSupport(){
  // Bake once at startup: the replaced reference mesh differs from the old envelope.
  var mesh=skin.sharedMesh;var vertices=mesh.vertices;var weights=mesh.boneWeights;var matrices=new Matrix4x4[skin.bones.Length];for(int i=0;i<matrices.Length;i++)matrices[i]=transform.worldToLocalMatrix*skin.bones[i].localToWorldMatrix*mesh.bindposes[i];var points=new Vector3[vertices.Length];var bounds=new Bounds();
  for(int i=0;i<vertices.Length;i++){var w=weights[i];var p=vertices[i];points[i]=matrices[w.boneIndex0].MultiplyPoint3x4(p)*w.weight0+matrices[w.boneIndex1].MultiplyPoint3x4(p)*w.weight1+matrices[w.boneIndex2].MultiplyPoint3x4(p)*w.weight2+matrices[w.boneIndex3].MultiplyPoint3x4(p)*w.weight3;if(i==0)bounds=new Bounds(points[i],Vector3.zero);else bounds.Encapsulate(points[i]);}
  int axis=bounds.size.x>bounds.size.z?0:2;var supports=new Vector3[12];var found=new bool[12];
  foreach(var p in points){int bin=Mathf.Clamp(Mathf.FloorToInt((p[axis]-bounds.min[axis])/Mathf.Max(.001f,bounds.size[axis])*12),0,11);if(!found[bin]||p.y<supports[bin].y){supports[bin]=p;found[bin]=true;}}
  var list=new System.Collections.Generic.List<Vector3>();for(int i=0;i<12;i++)if(found[i])list.Add(supports[i]);clearance.groundSupportPoints=list.ToArray();clearance.clearance=.008f;
  restBounds=bounds;clearance.animatedBody=bounds;

 }
 public void Initialize(){if(ready)return;ready=true;body=GetComponent<ReefSphereBody>();clearance=GetComponent<ReefAnimalClearance>();info=GetComponent<ReefCreatureInfo>();animationPlayer.enabled=false;animationPlayer.playAutomatically=false;if(referenceMotion){referenceMotion.externallyDriven=true;referenceMotion.resting=true;referenceMotion.Sample(0);}else restClip.SampleAnimation(animationPlayer.gameObject,0);bones=skin.bones;bonePositions=new Vector3[bones.Length];boneScales=new Vector3[bones.Length];restingRotations=new Quaternion[bones.Length];for(int i=0;i<bones.Length;i++){bonePositions[i]=bones[i].localPosition;boneScales[i]=bones[i].localScale;restingRotations[i]=bones[i].localRotation;}clearance.animatedBody=restBounds;FitSandSupport();if(clearance.RequiredHeight(transform.position,transform.rotation,out var groundY))transform.position=new Vector3(transform.position.x,groundY,transform.position.z);body.centerOffset=restBounds.center;}
 void Update(){var d=Diver.Instance;if(!d||d.MenuOpen||!ReefSimulationRange.Active(transform))return;Step(Mathf.Min(Time.deltaTime,.05f),d.LeftPalm,d.RightPalm,d.LeftFingertip,d.RightFingertip);if(d.Head&&(HandDistance(d.Head.position)<.205f||HandDistance(d.Head.position-Vector3.up*.35f)<.25f))RequestTouch(d.Head.position);if(!UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.Head).isValid&&Input.GetMouseButtonDown(0)&&d.Head)TryDesktopTouch(d.Head.GetComponent<Camera>().ScreenPointToRay(Input.mousePosition));}
 public bool TryDesktopTouch(Ray ray,float maxDistance=2){Initialize();if(Diver.Instance&&Diver.Instance.MenuOpen)return false;if(!Physics.Raycast(ray,out var hit,maxDistance,(1<<2)|(1<<8)|(1<<9),QueryTriggerInteraction.Collide))return false;if(touchVolumes!=null)foreach(var c in touchVolumes)if(c&&c==hit.collider)return RequestTouch(hit.point);return false;}
 public float HandDistance(Vector3 hand){float distance=float.PositiveInfinity;if(touchVolumes!=null)foreach(var c in touchVolumes)if(c&&c.enabled&&c.gameObject.activeInHierarchy)distance=Mathf.Min(distance,Vector3.Distance(hand,c.ClosestPoint(hand)));return distance;}
 public bool CanEscape(Vector3 source){Initialize();return Plan(source);}
 bool Plan(Vector3 source){
  // Check the whole route on the substrate, including intermediate support.
  var away=Vector3.ProjectOnPlane(transform.position-source,Vector3.up).normalized;if(away.sqrMagnitude<.01f)away=-transform.forward;
  foreach(float distance in new[]{Mathf.Clamp(escapeDistance,1.2f,2.7f),1.2f,.7f})foreach(float angle in new[]{0f,35f,-35f,70f,-70f,110f,-110f,180f}){
   var direction=Quaternion.AngleAxis(angle,Vector3.up)*away;var goal=transform.position+direction*distance;var previous=transform.position;bool valid=true;
   for(int i=1;i<=24;i++){var point=Vector3.Lerp(transform.position,goal,i/24f);if(!clearance.RequiredHeight(point,transform.rotation,out var height)){valid=false;break;}point.y=height;
    var delta=point-previous;if(Mathf.Abs(delta.y)>Mathf.Max(.025f,distance/24f*.65f)||!body.Clear(point)||Physics.SphereCast(previous+transform.TransformVector(body.centerOffset),body.radius,delta.normalized,out _,delta.magnitude+.015f,ReefSphereBody.SolidMask,QueryTriggerInteraction.Ignore)){valid=false;break;}previous=point;
   }
   if(!valid)continue;Destination=previous;LastPlanFailure="";return true;
  }
  LastPlanFailure="Shelter retreat obstructed";return false;
 }
 public bool RequestTouch(Vector3 source){Initialize();if(State!=Phase.Resting||cooldown>0)return false;if(!Plan(source))return false;retreatStart=transform.position;travelDuration=Vector3.Distance(retreatStart,Destination)/Mathf.Clamp(swimSpeed*.5f,.12f,.28f);stateTime=0;clock=0;LastTravel=0;State=Phase.Swimming;info?.Reveal();return true;}
 public void Step(float dt,Vector3? left=null,Vector3? right=null,Vector3? leftTip=null,Vector3? rightTip=null){
  Initialize();if(dt<=0)return;stateTime+=dt;cooldown=Mathf.Max(0,cooldown-dt);
  float nearest=float.PositiveInfinity;Vector3 source=transform.position;
  Check(left,ref nearest,ref source);Check(right,ref nearest,ref source);Check(leftTip,ref nearest,ref source);Check(rightTip,ref nearest,ref source);
  if(nearest>.1f)contactLatch=false;if(nearest<=contactPadding&&!contactLatch)contactLatch=RequestTouch(source);
  if(State==Phase.Resting)return;
  float finish=travelDuration+1.6f;
  ReactionWeight=State==Phase.Resting?0:Mathf.SmoothStep(0,1,stateTime/.9f)*(1-Mathf.SmoothStep(0,1,(stateTime-finish)/1.4f));
  if(State!=Phase.Resting)clock+=dt*.42f;
  if(referenceMotion){referenceMotion.externallyDriven=true;referenceMotion.resting=false;referenceMotion.Sample(clock);}else (swimClip?swimClip:restClip).SampleAnimation(animationPlayer.gameObject,Mathf.Repeat(clock,(swimClip?swimClip:restClip).length));
  for(int i=0;i<bones.Length;i++){bones[i].localPosition=bonePositions[i];bones[i].localScale=boneScales[i];}
  for(int i=0;i<bones.Length;i++)bones[i].localRotation=Quaternion.Slerp(restingRotations[i],bones[i].localRotation,ReactionWeight);
  if(State==Phase.Resting)return;
  var before=transform.position;float t=Mathf.Clamp01((stateTime-.8f)/(travelDuration+.8f));var target=Vector3.Lerp(retreatStart,Destination,t*t*(3-2*t));
  if(clearance.RequiredHeight(target,transform.rotation,out var height))target.y=height;
  body.Move(Vector3.ClampMagnitude(target-transform.position,.42f*dt));LastTravel+=(transform.position-before).magnitude;
  if(stateTime>=finish)State=Phase.Settling;
  if(stateTime>=finish+1.4f){State=Phase.Resting;ReactionWeight=0;for(int i=0;i<bones.Length;i++)bones[i].localRotation=restingRotations[i];CompletedEscapes++;cooldown=6;}
 }
 void Check(Vector3? hand,ref float nearest,ref Vector3 source){if(!hand.HasValue)return;float d=HandDistance(hand.Value);if(d<nearest){nearest=d;source=hand.Value;}}
}
}
