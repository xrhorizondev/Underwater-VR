using UnityEngine;
namespace Underwater {
// Authored loops are checked with the entire animated envelope plus rock clearance.
// Position and tangent share one clock, so turns do not steer into the inside of a bend.
public sealed class ReefLargeAnimalPatrol:MonoBehaviour {
 public Vector3 center;public Vector2 radii=new Vector2(12,10);
 public float phase,speed=.8f,rockMargin=.8f;
 ReefSphereBody body;ReefAnimalClearance ground;float angle,routeTimer;bool ready,varied,customRoute;
 Vector3 routeOrigin,routeRight,routeForward;Vector2 routeRadii;System.Random random;
 ReefLargeAnimalPatrol[] peers;float[] peerAngles;int routeAttempts;
 public int RouteChanges{get;private set;}
 public float ActualSpeed{get;private set;}
 AnimalHeadCollision headContact;bool avoidingHead;float clearHeadTime;int avoidanceSide;
 public Vector3 Position(float t)=>customRoute?RoutePoint(t,routeOrigin,routeRight,routeForward,routeRadii):center+new Vector3(radii.x*Mathf.Sin(t),0,radii.y*Mathf.Cos(t));
 public Quaternion Rotation(float t)=>customRoute?RouteRotation(t,routeRight,routeForward,routeRadii):Quaternion.LookRotation(new Vector3(radii.x*Mathf.Cos(t),0,-radii.y*Mathf.Sin(t)),Vector3.up);
 public void Initialize(){if(ready)return;ready=true;body=GetComponent<ReefSphereBody>();ground=GetComponent<ReefAnimalClearance>();var dolphin=GetComponent<DolphinSwimController>();varied=dolphin;random=new System.Random(EnvironmentSeed(dolphin));angle=phase;routeTimer=6+(dolphin?dolphin.podIndex*3:0);if(dolphin&&dolphin.pod!=null){peers=new ReefLargeAnimalPatrol[dolphin.pod.Length];peerAngles=new float[peers.Length];for(int i=0;i<peers.Length;i++)if(dolphin.pod[i]&&dolphin.pod[i]!=dolphin)peers[i]=dolphin.pod[i].GetComponent<ReefLargeAnimalPatrol>();}}
 int EnvironmentSeed(DolphinSwimController dolphin)=>System.Environment.TickCount^(dolphin?dolphin.podIndex*7919:GetInstanceID());
 static Vector3 RoutePoint(float t,Vector3 origin,Vector3 right,Vector3 forward,Vector2 size)=>origin+right*size.x*(1-Mathf.Cos(t))+forward*size.y*Mathf.Sin(t);
 static Quaternion RouteRotation(float t,Vector3 right,Vector3 forward,Vector2 size)=>Quaternion.LookRotation(right*size.x*Mathf.Sin(t)+forward*size.y*Mathf.Cos(t),Vector3.up);
 float Sample(float min,float max)=>Mathf.Lerp(min,max,(float)random.NextDouble());
 void ChooseRoute(){
  // Start exactly at the current pose with the same tangent, including when changing winding.
  // Reject the whole candidate before committing; retain the previous safe route on failure.
  var origin=transform.position;var forward=Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized;
  // Spread rejected candidates over frames rather than creating a Quest frame spike.
  var right=Vector3.Cross(Vector3.up,forward)*(random.Next(2)==0?-1:1);
  float a=Sample(4.5f,10.5f);var size=new Vector2(a,random.Next(3)==0?a:Sample(5,12));
  float tightestRadius=Mathf.Pow(Mathf.Min(size.x,size.y),2)/Mathf.Max(size.x,size.y);
  if(tightestRadius>=4.5f&&RouteClear(origin,right,forward,size)){
   routeOrigin=origin;routeRight=right;routeForward=forward;routeRadii=size;customRoute=true;angle=0;RouteChanges++;routeAttempts=0;routeTimer=Mathf.Min(Sample(14,28),2*Mathf.PI*Mathf.Min(size.x,size.y)/Mathf.Max(.1f,speed)*.75f);return;
  }
  routeAttempts++;routeTimer=routeAttempts<18?.1f:6;if(routeAttempts>=18)routeAttempts=0;
 }
 bool RouteClear(Vector3 origin,Vector3 right,Vector3 forward,Vector2 size){
  if(!body||!ground)return false;
  float margin=Mathf.Max(.15f,rockMargin);var previous=origin+RouteRotation(0,right,forward,size)*Vector3.Scale(body.centerOffset,transform.lossyScale);
  int samples=Mathf.CeilToInt(2*Mathf.PI*Mathf.Max(size.x,size.y)/.3f);
  // Include later laps: paths that miss once may intersect when their periods drift.
  int forecastSamples=samples*Mathf.Max(1,Mathf.CeilToInt(60*Mathf.Max(.1f,speed)/(2*Mathf.PI*Mathf.Min(size.x,size.y))));
  if(peers!=null)for(int j=0;j<peers.Length;j++)if(peers[j]){peers[j].Initialize();peerAngles[j]=peers[j].angle;}
  Vector3 previousPoint=origin;
  for(int i=0;i<=forecastSamples;i++){
   float t=i*2*Mathf.PI/samples;var p=RoutePoint(t,origin,right,forward,size);var rotation=RouteRotation(t,right,forward,size);
   var offset=p-center;
   if(offset.x*offset.x/(radii.x*radii.x)+offset.z*offset.z/(radii.y*radii.y)>1.6f)return false;
   if(i<=samples){
   if(!ground.RequiredHeight(p,rotation,out float height)||p.y<height+.12f)return false;
   // The envelope covers all animation phases, including nose, fins and flukes.
   var pose=Matrix4x4.TRS(p,rotation,transform.lossyScale);var envelope=ground.animatedBody;
   float top=pose.MultiplyPoint3x4(envelope.center).y+Mathf.Abs(transform.lossyScale.y)*envelope.extents.y;
   if(top>6.5f||Physics.CheckBox(pose.MultiplyPoint3x4(envelope.center),Vector3.Scale(envelope.extents,new Vector3(Mathf.Abs(transform.lossyScale.x),Mathf.Abs(transform.lossyScale.y),Mathf.Abs(transform.lossyScale.z)))+Vector3.one*.16f,rotation,ReefSphereBody.SolidMask,QueryTriggerInteraction.Ignore))return false;
   }
   var c=p+rotation*Vector3.Scale(body.centerOffset,transform.lossyScale);var delta=c-previous;
   float elapsed=Vector3.Distance(previousPoint,p)/Mathf.Max(.1f,speed);
   if(peers!=null)for(int j=0;j<peers.Length;j++)if(peers[j]&&peers[j].enabled){
    var peer=peers[j];float remaining=elapsed;
    while(remaining>0){float step=Mathf.Min(.02f,remaining);peerAngles[j]+=peer.speed*step/Mathf.Max(.1f,peer.Derivative(peerAngles[j]));remaining-=step;}
    var peerCenter=peer.Position(peerAngles[j])+peer.Rotation(peerAngles[j])*Vector3.Scale(peer.body.centerOffset,peer.transform.lossyScale);
    float separation=Mathf.Max(4.2f,body.radius+peer.body.radius+.6f);
    if((peerCenter-c).sqrMagnitude<separation*separation)return false;
   }
   if(i<=samples&&(Physics.CheckSphere(c,body.radius+margin,ReefSphereBody.SolidMask,QueryTriggerInteraction.Ignore)||delta.sqrMagnitude>.000001f&&Physics.SphereCast(previous,body.radius+margin,delta.normalized,out _,delta.magnitude,ReefSphereBody.SolidMask,QueryTriggerInteraction.Ignore)))return false;
   previous=c;previousPoint=p;
  }
  return true;
 }
 float Derivative(float t)=>customRoute?new Vector2(routeRadii.x*Mathf.Sin(t),routeRadii.y*Mathf.Cos(t)).magnitude:new Vector2(radii.x*Mathf.Cos(t),radii.y*Mathf.Sin(t)).magnitude;
 bool AvoidHead(float dt){
  var diver=Diver.Instance;if(!varied||!diver||!diver.Head||diver.MenuOpen)return false;
  if(!headContact)headContact=GetComponent<AnimalHeadCollision>();if(!headContact)return false;
  var ahead=transform.forward*Mathf.Max(.6f,speed*2);var allowed=headContact.LimitAnimalTravel(ahead);
  bool close=!headContact.Clear(diver.Head.position,.28f),blocked=allowed.sqrMagnitude<ahead.sqrMagnitude*.8f;
  if(!avoidingHead&&!close&&!blocked)return false;
  if(!avoidingHead){avoidingHead=true;avoidanceSide=Vector3.Dot(diver.Head.position-transform.position,transform.right)>0?-1:1;clearHeadTime=0;}
  clearHeadTime=close||blocked?0:clearHeadTime+dt;
  var before=transform.position;var oldRotation=transform.rotation;
  var desired=Quaternion.AngleAxis(avoidanceSide*40,Vector3.up)*transform.forward;
  // Retain a bounded swimming turn instead of repeatedly chasing a blocked route point.
  transform.rotation=Quaternion.RotateTowards(oldRotation,Quaternion.LookRotation(desired,Vector3.up),10*dt);
  if(body&&!body.Clear(transform.position))transform.rotation=oldRotation;
  var movement=transform.forward*speed*dt;if(PeerBlocks(movement))transform.rotation=oldRotation;else if(body)body.Move(movement);ActualSpeed=Vector3.Distance(before,transform.position)/dt;
  // A contact response can displace the animal off its timed ellipse. Rebase
  // with the current tangent so the next step never pulls it back into the head.
  routeOrigin=transform.position;routeForward=Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized;routeRight=Vector3.Cross(Vector3.up,routeForward);routeRadii=radii;customRoute=true;angle=0;
  if(clearHeadTime>.5f){avoidingHead=false;routeTimer=.1f;}
  return true;
 }
 bool PeerBlocks(Vector3 delta){
  if(!varied||peers==null||!body)return false;
  foreach(var peer in peers)if(peer&&peer.enabled&&peer.gameObject.activeInHierarchy){
   peer.Initialize();if(!peer.body)continue;var start=body.WorldCenter;var to=peer.body.WorldCenter-start;
   float fraction=delta.sqrMagnitude>.000001f?Mathf.Clamp01(Vector3.Dot(to,delta)/delta.sqrMagnitude):0;float safe=body.radius+peer.body.radius+.2f;
   if((start+delta*fraction-peer.body.WorldCenter).sqrMagnitude<safe*safe)return true;
  }
  return false;
 }
 public void Step(float dt){using var metric=ReefWorkMetrics.Measure(ReefWorkMetrics.Work.Patrol);
  Initialize();if(dt<=0)return;
  if(AvoidHead(dt))return;
  if(varied){routeTimer-=dt;if(routeTimer<=0)ChooseRoute();}
  float derivative=Derivative(angle);
  float next=angle+speed*dt/Mathf.Max(.1f,derivative);var rotation=Rotation(next);var oldRotation=transform.rotation;var old=transform.position;
  transform.rotation=rotation;
  if(body&&!body.Clear(old)){transform.rotation=oldRotation;ActualSpeed=0;if(varied)routeTimer=0;return;}
  var target=Position(next);var delta=Vector3.ClampMagnitude(target-old,speed*dt*1.05f);
  if(PeerBlocks(delta)){transform.rotation=oldRotation;ActualSpeed=0;routeTimer=0;return;}
  if(body)body.Move(delta);else transform.position+=delta;
  ActualSpeed=Vector3.Distance(old,transform.position)/dt;
  if(Vector3.Distance(transform.position,target)<.002f)angle=Mathf.Repeat(next,Mathf.PI*2);
 }
}
}
