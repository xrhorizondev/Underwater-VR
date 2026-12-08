using System.Collections;using System.Collections.Generic;using UnityEngine;using UnityEngine.XR;
namespace Underwater {
// Intent-only diagnostic. Every temporary switch is restored after its phase.
public sealed class ReefBudgetExperiment:MonoBehaviour {
 Camera view;ShadowQuality shadows;float viewport,far;FishSchool[] schools;bool[] schoolEnabled;readonly List<Renderer> actors=new();readonly List<bool> actorEnabled=new();bool captured,invalidSample;ReefDiagnosticExploration exploration;
 IEnumerator Start(){
  yield return new WaitForSecondsRealtime(8);view=Camera.main;if(!view)yield break;
  float readyDeadline=Time.realtimeSinceStartup+45;while(!ReefDiagnosticExploration.RenderingReady()&&Time.realtimeSinceStartup<readyDeadline)yield return new WaitForSecondsRealtime(.25f);if(!ReefDiagnosticExploration.RenderingReady()){Debug.LogWarning("REEF_BUDGET unavailable: XR is not rendering; no FPS result.");yield break;}
  var motor=FindFirstObjectByType<DiverCollisionMotor>();if(motor){motor.TryTeleport(OceanWorld.Centers[0]);motor.FaceHeading(Vector3.forward);}
  exploration=new ReefDiagnosticExploration();shadows=QualitySettings.shadows;viewport=XRSettings.renderViewportScale;far=view.farClipPlane;schools=FindObjectsByType<FishSchool>(FindObjectsSortMode.None);schoolEnabled=new bool[schools.Length];for(int i=0;i<schools.Length;i++)schoolEnabled[i]=schools[i].enabled;
  foreach(var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)){var life=r.GetComponentInParent<SeaLife>();if(!life||life.kind=="Coral"||life.kind=="Fire coral"||life.kind=="Ray tail")continue;actors.Add(r);actorEnabled.Add(r.enabled);}captured=true;
  try{
  yield return Phase("baseline");if(invalidSample)yield break;
  QualitySettings.shadows=ShadowQuality.Disable;yield return Phase("without_shadows");if(invalidSample)yield break;Restore();
  foreach(var s in schools)s.enabled=false;yield return Phase("schools_paused");if(invalidSample)yield break;Restore();
  foreach(var r in actors)if(r)r.enabled=false;yield return Phase("without_animal_rendering");if(invalidSample)yield break;Restore();
  XRSettings.renderViewportScale=viewport*.7f;yield return Phase("reduced_pixel_load");if(invalidSample)yield break;Restore();
  view.farClipPlane=45;yield return Phase("short_view_distance");if(invalidSample)yield break;Restore();
  Debug.Log("REEF_BUDGET complete restored=true");
  }finally{Restore();exploration?.Dispose();exploration=null;}
 }
 IEnumerator Phase(string name){yield return new WaitForSecondsRealtime(1);float begin=Time.realtimeSinceStartup,end=begin+5,worst=0;int frames=0;Debug.Log("REEF_BUDGET begin="+name+" time="+begin+" viewport="+XRSettings.renderViewportScale+" shadows="+QualitySettings.shadows+" far="+view.farClipPlane);while(Time.realtimeSinceStartup<end){yield return null;if(!ReefDiagnosticExploration.RenderingReady()){invalidSample=true;Debug.LogWarning("REEF_BUDGET interrupted: XR stopped rendering; discarded phase="+name);yield break;}frames++;worst=Mathf.Max(worst,Time.unscaledDeltaTime*1000);}float elapsed=Time.realtimeSinceStartup-begin;Debug.Log("REEF_BUDGET result="+name+" fps="+(frames/elapsed).ToString("F2")+" frames="+frames+" seconds="+elapsed.ToString("F3")+" worstMs="+worst.ToString("F2"));}
 void Restore(){if(!captured)return;QualitySettings.shadows=shadows;XRSettings.renderViewportScale=viewport;if(view)view.farClipPlane=far;for(int i=0;i<schools.Length;i++)if(schools[i])schools[i].enabled=schoolEnabled[i];for(int i=0;i<actors.Count;i++)if(actors[i])actors[i].enabled=actorEnabled[i];}
 void OnDisable(){Restore();exploration?.Dispose();exploration=null;}
}
}
