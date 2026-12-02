using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
public static class DolphinSmoothMotion {
 const string Scene="Assets/Scenes/Underwater_Realistic.unity",Model="Assets/UnderwaterArt/BottlenoseDolphin/Bottlenose.fbx",Output="ArtSource/BottlenoseDolphin/SmoothMotion/";
 static DolphinSwimController[] Dolphins()=>UnityEngine.Object.FindObjectsByType<DolphinSwimController>(FindObjectsSortMode.None).OrderBy(d=>d.podIndex).ToArray();
 public static void Run(){
  AssetDatabase.Refresh();var importer=(ModelImporter)AssetImporter.GetAtPath(Model);importer.animationCompression=ModelImporterAnimationCompression.Off;importer.resampleCurves=false;var clips=importer.defaultClipAnimations;foreach(var c in clips){c.name="Bottlenose_Swim";c.loopTime=true;c.wrapMode=WrapMode.Loop;c.lockRootPositionXZ=true;c.lockRootHeightY=true;c.lockRootRotation=true;}importer.clipAnimations=clips;importer.SaveAndReimport();
  var clip=AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>().Single(c=>!c.name.StartsWith("__"));if(clip.frameRate<119||clip.length<1.24f||clip.length>1.27f)throw new Exception("Incorrect dense source timing: "+clip.frameRate+" Hz "+clip.length+" s");
  var scene=EditorSceneManager.OpenScene(Scene);foreach(var d in Dolphins()){var a=d.suppliedSwim;a.travelRateSmoothTime=.22f;a.exactTravelSync=true;var p=d.animationPlayer;p.AddClip(clip,clip.name);p.clip=clip;p.enabled=false;p.playAutomatically=false;EditorUtility.SetDirty(a);EditorUtility.SetDirty(p);}
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Validate();BottlenoseDolphinIntegration.ValidateBounds();Capture();Debug.Log("DOLPHIN_SMOOTH_MOTION_PASSED");
 }
 public static void Validate(){
  Directory.CreateDirectory(Output);EditorSceneManager.OpenScene(Scene);var report=new StringBuilder();foreach(var d in Dolphins()){
   var a=d.suppliedSwim;a.InitializePlayback();float clock=a.CycleTime;float peakStep=0;foreach(float target in new[]{1f,.5f,1.5f,0f}){float previous=a.CurrentRate;for(int frame=0;frame<180;frame++){a.MatchTravel(target*a.referenceTravelSpeed,a.referenceTravelSpeed);a.StepPlayback(1f/120);peakStep=Mathf.Max(peakStep,Mathf.Abs(a.CurrentRate-previous));if(!float.IsFinite(a.CurrentRate)||a.CurrentRate<0||Mathf.Abs(a.CurrentRate-target)>Mathf.Abs(previous-target)+.0001f)throw new Exception("Playback rate overshot target");previous=a.CurrentRate;}if(Mathf.Abs(a.CurrentRate-target)>.001f)throw new Exception("Playback rate did not settle");}
   if(peakStep>.05f)throw new Exception("Abrupt playback speed change");float stopped=a.CycleTime;for(int frame=0;frame<120;frame++)a.StepPlayback(1f/120);if(Mathf.Abs(a.CycleTime-stopped)>.0001f)throw new Exception("Stopped dolphin keeps stroking");
   var clip=d.animationPlayer.clip;var model=d.animationPlayer.gameObject;clip.SampleAnimation(model,0);var first=OctopusRepairValidation.Points(d.skin);clip.SampleAnimation(model,clip.length);float seam=first.Zip(OctopusRepairValidation.Points(d.skin),(x,y)=>(x-y).magnitude).Max();if(seam>.002f)throw new Exception("Loop pose seam");
   if(d.skin.sharedMesh.blendShapeCount!=10)throw new Exception("Volume corrections missing");for(int sample=0;sample<121;sample++){clip.SampleAnimation(model,clip.length*sample/120);int active=0;float sum=0;for(int shape=0;shape<10;shape++){float weight=d.skin.GetBlendShapeWeight(shape);if(weight>.01f)active++;sum+=weight;}if(active>2||Mathf.Abs(sum-100)>.1f)throw new Exception("Volume corrections not smoothly animated: active="+active+" sum="+sum);}var curves=AnimationUtility.GetCurveBindings(clip);int keys=curves.Select(b=>AnimationUtility.GetEditorCurve(clip,b).length).Max();if(keys<140)throw new Exception("Dense animation keys lost during import");report.AppendLine(d.name+": "+clip.frameRate+" Hz; "+clip.length+" s; max curve keys="+keys+"; 10 volume-correction shapes (at most two active); endpoint seam="+seam+" m; maximum playback-rate change per 120 Hz frame="+peakStep+". Acceleration/deceleration, half speed, cruise, faster speed, settled stop passed.");
  }
  EditorSceneManager.OpenScene(Scene);var dolphins=Dolphins();var distance=new float[3];float maxSpeedChange=0;var previousSpeed=new float[3];for(int frame=0;frame<7200;frame++)for(int i=0;i<3;i++){var d=dolphins[i];var before=d.transform.position;d.GetComponent<WreckCreature>().Step(1f/60);d.suppliedSwim.StepPlayback(1f/60);d.GetComponent<ReefAnimalClearance>().Enforce();Physics.SyncTransforms();distance[i]+=(d.transform.position-before).magnitude;if(frame>10)maxSpeedChange=Mathf.Max(maxSpeedChange,Mathf.Abs(d.ActualSpeed-previousSpeed[i]));previousSpeed[i]=d.ActualSpeed;if(!d.GetComponent<ReefSphereBody>().Clear(d.transform.position))throw new Exception("Patrol collision");}
  if(distance.Any(v=>v<100)||maxSpeedChange>.03f)throw new Exception("Non-smooth travel");report.AppendLine("120-second 60 Hz patrol: travel="+string.Join(", ",distance.Select(v=>v.ToString("F2")))+" m; max frame-to-frame travel-speed change after startup="+maxSpeedChange+" m/s; no collisions.");File.WriteAllText(Output+"UnitySmoothValidation.txt",report.ToString());Debug.Log(report.ToString());EditorSceneManager.OpenScene(Scene);
 }
 public static void Capture(){
  EditorSceneManager.OpenScene(Scene);var d=Dolphins()[0];var playback=d.suppliedSwim;playback.InitializePlayback();var skins=d.animationPlayer.GetComponentsInChildren<SkinnedMeshRenderer>();foreach(var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))if(!skins.Contains(r as SkinnedMeshRenderer))r.enabled=false;
  var camera=new GameObject("Smooth dolphin review").AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.035f,.09f,.14f);camera.nearClipPlane=.01f;camera.farClipPlane=100;camera.orthographic=true;camera.orthographicSize=1.45f;RenderSettings.fog=false;RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.5f,.5f,.5f);Shader.SetGlobalFloat("_ReefLight",1);
  foreach(var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))light.enabled=false;var key=new GameObject("Soft review light").AddComponent<Light>();key.type=LightType.Directional;key.intensity=.75f;key.transform.rotation=Quaternion.LookRotation(-d.transform.right-Vector3.up*.8f,d.transform.forward);
  Directory.CreateDirectory(Output+"Frames");for(int f=0;f<240;f++){d.GetComponent<WreckCreature>().Step(1f/60);playback.StepPlayback(1f/60);var center=d.transform.position+d.transform.up*.25f-d.transform.forward*.15f;camera.transform.position=center+d.transform.right*6;camera.transform.LookAt(center,d.transform.up);DolphinMotionIntegration.CapturePosed(camera,d.skin,Output+"Frames/"+f.ToString("D4")+".png");}EditorSceneManager.OpenScene(Scene);
 }
}
}



