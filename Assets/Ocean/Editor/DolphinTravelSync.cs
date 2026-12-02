using System;using System.IO;using System.Linq;using System.Text;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;
namespace Underwater.Editor {
public static class DolphinTravelSync {
 const string Scene="Assets/Scenes/Underwater_Realistic.unity",Output="ArtSource/BottlenoseDolphin/TravelSync/";
 public static void Run(){
  Directory.CreateDirectory(Output);var scene=EditorSceneManager.OpenScene(Scene);var dolphins=UnityEngine.Object.FindObjectsByType<DolphinSwimController>(FindObjectsSortMode.None).OrderBy(d=>d.podIndex).ToArray();if(dolphins.Length!=3)throw new Exception("Expected three dolphins");var report=new StringBuilder();
  foreach(var d in dolphins){var clip=d.animationPlayer.clip;var patrol=d.GetComponent<ReefLargeAnimalPatrol>();if(!patrol||!clip||clip.length<=0)throw new Exception("Missing original dolphin clip or patrol");float cruise=d.bodyLength*d.bodyLengthsPerStroke/clip.length;patrol.speed=cruise;d.referenceSpeed=cruise;d.suppliedSwim.referenceTravelSpeed=cruise;d.suppliedSwim.speed=1;d.suppliedSwim.exactTravelSync=true;EditorUtility.SetDirty(patrol);EditorUtility.SetDirty(d);EditorUtility.SetDirty(d.suppliedSwim);report.AppendLine(d.name+": calibrated stride ("+(d.bodyLength*d.bodyLengthsPerStroke)+" m) per "+clip.length+"-second original swim loop; cruise="+cruise+" m/s; animation=1x.");}
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Output+"Settings.txt",report.ToString());Validate();Debug.Log("DOLPHIN_TRAVEL_SYNC_PASSED\n"+report);
 }
 public static void Validate(){
  EditorSceneManager.OpenScene(Scene);var dolphins=UnityEngine.Object.FindObjectsByType<DolphinSwimController>(FindObjectsSortMode.None).OrderBy(d=>d.podIndex).ToArray();var travel=new float[3];var phase=new float[3];var maxRateError=new float[3];var report=new StringBuilder();const float dt=1f/120;
  for(int frame=0;frame<14400;frame++)for(int i=0;i<3;i++){var d=dolphins[i];var before=d.transform.position;float clock=d.suppliedSwim.CycleTime;d.GetComponent<WreckCreature>().Step(dt);d.suppliedSwim.StepPlayback(dt);d.GetComponent<ReefAnimalClearance>().Enforce();Physics.SyncTransforms();if(frame>=240){travel[i]+=Vector3.Distance(before,d.transform.position);phase[i]+=d.suppliedSwim.CycleTime-clock;maxRateError[i]=Mathf.Max(maxRateError[i],Mathf.Abs(d.suppliedSwim.CurrentRate-1));}if(!d.GetComponent<ReefSphereBody>().Clear(d.transform.position))throw new Exception("Dolphin collision at calibrated speed");}
  for(int i=0;i<3;i++){var d=dolphins[i];float metresPerCycle=travel[i]/(phase[i]/d.animationPlayer.clip.length);float error=Mathf.Abs(metresPerCycle-d.suppliedSwim.metresPerCycle)/d.suppliedSwim.metresPerCycle;if(error>.005f||maxRateError[i]>.005f||travel[i]<100)throw new Exception("Travel and stroke mismatch");report.AppendLine(d.name+": 120-second simulation, measured after 2-second settling: "+travel[i]+" m, "+phase[i]+" clip seconds; measured travel per swim cycle="+metresPerCycle+" m versus calibrated stride="+d.suppliedSwim.metresPerCycle+" m; max playback-rate error="+maxRateError[i]+"; no collisions.");}
  File.WriteAllText(Output+"Validation.txt",report.ToString());Debug.Log(report.ToString());EditorSceneManager.OpenScene(Scene);
 }
}
}

