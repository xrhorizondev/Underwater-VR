using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
namespace Underwater.Editor {
public static class FpsModernChecks {
 public static void Run(){
  var report=new StringBuilder();int failures=0;
  try{EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");Physics.SyncTransforms();int count=0;
   foreach(var e in Object.FindObjectsByType<DeepWaterEncounter>(FindObjectsSortMode.None).Where(e=>e.species==DeepWaterEncounter.Species.CombJelly)){
    var drift=e.GetComponent<JellyDrift>();if(!drift)throw new Exception("Missing current jelly controller "+e.name);drift.Initialize();var start=e.transform.position;
    for(int i=0;i<180;i++){e.Step(1f/30,3,start+Vector3.forward*.5f,0);drift.Step(1f/30);Physics.SyncTransforms();if(!e.GetComponent<ReefSphereBody>().Clear(e.transform.position))throw new Exception("Jelly penetrates reef "+e.name);}
    if(Vector3.Distance(start,e.transform.position)<.1f)throw new Exception("Current jelly controller stalled "+e.name);count++;
   }report.AppendLine("PASS: current JellyDrift controller plus encounter response; "+count+" comb jellies moved over 0.1m in six seconds without reef penetration. Old encounter-only stall check omits this controller.");
  }catch(Exception e){failures++;report.AppendLine("FAIL jelly: "+e.Message);}
  try{EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");Physics.SyncTransforms();int count=0;
   foreach(var wreck in Object.FindObjectsByType<WreckCreature>(FindObjectsSortMode.None).Where(w=>w.species==WreckCreature.Species.Moray)){
    var p=wreck.transform.position;wreck.Initialize();var ground=wreck.GetComponent<ReefAnimalClearance>();ground?.Enforce();Physics.SyncTransforms();report.AppendLine("SETUP "+wreck.name+" initial terrain correction="+Vector3.Distance(p,wreck.transform.position).ToString("F3")+"m");float maximum=0;
    for(int i=0;i<180;i++){var before=wreck.transform.position;wreck.Step(1f/30);ground?.Enforce();Physics.SyncTransforms();maximum=Mathf.Max(maximum,Vector3.Distance(before,wreck.transform.position));if(maximum>.12f)throw new Exception("Post-initialization moray jump "+wreck.name+" max="+maximum);}
    report.AppendLine("PASS: "+wreck.name+" maximum step after terrain initialization="+maximum.ToString("F4")+"m");count++;
   }if(count==0)throw new Exception("No wreck moray checked");
  }catch(Exception e){failures++;report.AppendLine("FAIL wreck moray: "+e.Message);}
  Directory.CreateDirectory("Renders/FpsInvestigation");File.WriteAllText("Renders/FpsInvestigation/ModernControllerChecks.txt",report.ToString());
  FpsProjectValidation.FinalRendering();if(failures>0)throw new Exception("MODERN_CONTROLLER_FAILURES="+failures);Debug.Log("MODERN_CONTROLLER_CHECKS_PASSED");
 }
}
}
