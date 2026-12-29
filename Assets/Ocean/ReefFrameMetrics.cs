using UnityEngine;
using UnityEngine.XR;
using Unity.Profiling;

namespace Underwater {
// Fixed-size counters: no per-frame strings, allocations or scene searches.
// CPU/GPU timings may be unavailable on a runtime; zero is never a pass.
public sealed class ReefFrameMetrics : MonoBehaviour {
 readonly FrameTiming[] timing=new FrameTiming[1];
 readonly int[] histogram=new int[251];
 ReefStableLod[] coralGroups;
 DolphinSwimController[] dolphins;Vector3[] dolphinPositions;float[] dolphinClocks;Transform[][] dolphinBones;Quaternion[][] dolphinRotations;
 Transform head;Quaternion previous;float windowStart;int frames,turnFrames,slowTurns,overBudget;
 Camera measuredCamera;
 float fastest=float.PositiveInfinity,totalMs;
 int stereoFrames;
 float worst,cpuWorst,gpuWorst,xrGpuRawWorst,refreshRate=72;bool firstFocusedFrame;
 XRDisplaySubsystem display;ProfilerRecorder mainThread;
 ProfilerRecorder triangles,batches;long peakTriangles,peakBatches;
 void Start(){coralGroups=UnityEngine.Object.FindObjectsByType<ReefStableLod>(FindObjectsSortMode.None);
  dolphins=UnityEngine.Object.FindObjectsByType<DolphinSwimController>(FindObjectsSortMode.None);dolphinPositions=new Vector3[dolphins.Length];dolphinClocks=new float[dolphins.Length];dolphinBones=new Transform[dolphins.Length][];dolphinRotations=new Quaternion[dolphins.Length][];for(int i=0;i<dolphins.Length;i++){dolphinPositions[i]=dolphins[i].transform.position;dolphinBones[i]=dolphins[i].skin.bones;dolphinRotations[i]=new Quaternion[dolphinBones[i].Length];for(int j=0;j<dolphinBones[i].Length;j++)dolphinRotations[i][j]=dolphinBones[i][j].localRotation;}
  measuredCamera=Camera.main;if(measuredCamera)head=measuredCamera.transform;previous=head?head.rotation:Quaternion.identity;windowStart=Time.realtimeSinceStartup;
  var displays=new System.Collections.Generic.List<XRDisplaySubsystem>();SubsystemManager.GetSubsystems(displays);
  foreach(var candidate in displays)if(candidate.running){display=candidate;break;}
  if(display!=null&&display.TryGetDisplayRefreshRate(out float hz)&&hz>0)refreshRate=hz;
  mainThread=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread",1);
  triangles=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count",1);batches=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Batches Count",1);
 }
 void LateUpdate(){
  if(!Application.isFocused)return;
  if(!firstFocusedFrame){
   firstFocusedFrame=true;previous=head?head.rotation:Quaternion.identity;
   Debug.Log($"REEF_FIRST_FOCUSED_FRAME time={Time.realtimeSinceStartup:F3} loadingBoundaryIntervalMs={Time.unscaledDeltaTime*1000:F1} refreshHz={refreshRate:F1}");
   Debug.Log("REEF_MSAA requested="+QualitySettings.antiAliasing+" xrEyeSamples="+XRSettings.eyeTextureDesc.msaaSamples+" cameraMSAA="+(Camera.main&&Camera.main.allowMSAA)+" eyeSize="+XRSettings.eyeTextureWidth+"x"+XRSettings.eyeTextureHeight+" viewportScale="+XRSettings.renderViewportScale);
   return; // Report the loading boundary separately from steady exploration.
  }
  float ms=Time.unscaledDeltaTime*1000;
  bool turning=head&&Quaternion.Angle(previous,head.rotation)>30*Time.unscaledDeltaTime;
  if(head)previous=head.rotation;
  if(display!=null&&display.running&&display.GetRenderPassCount()>0&&measuredCamera&&measuredCamera.stereoEnabled)stereoFrames++;
  fastest=Mathf.Min(fastest,ms);totalMs+=ms;
  frames++;histogram[Mathf.Clamp(Mathf.CeilToInt(ms),0,250)]++;worst=Mathf.Max(worst,ms);
  if(ms>1000f/refreshRate)overBudget++;
  if(turning){turnFrames++;if(ms>1500f/refreshRate)slowTurns++;}
  FrameTimingManager.CaptureFrameTimings();
  if(FrameTimingManager.GetLatestTimings(1,timing)>0){cpuWorst=Mathf.Max(cpuWorst,(float)timing[0].cpuFrameTime);gpuWorst=Mathf.Max(gpuWorst,(float)timing[0].gpuFrameTime);}
  // Keep the provider value raw: this Quest/OpenXR combination returns values
  // matching VrApi milliseconds despite the API documenting seconds.
  if(display!=null&&display.TryGetAppGPUTimeLastFrame(out float gpuRaw))xrGpuRawWorst=Mathf.Max(xrGpuRawWorst,gpuRaw);
  if(mainThread.Valid)cpuWorst=Mathf.Max(cpuWorst,mainThread.LastValue/1000000f);
  if(triangles.Valid)peakTriangles=System.Math.Max(peakTriangles,triangles.LastValue);if(batches.Valid)peakBatches=System.Math.Max(peakBatches,batches.LastValue);
  if(Time.realtimeSinceStartup-windowStart<5)return;
  for(int i=0;i<dolphins.Length;i++){var d=dolphins[i];if(!d)continue;var a=d.suppliedSwim;float cycle=a?a.CycleTime:0,boneMotion=0;for(int j=0;j<dolphinBones[i].Length;j++){var bone=dolphinBones[i][j];if(!bone)continue;boneMotion=Mathf.Max(boneMotion,Quaternion.Angle(dolphinRotations[i][j],bone.localRotation));dolphinRotations[i][j]=bone.localRotation;}Debug.Log("REEF_DOLPHIN actor="+d.name+" travel="+Vector3.Distance(dolphinPositions[i],d.transform.position).ToString("F3")+" strokeAdvance="+(cycle-dolphinClocks[i]).ToString("F3")+" boneDegrees="+boneMotion.ToString("F2")+" speed="+d.ActualSpeed.ToString("F3")+" strokeEnabled="+(a&&a.isActiveAndEnabled)+" inRange="+ReefSimulationRange.Active(d.transform)+" menu="+(Diver.Instance&&Diver.Instance.MenuOpen));dolphinPositions[i]=d.transform.position;dolphinClocks[i]=cycle;}
  int target=Mathf.CeilToInt(frames*.95f),sum=0,p95=250;
  for(int i=0;i<histogram.Length;i++){sum+=histogram[i];if(sum>=target){p95=i;break;}}
  Debug.Log($"REEF_FRAMES time={Time.realtimeSinceStartup:F1} zone={(Diver.Instance?Diver.Instance.Zone:-1)} frames={frames} stereoFrames={stereoFrames} minMs={fastest:F3} sumMs={totalMs:F3} maxMs={worst:F3} p95MsCeil={p95} worstMs={worst:F1} refreshHz={refreshRate:F1} intervalOverBudget={overBudget} turnFrames={turnFrames} turnMissedIntervals={slowTurns} mainThreadWorstMs={cpuWorst:F1} gpuWorstMs={gpuWorst:F1} xrGpuRawWorst={xrGpuRawWorst:F3} mainThreadTimingAvailable={cpuWorst>0} gpuTimingAvailable={gpuWorst>0}");
  Debug.Log($"REEF_DRAW triangles={peakTriangles} drawCalls={peakBatches} nativeLod=true crossFadeEnabled={ReefStableLod.CrossFadeEnabled} countersAvailable={triangles.Valid&&batches.Valid}");peakTriangles=peakBatches=0;
  int near=0,mid=0,far=0,culled=0,blending=0;foreach(var g in coralGroups)if(g){int level=g.SelectedDistanceLod;if(level==0)near++;else if(level==1)mid++;else if(level==2)far++;else culled++;if(g.InFadeBand)blending++;}Debug.Log($"REEF_LOD_NATIVE predictedNear={near} predictedMid={mid} predictedFar={far} predictedCulled={culled} inSpatialBand={blending}");  System.Array.Clear(histogram,0,histogram.Length);fastest=float.PositiveInfinity;totalMs=0;stereoFrames=frames=turnFrames=slowTurns=overBudget=0;worst=cpuWorst=gpuWorst=xrGpuRawWorst=0;windowStart=Time.realtimeSinceStartup;
 }
 void OnApplicationFocus(bool focused){if(!focused)return;System.Array.Clear(histogram,0,histogram.Length);fastest=float.PositiveInfinity;totalMs=0;stereoFrames=frames=turnFrames=slowTurns=overBudget=0;worst=cpuWorst=gpuWorst=xrGpuRawWorst=0;windowStart=Time.realtimeSinceStartup;if(head)previous=head.rotation;}
 void OnDestroy(){mainThread.Dispose();triangles.Dispose();batches.Dispose();}
}
}
