using UnityEngine;

namespace Underwater {
// Movement is measured in metres/second. Mesh deformation stays in body space.
public class FishAgent : MonoBehaviour {
 public float bodyLength=.35f, cruiseSpeed=.5f, variation;
 public Vector3 SteeringDirection {get;private set;}
 public Vector3 Velocity { get; private set; }
 public float TailPhase { get; private set; }
 public bool IsGrabbable=>interaction&&interaction.grabbable;
 ReefSphereBody body; SeaLife interaction;Renderer skin; MaterialPropertyBlock properties;
 readonly ReefRayNavigation escapeNavigation=new ReefRayNavigation();float stalled,escapeTime;
 readonly ReefSwimHeading course=new ReefSwimHeading();
 float currentSpeed, visualSpeed, bank, obstacleTimer; Vector3 avoidance,escapeVelocity;bool wasEscaping;
 float recoveryTime;Vector3 recoveryDirection;
 static readonly Vector3[] RecoveryAxes={Vector3.forward,Vector3.back,Vector3.right,Vector3.left,Vector3.up,Vector3.down};
 Vector3 Recovery(){float best=-1;var chosen=-transform.forward;foreach(var dir in RecoveryAxes){if(transform.position.y+dir.y*.2f+(body?body.radius:0)>7.5f||body&&!body.Clear(transform.position+dir*.15f))continue;if(body&&body.Space&&body.Space.Limit(dir*.15f).magnitude<.12f)continue;float reach=.8f;if(body&&Physics.SphereCast(body.WorldCenter,body.radius,dir,out var hit,reach,ReefSphereBody.SolidMask,QueryTriggerInteraction.Ignore))reach=hit.distance;float score=reach-Mathf.Abs(dir.y)*.2f+Vector3.Dot(dir,transform.forward)*.03f;if(score>best){best=score;chosen=dir;}}return chosen;}
 int diverSide;Vector3 bypassSide;bool bypassingDiver;
 public float VisualSpeed=>visualSpeed;
 public void StepDistantIdle(float dt){
  // Keep the same tail clock; skip flocking, steering and collision probes.
  visualSpeed=Mathf.Lerp(visualSpeed,0,1-Mathf.Exp(-dt*2));
  TailPhase+=dt*Mathf.PI*2*Mathf.Lerp(.35f,3.6f,Mathf.Clamp01(visualSpeed/Mathf.Max(bodyLength*3,.1f)));
  UpdateSkin(0);
 }
 public bool Escaping=>escapeTime>0;
 public void Initialize(int index) {
  body=GetComponent<ReefSphereBody>();interaction=GetComponent<SeaLife>();variation=index*2.399963f;
  TailPhase=variation;
  currentSpeed=cruiseSpeed;visualSpeed=cruiseSpeed;
  Velocity=transform.forward*currentSpeed;
  skin=GetComponentInChildren<Renderer>();properties=new MaterialPropertyBlock();
  UpdateSkin(0);
 }
 public void Step(float dt,float time,Vector3 steering,float speedScale=1) {
  if(dt<=0)return;if(interaction&&interaction.IsHeld){course.Reset();Velocity=Vector3.zero;visualSpeed=Mathf.Lerp(visualSpeed,0,1-Mathf.Exp(-dt*8));TailPhase+=dt*4;UpdateSkin(0);return;}
  obstacleTimer-=dt;
  if(obstacleTimer<=0){
   obstacleTimer=.16f+(variation%1)*.06f;avoidance=Vector3.zero;
   float lookAhead=Mathf.Max(.8f,currentSpeed*2.2f);
   if(Physics.SphereCast(transform.position,body?body.radius+.08f:bodyLength*.6f,transform.forward,out var hit,lookAhead,ReefSphereBody.SolidMask,QueryTriggerInteraction.Ignore)){
    avoidance=hit.normal*3+Vector3.up*.5f;
   }
   if(Physics.Raycast(transform.position,Vector3.down,out var ground,bodyLength*2+.35f,ReefSphereBody.SolidMask,QueryTriggerInteraction.Ignore))avoidance+=Vector3.up*2;
  }
  Vector3 desired=steering+avoidance;var diver=Diver.Instance;bypassingDiver=false;
  if(body&&body.Space)desired=body.Space.Avoid(desired.normalized*Mathf.Max(.1f,currentSpeed),dt).normalized*Mathf.Max(1,desired.magnitude);
  if(bodyLength<=.8f&&diver&&diver.Head&&!diver.MenuOpen){
   var head=diver.Head.position;var nearest=new Vector3(head.x,Mathf.Clamp(transform.position.y,head.y-1.35f,head.y+.1f),head.z);var away=transform.position-nearest;float reach=.5f+bodyLength*.6f;
   bool scooping=diver.GrabRequested&&IsGrabbable&&Mathf.Min((transform.position-diver.LeftPalm).sqrMagnitude,(transform.position-diver.RightPalm).sqrMagnitude)<.25f;
   if(!scooping&&away.sqrMagnitude<(reach+1)*(reach+1)){
    if(diverSide==0){var flat=Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized;if(flat.sqrMagnitude<.01f)flat=Vector3.forward;bypassSide=Vector3.Cross(Vector3.up,flat);float across=Vector3.Dot(away,bypassSide);diverSide=Mathf.Abs(across)>.02f?(across>0?1:-1):((int)variation%2==0?1:-1);}
    float weight=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(reach,reach+1,away.magnitude));desired+=bypassSide*diverSide*weight*5+Vector3.ProjectOnPlane(away,Vector3.up).normalized*weight;bypassingDiver=weight>.1f;
   }else diverSide=0;
  }else diverSide=0;
  if(desired.sqrMagnitude<.001f)desired=transform.forward;
  if(stalled>.4f)escapeTime=3;escapeTime-=dt;if(escapeTime>0)desired=escapeNavigation.Direction(transform,body,desired.normalized,currentSpeed,dt,true);
  if(stalled>1.2f&&recoveryTime<=0){recoveryDirection=Recovery();recoveryTime=.9f;}recoveryTime=Mathf.Max(0,recoveryTime-dt);if(recoveryTime>0){desired=recoveryDirection;escapeTime=Mathf.Max(escapeTime,.5f);}
  desired.Normalize();if(escapeTime<=0)desired.y=Mathf.Clamp(desired.y,-.18f,.18f);desired.Normalize();
  Vector3 forward=course.Step(transform.forward,desired,dt,bypassingDiver?100:escapeTime>0?52:26,bypassingDiver?60:escapeTime>0?22:10,bypassingDiver?18:escapeTime>0?12:7,bypassingDiver?100:escapeTime>0?60:28);
  float turn=Vector3.SignedAngle(transform.forward,forward,Vector3.up)/Mathf.Max(dt,.001f);
  bank=Mathf.Lerp(bank,Mathf.Clamp(-turn*.13f,-8,8),1-Mathf.Exp(-dt*3));
  if(!ReefSwimHeading.TryRotate(transform,body,Quaternion.LookRotation(forward,Vector3.up)*Quaternion.AngleAxis(bank,Vector3.forward)))course.Reset();forward=transform.forward;
  float turnEase=Mathf.Lerp(.7f,1,Mathf.Clamp01(Vector3.Dot(forward,desired)));float targetSpeed=cruiseSpeed*(.9f+.12f*Mathf.Sin(time*.55f+variation))*turnEase*Mathf.Clamp01(speedScale);
  currentSpeed=Mathf.MoveTowards(currentSpeed,targetSpeed,cruiseSpeed*.55f*dt);
  float escapeEase=escapeTime>0?Mathf.Lerp(.18f,1,Mathf.Clamp01(Vector3.Dot(forward,desired))):1;var motion=forward*currentSpeed;
  if(escapeTime>0){if(!wasEscaping)escapeVelocity=Velocity;escapeVelocity=Vector3.MoveTowards(escapeVelocity,desired*currentSpeed*escapeEase,.45f*dt);motion=escapeVelocity;}wasEscaping=escapeTime>0;
  SteeringDirection=desired;Velocity=body?body.MoveSliding(motion*dt)/Mathf.Max(dt,.0001f):Vector3.zero;
  if(body&&body.Space)body.Space.Record(Velocity*dt,dt);
  stalled=Velocity.magnitude<currentSpeed*.08f?stalled+dt:0;escapeNavigation.RecordMovement(Velocity.magnitude*dt,currentSpeed*dt,dt);
  // Independent, speed-coupled tail beats: no synchronized whole-body wobble.
  visualSpeed=Mathf.Lerp(visualSpeed,Velocity.magnitude,1-Mathf.Exp(-dt*6));TailPhase+=dt*Mathf.PI*2*Mathf.Lerp(.22f,3.6f,Mathf.Clamp01(visualSpeed/Mathf.Max(bodyLength*3,.1f)));
  UpdateSkin(turn);
 }
 void UpdateSkin(float turn){
  if(!skin)return;
  skin.GetPropertyBlock(properties);
  properties.SetFloat("_TailPhase",TailPhase);
  properties.SetFloat("_TailAmplitude",interaction&&interaction.IsHeld?.018f:Mathf.Lerp(.008f,.06f,Mathf.Clamp01(visualSpeed/Mathf.Max(bodyLength*3,.1f))));
  properties.SetFloat("_TurnBend",Mathf.Clamp(turn/55,-1,1)*.025f);
  skin.SetPropertyBlock(properties);
 }
}
}



