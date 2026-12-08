using System.Collections;using System.Collections.Generic;using UnityEngine;using UnityEngine.XR;
namespace Underwater {
// Explicit intent only. Compare actual eye targets, not just the requested setting.
public sealed class ReefClarityExperiment:MonoBehaviour {
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void CoverageDefaults(){Shader.SetGlobalFloat("_ReefFanPixelRadius",.6f);ReefCoverageSettings.SetSamples(Mathf.Max(1,QualitySettings.antiAliasing));}
 readonly List<XRDisplaySubsystem> displays=new();ReefDiagnosticExploration exploration;float initialScale,initialFan;int initialSamples;bool captured,invalid,repeatOnly;
 IEnumerator Start(){
  repeatOnly=RepeatRequested();yield return new WaitForSecondsRealtime(repeatOnly?15:8);float deadline=Time.realtimeSinceStartup+45;while(!ReefDiagnosticExploration.RenderingReady()&&Time.realtimeSinceStartup<deadline)yield return new WaitForSecondsRealtime(.25f);
  if(!ReefDiagnosticExploration.RenderingReady()){Debug.LogWarning("REEF_CLARITY unavailable: no rendered XR frame");yield break;}
  initialScale=XRSettings.eyeTextureResolutionScale;initialSamples=QualitySettings.antiAliasing;initialFan=Shader.GetGlobalFloat("_ReefFanPixelRadius");captured=true;exploration=new ReefDiagnosticExploration();
  var motor=FindFirstObjectByType<DiverCollisionMotor>();if(motor){motor.TryTeleport(OceanWorld.Centers[0]);motor.FaceHeading(Vector3.forward);}
  try{
   if(repeatOnly){yield return Phase("4x_repeat_before",4,.85f,.6f);if(invalid)yield break;yield return Phase("8x_repeat",8,.85f,.6f);if(invalid)yield break;yield return Phase("4x_repeat_after",4,.85f,.6f);if(invalid)yield break;}
   else{
   yield return Phase("4x_085_no_strand_filter",4,.85f,0);if(invalid)yield break;
   yield return Phase("4x_085_strand_filter",4,.85f,.6f);if(invalid)yield break;
   yield return Phase("8x_085_strand_filter",8,.85f,.6f);if(invalid)yield break;
   yield return Phase("4x_100_strand_filter",4,1f,.6f);if(invalid)yield break;
   yield return Phase("4x_090_strand_filter",4,.9f,.6f);if(invalid)yield break;
   }
  }finally{Restore();}
  Debug.Log("REEF_CLARITY complete restored=true");
 }
 IEnumerator Phase(string name,int requested,float scale,float strand){
  if(!ReefDiagnosticExploration.RenderingReady()){invalid=true;yield break;}
  XRSettings.eyeTextureResolutionScale=scale;QualitySettings.antiAliasing=requested;Shader.SetGlobalFloat("_ReefFanPixelRadius",strand);
  SubsystemManager.GetSubsystems(displays);foreach(var display in displays)if(display.running&&display.GetRenderPassCount()>0){display.GetRenderPass(0,out var pass);var descriptor=pass.renderTargetDesc;descriptor.msaaSamples=requested;int supported=SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor);Debug.Log($"REEF_CLARITY support phase={name} requested={requested} renderTextureSupport={supported}");display.SetMSAALevel(requested);}
  yield return new WaitForSecondsRealtime(repeatOnly?3:2);
  int actual=0;foreach(var display in displays)if(display.running&&display.GetRenderPassCount()>0){display.GetRenderPass(0,out var pass);var texture=display.GetRenderTextureForRenderPass(0);actual=texture?texture.antiAliasing:pass.renderTargetDesc.msaaSamples;ReefCoverageSettings.SetSamples(actual);Debug.Log($"REEF_CLARITY target phase={name} requested={requested} actual={actual} descriptorSamples={pass.renderTargetDesc.msaaSamples} eyeScale={scale} size={pass.renderTargetDesc.width}x{pass.renderTargetDesc.height} slices={pass.renderTargetDesc.volumeDepth} foveation={display.foveatedRenderingLevel} foveationFlags={display.foveatedRenderingFlags}");}
  if(actual==0||!ReefDiagnosticExploration.RenderingReady()){invalid=true;Debug.LogWarning("REEF_CLARITY discarded: no rendered target");yield break;}
  float begin=Time.realtimeSinceStartup,end=begin+(repeatOnly?8:6),worst=0;int frames=0,missed=0;while(Time.realtimeSinceStartup<end){yield return null;if(!ReefDiagnosticExploration.RenderingReady()){invalid=true;Debug.LogWarning("REEF_CLARITY interrupted; discarded phase="+name);yield break;}frames++;worst=Mathf.Max(worst,Time.unscaledDeltaTime*1000);if(Time.unscaledDeltaTime>1.05f/72)missed++;}
  Debug.Log($"REEF_CLARITY result phase={name} requested={requested} actual={actual} fps={frames/(Time.realtimeSinceStartup-begin):F2} worstMs={worst:F2} missed72Intervals={missed} time={Time.realtimeSinceStartup:F2}");
 }
 static bool RepeatRequested(){
#if UNITY_ANDROID && !UNITY_EDITOR
  using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");using var intent=activity.Call<AndroidJavaObject>("getIntent");return intent.Call<bool>("getBooleanExtra","reefClarityRepeat",false);
#else
  return false;
#endif
 } void Restore(){if(!captured)return;XRSettings.eyeTextureResolutionScale=initialScale;QualitySettings.antiAliasing=initialSamples;ReefCoverageSettings.SetSamples(initialSamples);Shader.SetGlobalFloat("_ReefFanPixelRadius",initialFan);SubsystemManager.GetSubsystems(displays);foreach(var display in displays)if(display.running)display.SetMSAALevel(initialSamples);exploration?.Dispose();exploration=null;}
 void OnDisable(){Restore();}
}
}
