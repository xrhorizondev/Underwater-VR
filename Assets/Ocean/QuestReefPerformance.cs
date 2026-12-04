using UnityEngine;
using UnityEngine.Rendering;
namespace Underwater {
// Installed in Android build scenes only. Colliders always remain active.
public class QuestReefPerformance:MonoBehaviour {
 public const float EyeResolution=.85f;
 public const int Samples=4;
 Camera view;
 System.Collections.IEnumerator Start(){
#if UNITY_ANDROID && !UNITY_EDITOR
  var displays=new System.Collections.Generic.List<UnityEngine.XR.XRDisplaySubsystem>();
  // XR can start several seconds after launch when the headset is put on.
  // Twenty menu frames are not a reliable runtime initialization boundary.
  float displayDeadline=Time.realtimeSinceStartup+120;bool msaaApplied=false;
  while(Time.realtimeSinceStartup<displayDeadline){
   SubsystemManager.GetSubsystems(displays);bool applied=false;
   foreach(var display in displays)if(display.running&&display.GetRenderPassCount()>0){display.SetMSAALevel(Samples);applied=true;msaaApplied=true;}
   if(applied){yield return null;yield return null;foreach(var display in displays)if(display.running&&display.GetRenderPassCount()>0){display.GetRenderPass(0,out var pass);var target=display.GetRenderTextureForRenderPass(0);Debug.Log("REEF_XR_MSAA requested="+Samples+" renderPassSamples="+pass.renderTargetDesc.msaaSamples+" textureSamples="+(target?target.antiAliasing:0));}break;}
   yield return new WaitForSecondsRealtime(.25f);
  }
  if(!msaaApplied)Debug.LogWarning("Quest XR display did not become ready for MSAA configuration.");
  for(int attempt=0;attempt<20;attempt++){
   if(UnityEngine.XR.OpenXR.OpenXRRuntime.IsExtensionEnabled("XR_EXT_performance_settings")){
    bool cpu=UnityEngine.XR.OpenXR.Features.Extensions.PerformanceSettings.XrPerformanceSettingsFeature.SetPerformanceLevelHint(UnityEngine.XR.OpenXR.Features.Extensions.PerformanceSettings.PerformanceDomain.Cpu,UnityEngine.XR.OpenXR.Features.Extensions.PerformanceSettings.PerformanceLevelHint.SustainedHigh);
    bool gpu=UnityEngine.XR.OpenXR.Features.Extensions.PerformanceSettings.XrPerformanceSettingsFeature.SetPerformanceLevelHint(UnityEngine.XR.OpenXR.Features.Extensions.PerformanceSettings.PerformanceDomain.Gpu,UnityEngine.XR.OpenXR.Features.Extensions.PerformanceSettings.PerformanceLevelHint.SustainedHigh);
    if(cpu&&gpu){Debug.Log("REEF_PERFORMANCE_HINTS cpu=true gpu=true level=SustainedHigh");yield break;}
   }
   yield return new WaitForSecondsRealtime(.25f);
  }
  Debug.LogWarning("Quest sustained-performance hints unavailable on this runtime.");
#endif
  yield break;
 }
 void Awake(){
  // Match the baseline Quest display cadence; stereo FOV stays runtime-owned.
  Application.targetFrameRate=72;
  UnityEngine.XR.XRSettings.eyeTextureResolutionScale=EyeResolution;QualitySettings.antiAliasing=Samples;QualitySettings.shadows=ShadowQuality.HardOnly;QualitySettings.shadowResolution=ShadowResolution.Medium;QualitySettings.shadowDistance=14;QualitySettings.shadowCascades=0;QualitySettings.pixelLightCount=1;QualitySettings.lodBias=1.15f;QualitySettings.maximumLODLevel=0;QualitySettings.vSyncCount=0;QualitySettings.realtimeReflectionProbes=false;
  Shader.SetGlobalFloat("_ReefShadowDistance",QualitySettings.shadowDistance);
  if(RenderSettings.sun){RenderSettings.sun.shadows=LightShadows.Hard;RenderSettings.sun.shadowCustomResolution=1024;}
  QualitySettings.globalTextureMipmapLimit=0;QualitySettings.anisotropicFiltering=AnisotropicFiltering.ForceEnable;
  QualitySettings.streamingMipmapsActive=true;QualitySettings.streamingMipmapsMemoryBudget=256;
  view=Camera.main;if(view){view.allowHDR=false;view.allowMSAA=true;view.farClipPlane=160;var optics=view.GetComponent<ReefOptics>();if(optics)optics.enabled=false;view.depthTextureMode=DepthTextureMode.None;}
  // Mobile material conversion is performed by QuestReefBuild, before the APK
  // is written. Do not scan thousands of renderers or swap shaders on entry.
  // Unity culls against the stereo camera frustum and far plane, including the first frame after a teleport.
  bool measureTravel=ShouldMeasureHabitatTravel();
  bool measureFrames=measureTravel||ConsumeFrameTestRequest();
  if(measureFrames&&!GetComponent<ReefFrameMetrics>())gameObject.AddComponent<ReefFrameMetrics>();
  if(measureFrames){Debug.Log("REEF_DIAGNOSTICS travelRequested="+measureTravel);Debug.Log("REEF_VISUAL_QUALITY eyeScale="+UnityEngine.XR.XRSettings.eyeTextureResolutionScale+" MSAA="+QualitySettings.antiAliasing+" mipLimit="+QualitySettings.globalTextureMipmapLimit+" anisotropic="+QualitySettings.anisotropicFiltering);}
  if(measureTravel)StartCoroutine(MeasureHabitatTravel());
 }
 static bool ConsumeFrameTestRequest(){
#if UNITY_ANDROID && !UNITY_EDITOR
  using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))using(var intent=activity.Call<AndroidJavaObject>("getIntent"))if(intent.Call<bool>("getBooleanExtra","reefFrameTest",false))return true;
  string marker=System.IO.Path.Combine(Application.persistentDataPath,"reef-frame-test");
  if(!System.IO.File.Exists(marker))return false;
  System.IO.File.Delete(marker);return true;
#else
  return false;
#endif
 }
 static bool ShouldMeasureHabitatTravel(){
#if UNITY_ANDROID && !UNITY_EDITOR
  using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
  using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");
  using var intent=activity.Call<AndroidJavaObject>("getIntent");
  return intent.Call<bool>("getBooleanExtra","reefTravelTest",false)||System.IO.File.Exists(System.IO.Path.Combine(Application.persistentDataPath,"reef-travel-test"));
#else
  return false;
#endif
 }
 System.Collections.IEnumerator MeasureHabitatTravel(){
  yield return new WaitForSecondsRealtime(8);
  var motor=FindFirstObjectByType<DiverCollisionMotor>();
  if(!motor)yield break;
  Vector3 start=motor.transform.position;
  for(int i=0;i<OceanWorld.Centers.Length;i++){
   if(!motor.TryTeleport(OceanWorld.Centers[i])){Debug.Log("REEF_TRAVEL blocked="+i);continue;}
   float end=Time.realtimeSinceStartup+3;
   int frames=0,slow=0;
   float worst=0;
   while(Time.realtimeSinceStartup<end){
    yield return null;
    float ms=Time.unscaledDeltaTime*1000;
    frames++;
    if(ms>27.8f)slow++;
    worst=Mathf.Max(worst,ms);
   }
   Debug.Log($"REEF_TRAVEL habitat={i} frames={frames} overTwoRefreshes={slow} worstMs={worst:F1}");
  }
  motor.TryTeleport(start);
  Debug.Log("REEF_TRAVEL complete");
 }
}
}
