using System;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
public static class OctopusApproachRouteCheck {
 const string Scene="Assets/Scenes/Underwater_Realistic.unity";
 public static void FinishChecks(){OctopusRestCycleCheck.Run();OctopusCrawlLiveCheck.VerifyAll();}
 static SeaLife Open(){EditorSceneManager.OpenScene(Scene);Physics.SyncTransforms();return UnityEngine.Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None).Single(a=>a.kind=="Octopus");}
 public static void Run(){
  var report=new System.Text.StringBuilder();
  foreach(float dt in new[]{1f/30,1f/72}){
   var actor=Open();var travel=actor.GetComponent<OctopusTravel>();travel.Initialize();var crawl=actor.GetComponent<OctopusCrawlMotion>();var home=actor.transform.position;var bounds=new Bounds(home,Vector3.zero);float separation=100;string pair="";
   for(int frame=0;frame<120/dt;frame++){
    travel.Step(dt,home+Vector3.right*20,20);bounds.Encapsulate(actor.transform.position);if(frame%10!=0)continue;
    for(int a=0;a<8;a++)for(int b=a+1;b<8;b++)for(int j=3;j<5;j++)for(int k=3;k<5;k++){
     float d=SegmentDistance(crawl.JointPosition(a,j),crawl.JointPosition(a,j+1),crawl.JointPosition(b,k),crawl.JointPosition(b,k+1));if(d<separation){separation=d;pair=a+"/"+j+" and "+b+"/"+k+" time="+(frame*dt);}
    }
   }
   Debug.Log("OCTOPUS_ROUTE_DEBUG span="+bounds.size+" distance="+travel.Travelled+" separation="+separation+" pair="+pair+" blocked="+travel.BlockedBy);
   if(bounds.size.x<2||bounds.size.z<1.5f)throw new Exception("Roam is too narrow: "+bounds.size+" blocked="+travel.BlockedBy+" separation="+separation+" "+pair);
   if(separation<.065f)throw new Exception("Outer arms overlap: "+separation+" "+pair);
   report.AppendLine("dt="+dt+" 120s roam span="+bounds.size+" path="+travel.Travelled+" m; minimum distal arm separation="+separation+" m ("+pair+").");
  }
  foreach(float wanderTime in new[]{0f,45f,90f}){
   var actor=Open();var travel=actor.GetComponent<OctopusTravel>();travel.Initialize();var encounter=actor.GetComponent<ReefEncounter>();var body=actor.GetComponent<ReefSphereBody>();
   for(int frame=0;frame<wanderTime*60;frame++)travel.Step(1f/60,actor.transform.position+Vector3.right*20,20);
   for(int frame=0;frame<600&&!travel.Resting;frame++)travel.Step(1f/60,actor.transform.position+Vector3.right*20,20);
   if(!travel.Resting)throw new Exception("Missing scheduled rest");var before=actor.transform.position;var head=body.WorldCenter+Vector3.right*(body.radius+.6f);var palms=head+Vector3.up*10;
   encounter.StepViewer(1f/60,head,palms,palms);if(travel.Resting||travel.ApproachCount!=1||travel.InkBursts!=0)throw new Exception("Head approach did not interrupt rest independently of touch");
   for(int frame=0;frame<180;frame++)encounter.StepViewer(1f/60,head,palms,palms);
   float away=Vector3.Dot(Vector3.ProjectOnPlane(actor.transform.position-before,Vector3.up),Vector3.ProjectOnPlane(before-head,Vector3.up).normalized);
   float distance=Vector3.ProjectOnPlane(actor.transform.position-before,Vector3.up).magnitude;
   if(distance<.15f||away<-.05f)throw new Exception("Approach escape did not move away after roaming "+wanderTime+" s: away="+away+" distance="+distance);
   report.AppendLine("After "+wanderTime+" s roaming, head/surface query interrupted rest; hands out of reach; escape="+distance+" m (away="+away+"); no approach ink.");
  }
  Directory.CreateDirectory("Renders/OctopusCrawlUnity");File.WriteAllText("Renders/OctopusCrawlUnity/ApproachRouteValidation.txt",report.ToString());Debug.Log("OCTOPUS_APPROACH_ROUTE_PASSED\n"+report);
 }
 static float SegmentDistance(Vector3 p,Vector3 q,Vector3 r,Vector3 s){
  var d=q-p;var e=s-r;var v=p-r;float a=Vector3.Dot(d,d),b=Vector3.Dot(d,e),c=Vector3.Dot(e,e),f=Vector3.Dot(d,v),g=Vector3.Dot(e,v);float t=0,u=0;
  if(a<.000001f)return Vector3.Distance(p,r+e*Mathf.Clamp01(g/Mathf.Max(.000001f,c)));
  if(c<.000001f)return Vector3.Distance(r,p+d*Mathf.Clamp01(-f/a));
  float denominator=a*c-b*b;t=denominator>.000001f?Mathf.Clamp01((b*g-c*f)/denominator):0;u=(b*t+g)/c;if(u<0){u=0;t=Mathf.Clamp01(-f/a);}else if(u>1){u=1;t=Mathf.Clamp01((b-f)/a);}return Vector3.Distance(p+d*t,r+e*u);
 }
}
}
