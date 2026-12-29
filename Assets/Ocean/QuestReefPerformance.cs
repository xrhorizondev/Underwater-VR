using UnityEngine;
using UnityEngine.Rendering;
namespace Underwater {
// Installed in Android build scenes only. Colliders always remain active.
public class QuestReefPerformance:MonoBehaviour {
 public const float EyeResolution=.85f;
 public const int Samples=4;
 Camera view;
 [System.Serializable]
 public class StreamTarget {
  public Texture2D texture;
  public Renderer[] users;
  [System.NonSerialized] public float distance;
  [System.NonSerialized] public int requested=-1;
 }
 [HideInInspector] public StreamTarget[] streamTargets;
 float nextStream;
 void Update(){
  if(streamTargets==null||!view||Time.unscaledTime<nextStream)return;
  nextStream=Time.unscaledTime+.2f;
  Vector3 eye=view.transform.position;
  ApplyStreaming(streamTargets,eye);
 }
 public static void ApplyStreaming(StreamTarget[] streamTargets,Vector3 eye){
  foreach(var target in streamTargets){
   var tex=target.texture;
   if(!tex||!tex.streamingMipmaps)continue;
   float nearest=float.PositiveInfinity;
   foreach(var r in target.users){
    if(!r||!r.enabled||!r.gameObject.activeInHierarchy)continue;
    Bounds b=r.bounds;
    // Include off-axis objects before a head turn. Large silhouettes need more lead.
    float d=Mathf.Sqrt(b.SqrDistance(eye))-Mathf.Min(4,b.extents.magnitude*.4f);
    nearest=Mathf.Min(nearest,d);
    if(nearest<=14)break;
   }
   target.distance=nearest;
   int size=Mathf.Max(tex.width,tex.height);
   int tier=nearest<=14?4096:nearest<=23?2048:(size==1024?512:1024);
   int mip=0;
   while(size>tier&&mip+1<tex.mipmapCount){size>>=1;mip++;}
   // Retain detail for another two metres on retreat.
   if(target.requested>=0&&mip>target.requested){
    int held=Mathf.Max(tex.width,tex.height)>>target.requested;
    if(nearest<=(held>2048?16:25))continue;
   }
   if(target.requested==mip)continue;
   tex.requestedMipmapLevel=mip;
   target.requested=mip;
  }
 }
 void OnDisable(){
  if(streamTargets==null)return;
  foreach(var target in streamTargets){
   if(target.texture&&target.requested>=0)target.texture.ClearRequestedMipmapLevel();
   target.requested=-1;
  }
 }

