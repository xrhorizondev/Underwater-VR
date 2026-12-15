using UnityEngine;
namespace Underwater {
// Trail a swimming diver, circle forward on stopping, then hover facing them.
public sealed class ReefFishFollower:MonoBehaviour {
 public const float ComfortDistance=1.25f;
 [Min(.01f)] public float movingThreshold=.18f,stoppedThreshold=.10f;
 [Min(0)] public float stationaryDelay=.65f;
 [Range(10,35)] public float viewingOffset=18;
 [Min(.5f)] public float followingDistance=2.2f,hoverDistance=1.8f;
 [Min(.1f)] public float maximumSpeed=1.5f,acceleration=.7f;
 [Range(10,60)] public float orbitSpeed=35,turnSpeedLimit=32;
 ReefSphereBody body;SeaLife life;
 Vector3 home,focus,heading,previousLocomotion,viewerVelocity,travelForward,travelVelocity;
 float clock,idleTime,frontBlend,orbitYaw,blockedTime;bool ready,hasViewer,moving;
 readonly ReefSwimHeading swimHeading=new ReefSwimHeading();
 readonly ReefRayNavigation navigation=new ReefRayNavigation();
 public void Initialize(){if(ready)return;ready=true;body=GetComponent<ReefSphereBody>();life=GetComponent<SeaLife>();home=focus=transform.position;heading=transform.forward;travelForward=Vector3.forward;
  // Older scenes lack the baked spacing components. Reuse their authored
  // contact/clearance bounds once, without changing colliders or saved assets.
  if(life&&life.kind=="Lumen"&&body&&!body.Space){
   EnsureSpacing(life);
   foreach(var animal in Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None))if(animal.kind!=null&&animal.kind.ToLowerInvariant().Contains("jelly"))EnsureSpacing(animal);
  }
 }
 static void EnsureSpacing(SeaLife animal){
  if(animal.GetComponent<ReefAnimalSpace>())return;
  var ground=animal.GetComponent<ReefAnimalClearance>();var touch=animal.GetComponent<FishTouchBody>();
  var bounds=ground&&ground.animatedBody.size.sqrMagnitude>.0001f?ground.animatedBody:touch?touch.bodyBounds:default;
  if(bounds.size.sqrMagnitude<.0001f)return;
  var spacing=animal.gameObject.AddComponent<ReefAnimalSpace>();spacing.envelope=bounds;spacing.RefreshPose();
 }
 void Update(){var d=Diver.Instance;if(d&&(d.MenuOpen||d.Zone<3&&!ReefSimulationRange.Active(transform))){hasViewer=false;viewerVelocity=Vector3.zero;return;}Step(Mathf.Min(Time.deltaTime,.05f),d&&d.Zone>=3&&d.Head?(Vector3?)d.Head.position:null,d&&d.Head?d.Head.forward:Vector3.forward,d?(Vector3?)d.transform.position:null);}
 public void Step(float dt,Vector3? diver){Step(dt,diver,Vector3.forward);}
 public void Step(float dt,Vector3? diver,Vector3 viewForward){Step(dt,diver,viewForward,diver);}
 // Locomotion comes from the rig; the eye remains the viewing/comfort anchor.
 public void Step(float dt,Vector3? diver,Vector3 viewForward,Vector3? locomotion){
  Initialize();if(dt<=0)return;clock+=dt;
  if(life&&life.IsHeld){heading=transform.forward;travelVelocity=Vector3.zero;hasViewer=false;return;}
  var anchor=diver??home;
  var flatView=Vector3.ProjectOnPlane(viewForward,Vector3.up);if(flatView.sqrMagnitude<.01f)flatView=travelForward;flatView.Normalize();
  if(diver.HasValue){
   if(!hasViewer){previousLocomotion=locomotion??anchor;moving=false;travelForward=flatView;var radial=Vector3.ProjectOnPlane(transform.position-anchor,Vector3.up);orbitYaw=Mathf.Atan2(radial.x,radial.z)*Mathf.Rad2Deg;focus=anchor;idleTime=0;swimHeading.Reset();}
   var locomotionPosition=locomotion??anchor;var delta=locomotionPosition-previousLocomotion;previousLocomotion=locomotionPosition;hasViewer=true;
   // Teleports are not swimming velocity; the fish catches up without jumping.
   var measured=delta.sqrMagnitude>4?Vector3.zero:Vector3.ProjectOnPlane(delta/dt,Vector3.up);
   viewerVelocity=Vector3.Lerp(viewerVelocity,measured,1-Mathf.Exp(-dt*4));
   float viewerSpeed=viewerVelocity.magnitude;
   if(viewerSpeed>movingThreshold)moving=true;else if(viewerSpeed<Mathf.Min(stoppedThreshold,movingThreshold))moving=false;
   if(moving){idleTime=0;travelForward=Vector3.RotateTowards(travelForward,viewerVelocity.normalized,45*Mathf.Deg2Rad*dt,0);}
   else idleTime+=dt;
   frontBlend=Mathf.MoveTowards(frontBlend,idleTime>stationaryDelay?1:0,dt*.4f);
  }else{hasViewer=false;frontBlend=Mathf.MoveTowards(frontBlend,0,dt*.4f);}
  focus=Vector3.MoveTowards(focus,anchor,2*dt);
  var back=-travelForward+Vector3.Cross(Vector3.up,travelForward)*.25f;back.Normalize();
  float backYaw=Mathf.Atan2(back.x,back.z)*Mathf.Rad2Deg,frontYaw=Mathf.Atan2(flatView.x,flatView.z)*Mathf.Rad2Deg+viewingOffset;
  float targetYaw=Mathf.LerpAngle(backYaw,frontYaw,Mathf.SmoothStep(0,1,frontBlend));
  orbitYaw=Mathf.MoveTowardsAngle(orbitYaw,targetYaw,orbitSpeed*dt);
  var goal=focus+Quaternion.Euler(0,orbitYaw,0)*Vector3.forward*Mathf.Lerp(followingDistance,hoverDistance,frontBlend);
  goal.y=focus.y-.18f+Mathf.Sin(clock*.65f)*.07f;
  var offset=goal-transform.position;float distance=offset.magnitude;
  float speed=Mathf.Min(maximumSpeed,Mathf.Max(0,distance-.06f)*.8f);
  var desired=offset.sqrMagnitude>.00001f?offset.normalized:heading;
  var away=Vector3.ProjectOnPlane(transform.position-anchor,Vector3.up);
  desired=navigation.Direction(transform,body,desired,speed,dt,true);
  if(!navigation.Avoiding)desired.y=Mathf.Clamp(desired.y,-.3f,.3f);
  // Jelly envelopes include moving bells/tentacles that solid reef casts cannot see.
  if(body&&body.Space){var steered=body.Space.Avoid(desired*speed,dt);if(steered.sqrMagnitude>.00001f)desired=steered.normalized;}
  travelVelocity=Vector3.MoveTowards(travelVelocity,desired.normalized*speed,acceleration*dt);
  float faceViewer=diver.HasValue?frontBlend*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,1.0f,distance))):0;
  var swimming=travelVelocity.sqrMagnitude>.0025f?travelVelocity.normalized:heading;
  var look=Vector3.Lerp(swimming,(anchor-transform.position).normalized,faceViewer);
  if(look.sqrMagnitude>.0001f){
   heading=swimHeading.Step(heading,look,dt,turnSpeedLimit,18,12,45);
  }
  if(!ReefSwimHeading.TryRotate(transform,body,Quaternion.LookRotation(heading,Vector3.up)))heading=transform.forward;
  // Cruise nose-first; near the diver, allow a small amount of fin-driven station keeping.
  float stationKeeping=Mathf.Max(Mathf.Clamp01(1-distance/.65f),frontBlend*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.6f,3f,distance))));
  // Ease the stroke while turning back toward a nearby goal; a full-speed
  // minimum turning circle otherwise keeps the fish orbiting a slow diver.
  float turnSpeed=Mathf.Lerp(.15f,1,Mathf.Clamp01(Vector3.Dot(heading,desired)));
  var movement=Vector3.Lerp(heading*travelVelocity.magnitude*turnSpeed,travelVelocity,stationKeeping);
  if(diver.HasValue&&away.sqrMagnitude>.001f&&away.sqrMagnitude<2.4f*2.4f){
   // Nose-first turning alone cannot yield when swimming resumes toward the fish.
   // Fin-driven station keeping follows the viewer's radial speed, while retaining
   // bounded travel and the existing gradual visual turn. Never reposition the actor.
   var outward=away.normalized;
   float required=Vector3.Dot(viewerVelocity,outward)+(ComfortDistance-away.magnitude)*2;
   float radial=Vector3.Dot(movement,outward);
   if(radial<required)movement+=outward*(required-radial);
   movement=Vector3.ClampMagnitude(movement,maximumSpeed);
  }
  if(body){
   // Yield along the tested escape course when another animal closes the gap
   // during a turn. Keep the existing swept body and contact interactions.
   if(blockedTime>.4f&&body.Space)movement=body.Space.Avoid(desired*Mathf.Min(maximumSpeed,Mathf.Max(.35f,speed)),dt);
   float moved=body.Move(movement*dt).magnitude;
   blockedTime=movement.magnitude>.1f&&moved<movement.magnitude*dt*.08f?blockedTime+dt:0;
   navigation.RecordMovement(moved,movement.magnitude*dt,dt);
  }
 }
}
}
