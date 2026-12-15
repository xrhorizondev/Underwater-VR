using UnityEngine;
namespace Underwater {
// The encounter owns this clock; there is no second Update moving the animal.
public sealed class OctopusTravel:MonoBehaviour {
 public float Travelled {get;private set;}public int InkBursts {get;private set;}
 public float crawlSeconds=8,restSeconds=5,approachRange=1.6f;
 public Bounds obstacleEnvelope;
 public bool Resting{get;private set;}public int RestCount{get;private set;}public int EscapeCount{get;private set;}
 public float RestRemaining=>Resting?Mathf.Max(0,restUntil-clock):0;
 public int ApproachCount{get;private set;}
 public float Reaction=>Mathf.Clamp01((threatUntil-clock)/3);
 ReefSphereBody body;OctopusGroundClearance ground;OctopusCrawlMotion crawl;
 Vector3 home,target,velocity,selected;float clock,nextTarget,threatUntil,cooldown,nextProbe,moveUntil,restUntil,stalled,nextApproach;int waypoint;bool ready,touching;
 ParticleSystem ink;Material inkMaterial;Bounds envelope;Transform siphon;
 readonly Collider[] nearby=new Collider[64];
 public string BlockedBy{get;private set;}
 public void Initialize(){
  if(ready)return;ready=true;home=target=transform.position;body=GetComponent<ReefSphereBody>();ground=GetComponent<OctopusGroundClearance>();
  crawl=GetComponent<OctopusCrawlMotion>();if(!crawl)crawl=gameObject.AddComponent<OctopusCrawlMotion>();crawl.Initialize();
  foreach(var bone in crawl.player.GetComponentsInChildren<Transform>())if(bone.name=="C_Neck_jnt"){siphon=bone;break;}
  // Supports were baked over every arm pose in world axes. Keep that orientation
  // while crawling sideways, as an octopus can, so the baked footprint stays valid.
  envelope=new Bounds(body?body.centerOffset:Vector3.up*.2f,Vector3.one*.4f);
  if(ground&&ground.supports!=null)foreach(var p in ground.supports){envelope.Encapsulate(p);envelope.Encapsulate(p+new Vector3(ground.footCell,0,ground.footCell));}
  foreach(var point in crawl.ContactPoints)envelope.Encapsulate(transform.InverseTransformPoint(point));envelope.Encapsulate(body.centerOffset+Vector3.up*body.radius);envelope.Expand(.6f);
  if(obstacleEnvelope.size.sqrMagnitude>.01f)envelope=obstacleEnvelope;
  moveUntil=Mathf.Max(1,crawlSeconds);ChooseTarget();
 }
 public void Step(float dt,Vector3 source,float contactDistance,float approachDistance=float.PositiveInfinity){
  Initialize();if(dt<=0||!body||!ground)return;clock+=dt;crawl.AdvanceIdle(dt);
  bool contact=contactDistance<.045f;bool hit=contact&&!touching;touching=contact;
  bool approach=Mathf.Min(approachDistance,contactDistance)<approachRange&&clock>=nextApproach;
  if(hit||approach){
   nextApproach=clock+2.5f;if(approach&&!hit)ApproachCount++;
   Resting=false;moveUntil=clock+Mathf.Max(1,crawlSeconds);threatUntil=clock+3;EscapeCount++;var away=Vector3.ProjectOnPlane(transform.position-source,Vector3.up).normalized;
   if(away.sqrMagnitude<.1f)away=Vector3.forward;target=transform.position+away*2;nextTarget=clock+3;nextProbe=0;stalled=0;
   if(hit&&clock>=cooldown){cooldown=clock+9;GetComponent<ReefCreatureInfo>()?.Reveal();ReleaseInk();}
  }
  if(Resting){if(clock<restUntil){crawl.Rest(dt);return;}Resting=false;moveUntil=clock+Mathf.Max(1,crawlSeconds);ChooseTarget();nextProbe=0;crawl.Step(Vector3.zero);}
  if(clock>=moveUntil&&clock>=threatUntil){Resting=true;RestCount++;restUntil=clock+Mathf.Max(0,restSeconds);velocity=selected=Vector3.zero;crawl.Rest(0);return;}
  if(clock>=nextTarget||Vector3.ProjectOnPlane(target-transform.position,Vector3.up).sqrMagnitude<.04f)ChooseTarget();
  var desired=Vector3.ProjectOnPlane(target-transform.position,Vector3.up).normalized;
  float speed=clock<threatUntil?.38f:.18f;
  // Probe the complete arm envelope, not only the small mantle collision sphere.
  if(clock>=nextProbe){nextProbe=clock+.3f;selected=Vector3.zero;float best=-100;
  for(int i=0;i<13;i++){
   float yaw=i==0?0:((i+1)/2)*30*(i%2==1?1:-1);var dir=Quaternion.AngleAxis(yaw,Vector3.up)*desired;
   if(!Safe(dir*Mathf.Max(.18f,speed*1.2f)))continue;
   float score=Vector3.Dot(dir,desired)+Vector3.Dot(dir,velocity.normalized)*.35f;
   if(score>best){best=score;selected=dir;}
  }
  }
  velocity=Vector3.MoveTowards(velocity,selected*speed,dt*.28f);
  var delta=ground.Constrain(velocity*dt,dt);
  if(!Safe(delta)){velocity=Vector3.zero;delta=Vector3.zero;nextTarget=Mathf.Min(nextTarget,clock+1);}
  var before=transform.position;body.Move(delta);
  if(transform.position.y<ground.RequiredHeight(transform.position)-.0001f)transform.position=before;
  Travelled+=Vector3.Distance(before,transform.position);
  crawl.Step(transform.position-before);crawl.FreeBlockedArm(dt,stalled>.2f);
  stalled=Vector3.ProjectOnPlane(transform.position-before,Vector3.up).sqrMagnitude<.00000001f?stalled+dt:0;
  if(stalled>.65f){ChooseTarget();nextProbe=0;stalled=0;}
 }
 void ChooseTarget(){
  // Visit successive sides of the habitat rather than returning home every turn.
  waypoint++;float angle=waypoint*Mathf.PI/4+.4f;float radius=waypoint%3==0?1.9f:2.3f;
  for(int band=0;band<4;band++)for(int i=0;i<12;i++){float a=angle+i*Mathf.PI/6;var p=home+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius*Mathf.Pow(.65f,band);float height=ground.RequiredHeight(p);if(float.IsInfinity(height))continue;p.y=height;if(!body.Clear(p)||!SceneryClear(p))continue;target=p;nextTarget=clock+10;return;}
  target=home;nextTarget=clock+2;
 }
 bool Safe(Vector3 delta){
  var next=transform.position+delta;float required=ground.RequiredHeight(next);
  // The ground motor lifts before advancing uphill. Rejecting a bank here
  // prevented it from ever starting that lift and forced a back-and-forth path.
  if(float.IsInfinity(required)){BlockedBy="terrain bounds";return false;}
  if(!SceneryClear(next))return false;
  var sweep=envelope;sweep.center+=transform.position;var end=sweep;end.center+=delta;sweep.Encapsulate(end);sweep.Expand(.05f);
  int count=Physics.OverlapBoxNonAlloc(sweep.center,sweep.extents,nearby,Quaternion.identity,ReefSphereBody.SolidMask,QueryTriggerInteraction.Ignore);
  if(count==nearby.Length){BlockedBy="overlap capacity";return false;}bool rock=false;
  for(int i=0;i<count;i++)if(!IsSand(nearby[i])){rock=true;break;}
  if(!rock)return true;
  bool clear=crawl.ClearSweep(delta);if(!clear)BlockedBy=crawl.LastObstacle;return clear;
 }
 static bool IsSand(Collider collider){var mesh=collider as MeshCollider;return mesh&&((mesh.sharedMesh&&mesh.sharedMesh.name.IndexOf("seabed",System.StringComparison.OrdinalIgnoreCase)>=0)||collider.name.StartsWith("Continuous seabed")||collider.name=="Octopus resting sand support");}
 public bool SceneryClear(Vector3 position){var box=obstacleEnvelope.size.sqrMagnitude>.01f?obstacleEnvelope:envelope;if(box.size.sqrMagnitude<.01f)return true;var scale=transform.lossyScale;var ext=Vector3.Scale(box.extents,new Vector3(Mathf.Abs(scale.x),Mathf.Abs(scale.y),Mathf.Abs(scale.z)));int count=Physics.OverlapBoxNonAlloc(position+transform.rotation*Vector3.Scale(box.center,scale),ext,nearby,transform.rotation,ReefSphereBody.SolidMask,QueryTriggerInteraction.Ignore);if(count==nearby.Length)return false;for(int i=0;i<count;i++)if(!IsSand(nearby[i])){BlockedBy=nearby[i].name+" full arm envelope";return false;}return true;}
 void ReleaseInk(){
  if(!Application.isPlaying)return;
  if(!ink){
   var go=new GameObject("Blue defensive ink");go.transform.SetParent(transform,false);ink=go.AddComponent<ParticleSystem>();ink.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   var main=ink.main;main.loop=false;main.playOnAwake=false;main.duration=.3f;main.startLifetime=new ParticleSystem.MinMaxCurve(3.5f,5);main.startSpeed=new ParticleSystem.MinMaxCurve(.04f,.18f);main.startSize=new ParticleSystem.MinMaxCurve(.18f,.4f);main.maxParticles=48;main.simulationSpace=ParticleSystemSimulationSpace.World;main.gravityModifier=-.008f;
   main.startColor=new Color(.035f,.19f,.8f,.55f);var emission=ink.emission;emission.enabled=false;
   var shape=ink.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.12f;
   var fade=ink.colorOverLifetime;fade.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(new Color(.04f,.22f,.85f),0),new GradientColorKey(new Color(.03f,.12f,.4f),1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.6f,.08f),new GradientAlphaKey(.3f,.5f),new GradientAlphaKey(0,1)});fade.color=gradient;
   var size=ink.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.4f,1,2.8f));
   inkMaterial=new Material(Shader.Find("Underwater/Blue Ink"));go.GetComponent<ParticleSystemRenderer>().sharedMaterial=inkMaterial;
  }
  ink.transform.position=siphon?siphon.position+Vector3.forward*.2f+Vector3.up*.08f:body.WorldCenter;ink.Play();ink.Emit(36);InkBursts++;
 }
 void OnDestroy(){if(inkMaterial)Destroy(inkMaterial);}
}
}