 System.Collections.IEnumerator Start(){
#if UNITY_ANDROID && !UNITY_EDITOR
  var displays=new System.Collections.Generic.List<UnityEngine.XR.XRDisplaySubsystem>();
  // XR can start several seconds after launch when the headset is put on.
  // Twenty menu frames are not a reliable runtime initialization boundary.
  float displayDeadline=Time.realtimeSinceStartup+120;bool msaaApplied=false;
  while(Time.realtimeSinceStartup<displayDeadline){
   SubsystemManager.GetSubsystems(displays);bool applied=false;
   foreach(var display in displays)if(display.running&&display.GetRenderPassCount()>0){display.SetMSAALevel(Samples);applied=true;msaaApplied=true;}
   if(applied){yield return null;yield return null;foreach(var display in displays)if(display.running&&display.GetRenderPassCount()>0){display.GetRenderPass(0,out var pass);var target=display.GetRenderTextureForRenderPass(0);ReefCoverageSettings.SetSamples(target?target.antiAliasing:pass.renderTargetDesc.msaaSamples);Debug.Log("REEF_XR_MSAA requested="+Samples+" renderPassSamples="+pass.renderTargetDesc.msaaSamples+" textureSamples="+(target?target.antiAliasing:0));}break;}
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
#if UNITY_ANDROID && !UNITY_EDITOR
 // Captured on Quest 2 with Vulkan multiview. Keep the collection alive for
 // the scene and compile during loading, before the first habitat change.
 UnityEngine.Experimental.Rendering.GraphicsStateCollection pipelines;
 void WarmQuestPipelines(){
  if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Vulkan||!SystemInfo.supportsParallelPSOCreation)return;
  var data=Resources.Load<TextAsset>("QuestReefVulkan");
  if(!data)return;
  // LoadFromFile needs a filesystem path. Android APK resources are compressed.
  string path=System.IO.Path.Combine(Application.temporaryCachePath,System.IO.Path.GetRandomFileName()+".graphicsState");
  try{
   float start=Time.realtimeSinceStartup;
   System.IO.File.WriteAllBytes(path,data.bytes);
   pipelines=new UnityEngine.Experimental.Rendering.GraphicsStateCollection();
   if(!pipelines.LoadFromFile(path)||pipelines.totalGraphicsStateCount==0){
    Debug.LogWarning("Quest pipeline collection unavailable. Using normal shader creation.");
    return;
   }
   pipelines.WarmUp(default).Complete();
   Debug.Log($"REEF_PIPE bundled={pipelines.completedWarmupCount}/{pipelines.totalGraphicsStateCount} ms={(Time.realtimeSinceStartup-start)*1000:F1}");
  }catch(System.Exception error){
   Debug.LogWarning("Quest pipeline warmup skipped: "+error.Message);
  }finally{
   try{System.IO.File.Delete(path);}catch(System.IO.IOException){}catch(System.UnauthorizedAccessException){}
  }
 }
#endif
 void Awake(){
  // Match the baseline Quest display cadence; stereo FOV stays runtime-owned.
  Application.targetFrameRate=72;
  ReefCoverageSettings.SetSamples(Samples);Shader.SetGlobalFloat("_ReefFanPixelRadius",.6f);
  UnityEngine.XR.XRSettings.eyeTextureResolutionScale=EyeResolution;QualitySettings.antiAliasing=Samples;QualitySettings.shadows=ShadowQuality.All;QualitySettings.shadowResolution=ShadowResolution.High;QualitySettings.shadowDistance=33;QualitySettings.shadowCascades=0;QualitySettings.pixelLightCount=1;QualitySettings.lodBias=1.15f;QualitySettings.maximumLODLevel=0;QualitySettings.vSyncCount=0;QualitySettings.realtimeReflectionProbes=false;
  Shader.SetGlobalFloat("_ReefShadowDistance",QualitySettings.shadowDistance);
  if(RenderSettings.sun){RenderSettings.sun.shadows=LightShadows.Soft;RenderSettings.sun.shadowCustomResolution=1024;}
  QualitySettings.globalTextureMipmapLimit=0;QualitySettings.anisotropicFiltering=AnisotropicFiltering.ForceEnable;
  // Full ASTC mip chains for the 4K and 2K sets can exceed 600 MiB together.
  // This is a ceiling, not a reservation. Distant detail is still evicted.
  QualitySettings.streamingMipmapsMemoryBudget=Mathf.Max(768f,QualitySettings.streamingMipmapsMemoryBudget);
  QualitySettings.streamingMipmapsActive=true;
  // Without eviction Unity can keep all previously loaded detail until memory pressure.
  Texture.streamingTextureForceLoadAll=false;
  Texture.streamingTextureDiscardUnusedMips=true;
  foreach(var group in FindObjectsByType<LODGroup>(FindObjectsInactive.Include,FindObjectsSortMode.None))
   ReefStableLod.Pin(group);
  // Keep the shadow cutoff and far clip behind the maximum 26 m fog end.
  if(GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset pipeline){
   pipeline.shadowCascadeCount=1;
   pipeline.shadowDistance=33;
  }
  view=Camera.main;if(view){view.useOcclusionCulling=true;view.allowHDR=false;view.allowMSAA=true;view.farClipPlane=Mathf.Min(view.farClipPlane,33);var optics=view.GetComponent<ReefOptics>();if(optics)optics.enabled=false;view.depthTextureMode=DepthTextureMode.None;}
  // Mobile material conversion is performed by QuestReefBuild, before the APK
  // is written. Do not scan thousands of renderers or swap shaders on entry.
  // Unity culls against the stereo camera frustum and far plane, including the first frame after a teleport.
#if UNITY_ANDROID && !UNITY_EDITOR
  WarmQuestPipelines();
#endif
  bool measureTravel=ShouldMeasureHabitatTravel();
  bool measureBudget=ShouldMeasureBudget();
  bool measureClarity=ShouldMeasureClarity();
  bool measureDolphins=ShouldMeasureDolphins();
  bool measureFrames=measureTravel||measureBudget||measureClarity||measureDolphins||ConsumeFrameTestRequest();
  if(measureFrames&&!GetComponent<ReefWorkMetrics>())gameObject.AddComponent<ReefWorkMetrics>();
  if(measureFrames&&!GetComponent<ReefFrameMetrics>())gameObject.AddComponent<ReefFrameMetrics>();
  if(measureFrames){Debug.Log("REEF_DIAGNOSTICS travelRequested="+measureTravel);Debug.Log("REEF_VISUAL_QUALITY eyeScale="+UnityEngine.XR.XRSettings.eyeTextureResolutionScale+" MSAA="+QualitySettings.antiAliasing+" mipLimit="+QualitySettings.globalTextureMipmapLimit+" anisotropic="+QualitySettings.anisotropicFiltering);}
  if(measureTravel)StartCoroutine(MeasureHabitatTravel());
  if(measureBudget)gameObject.AddComponent<ReefBudgetExperiment>();
  if(measureClarity)gameObject.AddComponent<ReefClarityExperiment>();
  if(measureDolphins)StartCoroutine(MeasureDolphins());
 }
 static bool ShouldMeasureDolphins(){
#if UNITY_ANDROID && !UNITY_EDITOR
  using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");using var intent=activity.Call<AndroidJavaObject>("getIntent");return intent.Call<bool>("getBooleanExtra","reefDolphinTest",false);
#else
  return false;
#endif
 }
 System.Collections.IEnumerator MeasureDolphins(){
  yield return new WaitForSecondsRealtime(8);
  var motor=FindFirstObjectByType<DiverCollisionMotor>();if(!motor)yield break;
  using var exploration=new ReefDiagnosticExploration();var start=motor.transform.position;
  if(!motor.TryTeleport(OceanWorld.Centers[2])){Debug.LogWarning("REEF_DOLPHIN_TEST wreck landing blocked");yield break;}
  Debug.Log("REEF_DOLPHIN_TEST wreck=true");
  yield return new WaitForSecondsRealtime(45);
  motor.TryTeleport(start);Debug.Log("REEF_DOLPHIN_TEST complete");
 }
 static bool ShouldMeasureClarity(){
#if UNITY_ANDROID && !UNITY_EDITOR
  using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");using var intent=activity.Call<AndroidJavaObject>("getIntent");return intent.Call<bool>("getBooleanExtra","reefClarityTest",false);
#else
  return false;
#endif
 }
 static bool ShouldMeasureBudget(){
#if UNITY_ANDROID && !UNITY_EDITOR
  using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");using var intent=activity.Call<AndroidJavaObject>("getIntent");return intent.Call<bool>("getBooleanExtra","reefBudgetTest",false);
#else
  return false;
#endif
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
  float readyDeadline=Time.realtimeSinceStartup+45;while(!ReefDiagnosticExploration.RenderingReady()&&Time.realtimeSinceStartup<readyDeadline)yield return new WaitForSecondsRealtime(.25f);
  if(!ReefDiagnosticExploration.RenderingReady()){Debug.LogWarning("REEF_TRAVEL unavailable: XR is not rendering; no FPS result.");yield break;}
  var motor=FindFirstObjectByType<DiverCollisionMotor>();
  if(!motor)yield break;
  using var exploration=new ReefDiagnosticExploration();
  Vector3 start=motor.transform.position;
  for(int i=0;i<OceanWorld.Centers.Length;i++){
   if(!motor.TryTeleport(OceanWorld.Centers[i])){Debug.Log("REEF_TRAVEL blocked="+i);continue;}
   float end=Time.realtimeSinceStartup+3;
   int frames=0,slow=0;
   float worst=0;
   while(Time.realtimeSinceStartup<end){
    yield return null;
    if(!ReefDiagnosticExploration.RenderingReady()){Debug.LogWarning("REEF_TRAVEL interrupted: XR stopped rendering; discarded habitat="+i);motor.TryTeleport(start);yield break;}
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
