using System;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
public static class DolphinVariedRoutesValidation {
 public static void Run(){ValidateStrokeClock();Simulate(1f/60);Simulate(1f/72);Simulate(1f/30);}
 static void ValidateStrokeClock(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  foreach(var d in UnityEngine.Object.FindObjectsByType<DolphinSwimController>(FindObjectsSortMode.None)){
   d.Initialize();var a=d.suppliedSwim;
   foreach(float rate in new[]{1f,.5f,0f,1.5f,0f})foreach(float dt in new[]{1f/72,1f/30,.08f}){
    float clock=a.CycleTime;var before=d.transform.position;
    d.transform.position+=d.transform.forward*d.referenceSpeed*rate*dt;a.StepPlayback(dt);
    float moved=Vector3.Distance(before,d.transform.position);float measured=(a.CycleTime-clock)/d.animationPlayer.clip.length*a.metresPerCycle;
    if(Mathf.Abs(moved-measured)>.00001f||Mathf.Abs(a.CurrentRate-rate)>.002f)throw new Exception("Distance clock did not track half/full/faster/stop travel");
   }
  }
  Debug.Log("DOLPHIN_DISTANCE_CLOCK_PASSED: half/full/faster travel, immediate stops, mixed frame durations.");
 }
 static void Simulate(float dt){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");Physics.SyncTransforms();
  var dolphins=UnityEngine.Object.FindObjectsByType<DolphinSwimController>(FindObjectsSortMode.None).OrderBy(d=>d.podIndex).ToArray();
  if(dolphins.Length!=3)throw new Exception("Expected three dolphins");
  var distance=new float[3];var stopped=new float[3];float maxStop=0,maxTurn=0,minGap=float.MaxValue;
  for(int frame=0;frame<Mathf.RoundToInt(600/dt);frame++){
   for(int i=0;i<dolphins.Length;i++){
    var d=dolphins[i];var before=d.transform.position;var rotation=d.transform.rotation;float cycle=d.suppliedSwim.CycleTime;
    d.GetComponent<WreckCreature>().Step(dt);d.GetComponent<ReefAnimalClearance>().Enforce();d.suppliedSwim.StepPlayback(dt);Physics.SyncTransforms();
    float moved=Vector3.Distance(before,d.transform.position);distance[i]+=moved;stopped[i]=moved<.001f?stopped[i]+dt:0;maxStop=Mathf.Max(maxStop,stopped[i]);maxTurn=Mathf.Max(maxTurn,Quaternion.Angle(rotation,d.transform.rotation)/dt);
    if(frame>0){float strokeDistance=(d.suppliedSwim.CycleTime-cycle)/d.animationPlayer.clip.length*d.suppliedSwim.metresPerCycle;if(Mathf.Abs(strokeDistance-moved)>.0003f)throw new Exception("Stroke and actual travel diverged at frame "+frame);}
    if(!float.IsFinite(d.transform.position.sqrMagnitude)||!d.GetComponent<ReefSphereBody>().Clear(d.transform.position))throw new Exception("Invalid or colliding dolphin pose at "+frame);
    if(moved>d.GetComponent<ReefLargeAnimalPatrol>().speed*dt*1.06f)throw new Exception("Dolphin jumped at route transition");
   }
   for(int i=0;i<3;i++)for(int j=i+1;j<3;j++){
    var a=dolphins[i].GetComponent<ReefSphereBody>();var b=dolphins[j].GetComponent<ReefSphereBody>();float gap=Vector3.Distance(a.WorldCenter,b.WorldCenter);minGap=Mathf.Min(minGap,gap);
    if(gap<a.radius+b.radius)throw new Exception("Dolphins intersected at frame "+frame+" gap="+gap);
   }
  }
  var changes=dolphins.Select(d=>d.GetComponent<ReefLargeAnimalPatrol>().RouteChanges).ToArray();
  string report="600-second "+(1/dt)+" Hz patrol: route changes="+string.Join(",",changes)+"; distance="+string.Join(",",distance)+"; max stop="+maxStop+"; max turn degrees/s="+maxTurn+"; min pod gap="+minGap;
  Debug.Log(report);
  if(changes.Any(c=>c<4)||maxStop>2||distance.Any(d=>d<100))throw new Exception("Route variation or continuous travel failed: "+report);
  Directory.CreateDirectory("Logs");File.WriteAllText("Logs/DolphinVariedRoutes_"+Mathf.RoundToInt(1/dt)+"Hz.txt",report);Debug.Log("DOLPHIN_VARIED_ROUTES_PASSED");
 }
}
}
