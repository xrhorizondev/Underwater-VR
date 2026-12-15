using UnityEngine;
namespace Underwater {
// A jelly owns one wandering clock; contact sensors travel with the whole animal.
public sealed class JellyDrift:MonoBehaviour {
 public int seed=731;
 public float speed=.18f,radius=4.5f,verticalRange=1.4f;
 public float AnimationRate{get;private set;}
 public float AnimationPhase{get;private set;}
 public float ActualSpeed{get;private set;}
 public Vector3 Home{get;private set;}
 ReefSphereBody body;ReefAnimalClearance ground;System.Random random;
 readonly ReefRayNavigation navigation=new ReefRayNavigation();
 Vector3 goal,velocity;float clock,retarget,stalled,targetSpeed;bool ready;
 float Next(float min,float max)=>Mathf.Lerp(min,max,(float)random.NextDouble());
 public void Initialize(){
  if(ready)return;ready=true;Home=transform.position;body=GetComponent<ReefSphereBody>();ground=GetComponent<ReefAnimalClearance>();random=new System.Random(seed);
  AnimationRate=Next(.78f,1.22f);AnimationPhase=Next(0,1);clock=Next(0,30);
  var reference=GetComponent<JellyReferenceMotion>();
  if(reference){reference.phase=AnimationPhase;reference.playbackRate=AnimationRate;}
  foreach(var clip in GetComponentsInChildren<ReefImportedAnimation>())if(clip.enabled){clip.speed*=AnimationRate;clip.cycleOffset=AnimationPhase;}
  foreach(var player in GetComponentsInChildren<Animation>()){
   if(!player.clip||reference&&reference.player==player||player.GetComponent<ReefImportedAnimation>())continue;
   player.wrapMode=WrapMode.Loop;player.cullingType=AnimationCullingType.AlwaysAnimate;
   player.Play(player.clip.name);var state=player[player.clip.name];state.speed=AnimationRate;state.normalizedTime=AnimationPhase;
  }
  var block=new MaterialPropertyBlock();
  foreach(var renderer in GetComponentsInChildren<Renderer>())if(renderer.sharedMaterial&&renderer.sharedMaterial.shader.name=="Underwater/Translucent Jelly Tissue"){
   renderer.GetPropertyBlock(block);block.SetFloat("_JellyPhase",AnimationPhase*Mathf.PI*2);block.SetFloat("_JellyRate",AnimationRate);renderer.SetPropertyBlock(block);
  }
  PickGoal();
 }
 void PickGoal(){
  retarget=Next(12,24);targetSpeed=speed*Next(.75f,1.25f);
  for(int attempt=0;attempt<24;attempt++){
   float angle=Next(-Mathf.PI,Mathf.PI),reach=Next(radius*.5f,radius);
   var candidate=Home+new Vector3(Mathf.Cos(angle)*reach,Next(-verticalRange,verticalRange),Mathf.Sin(angle)*reach);
   if(ground&&ground.RequiredHeight(candidate,transform.rotation,out float floor))candidate.y=Mathf.Max(candidate.y,floor+.25f);
   if(candidate.y+TopOffset()>7.5f)candidate.y=7.5f-TopOffset();
   if((candidate-Home).sqrMagnitude>(radius+verticalRange)*(radius+verticalRange)||body&&!body.Clear(candidate))continue;
   if(Vector3.Distance(candidate,transform.position)<1)continue;goal=candidate;return;
  }
  goal=Home;retarget=3;
 }
 float TopOffset()=>ground?Mathf.Max(0,(body&&body.Space?body.Space.envelope:ground.animatedBody).max.y*Mathf.Abs(transform.lossyScale.y)):body?body.radius:.5f;
 public void Step(float dt){
  Initialize();if(dt<=0||!body)return;clock+=dt;retarget-=dt;
  if(retarget<=0||Vector3.Distance(goal,transform.position)<.5f||stalled>1.5f){PickGoal();stalled=0;}
  var direction=(goal-transform.position).normalized;

  if(direction.sqrMagnitude<.01f)return;
  direction=navigation.Direction(transform,body,direction,targetSpeed,dt,true);
  if(Vector3.Distance(transform.position,Home)>radius+.5f)direction=(Home-transform.position).normalized;
  if(body.Space)direction=body.Space.Avoid(direction*targetSpeed,dt).normalized;
  float pulse=.85f+.15f*Mathf.Sin(clock*AnimationRate*2+AnimationPhase*Mathf.PI*2);
  velocity=Vector3.MoveTowards(velocity,direction*targetSpeed*pulse,dt*.08f);
  var delta=velocity*dt;
  delta.y=Mathf.Min(delta.y,Mathf.Max(0,7.5f-TopOffset()-transform.position.y));
  var old=transform.position;
  // Rise gradually before crossing a shallower sand cell; the generic body
  // clamp would otherwise lift long tentacles abruptly onto the new floor.
  if(ground&&ground.RequiredHeight(old+delta,transform.rotation,out float required)&&required>old.y+delta.y)
   delta=Vector3.up*Mathf.Min(Mathf.Max(0,required-old.y)+.002f,targetSpeed*dt);
  body.Move(delta);ActualSpeed=Vector3.Distance(old,transform.position)/dt;
  stalled=ActualSpeed<targetSpeed*.08f?stalled+dt:0;
  navigation.RecordMovement(Vector3.Distance(old,transform.position),targetSpeed*dt,dt);
  var flat=Vector3.ProjectOnPlane(velocity,Vector3.up);
  if(flat.sqrMagnitude>.0001f)ReefSwimHeading.TryRotate(transform,body,Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(flat),dt*5));
  if(body.Space)body.Space.Record(transform.position-old,dt);
 }
 void Start(){Initialize();}
 void Update(){var diver=Diver.Instance;if(diver&&diver.MenuOpen||!ReefSimulationRange.Active(transform))return;Step(Mathf.Min(Time.deltaTime,.05f));}
}
}
