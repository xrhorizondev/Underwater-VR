using System;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
public static class OctopusRestCycleCheck {
 public static void Run(){
  var report=new System.Text.StringBuilder();
  foreach(float dt in new[]{1f/30,1f/72}){
   EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");Physics.SyncTransforms();var actor=UnityEngine.Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None).Single(a=>a.kind=="Octopus");var travel=actor.GetComponent<OctopusTravel>();var crawl=actor.GetComponent<OctopusCrawlMotion>();var body=actor.GetComponent<ReefSphereBody>();travel.Initialize();
   bool wasResting=false,hit=false;float restBegan=0,boutTravel=0,lastTravel=0,hitAt=0,hitTravel=0;int fullRests=0,movingBouts=0;float minBout=100,maxRestError=0;
   for(int frame=0;frame<120/dt;frame++){
    float time=frame*dt;var before=actor.transform.position;float phase=crawl.Phase;bool touch=travel.Resting&&travel.RestRemaining<3&&!hit;
    if(touch){hit=true;hitAt=time;hitTravel=travel.Travelled;}
    travel.Step(dt,actor.transform.position+Vector3.right,touch?.01f:5);
    float moved=Vector3.Distance(before,actor.transform.position);boutTravel+=Vector3.ProjectOnPlane(actor.transform.position-before,Vector3.up).magnitude;
    if(travel.Resting&&wasResting&&(moved>.000001f||Mathf.Abs(crawl.Phase-phase)>.000001f))throw new Exception("Octopus moves during rest");
    if(travel.Resting&&!wasResting){restBegan=time;minBout=Mathf.Min(minBout,boutTravel);if(boutTravel<.15f)throw new Exception("Crawl bout stalled: "+boutTravel+" time="+time+" bout="+movingBouts+" position="+actor.transform.position+" reason="+travel.BlockedBy);movingBouts++;boutTravel=0;}
    if(!travel.Resting&&wasResting){if(touch){if(travel.EscapeCount!=1)throw new Exception("Touch did not interrupt rest");}else{float error=Mathf.Abs(time-restBegan-5);maxRestError=Mathf.Max(maxRestError,error);if(error>dt*2)throw new Exception("Rest is not five seconds: "+(time-restBegan));fullRests++;}}
    if(hit&&hitAt>=0&&time-hitAt>1){if(travel.Travelled-hitTravel<.05f)throw new Exception("Touch escape did not move");hitAt=-1;}
    if(!body.Clear(actor.transform.position))throw new Exception("Body entered rock/seabed");
    wasResting=travel.Resting;lastTravel=travel.Travelled;
   }
   if(fullRests<6||movingBouts<7||!hit)throw new Exception("Repeated rest/resume coverage incomplete");
   report.AppendLine("dt="+dt+" duration=120s distance="+lastTravel+" crawl bouts="+movingBouts+" minimum bout distance="+minBout+" completed 5s rests="+fullRests+" max rest timing error="+maxRestError+" touch interrupted rest and escaped; body clearance passed.");
  }
  Directory.CreateDirectory("Renders/OctopusCrawlUnity");File.WriteAllText("Renders/OctopusCrawlUnity/RestCycleValidation.txt",report.ToString());Debug.Log("OCTOPUS_REST_CYCLES_PASSED\n"+report);
 }
}
}
