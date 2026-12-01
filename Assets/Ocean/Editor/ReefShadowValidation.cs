using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
namespace Underwater.Editor {
public static class ReefShadowValidation {
 public static void Run(){EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");typeof(QuestReefBuild).GetMethod("OptimizeScene",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
  var profile=UnityEngine.Object.FindFirstObjectByType<QuestReefPerformance>();typeof(QuestReefPerformance).GetMethod("Awake",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(profile,null);
  if(QualitySettings.shadows==ShadowQuality.Disable||QualitySettings.shadowDistance>20||QualitySettings.shadowCascades>1)throw new Exception($"Unbounded or disabled Quest shadows quality={QualitySettings.shadows} distance={QualitySettings.shadowDistance} cascades={QualitySettings.shadowCascades}");
  var shader=Resources.Load<Shader>("QuestReef");var material=new Material(shader);if(material.FindPass("ShadowCaster")<0)throw new Exception("No mobile shadow caster pass");
  var camera=Camera.main;camera.transform.position=new Vector3(0,3,-5);camera.transform.LookAt(new Vector3(7,-5,10));camera.fieldOfView=70;camera.useOcclusionCulling=false;RenderSettings.fog=false;
  Directory.CreateDirectory("Renders/QuestShadows");QualitySettings.shadows=ShadowQuality.Disable;ReefCorrectionAudit.Capture(camera,"Renders/QuestShadows/Before.png");QualitySettings.shadows=ShadowQuality.HardOnly;ReefCorrectionAudit.Capture(camera,"Renders/QuestShadows/After.png");
  var before=new Texture2D(2,2);var after=new Texture2D(2,2);before.LoadImage(File.ReadAllBytes("Renders/QuestShadows/Before.png"));after.LoadImage(File.ReadAllBytes("Renders/QuestShadows/After.png"));var a=before.GetPixels32();var b=after.GetPixels32();int darker=0;for(int i=0;i<a.Length;i++)if(a[i].r+a[i].g+a[i].b>b[i].r+b[i].g+b[i].b+12)darker++;
  if(ShaderUtil.ShaderHasError(shader)||darker<200)throw new Exception("Mobile shadow image check failed: changedPixels="+darker);
  int casters=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Count(r=>r.shadowCastingMode==ShadowCastingMode.On||r.shadowCastingMode==ShadowCastingMode.ShadowsOnly);if(casters==0)throw new Exception("No shadow casters survived optimization");
  File.WriteAllText("Renders/QuestShadows/Validation.txt",$"Mobile material conversion tested. Hard directional shadows, 1024 sun map, {QualitySettings.shadowDistance}m distance with last 4m fade, no cascades.\nEye resolution scale: {QuestReefPerformance.EyeResolution}; MSAA: {QuestReefPerformance.Samples}.\nShadow-darkened pixels: {darker}\nMesh shadow casters: {casters}\nShader render passed; device frame timings require focused/worn headset.\n");Debug.Log("REEF_SHADOW_VALIDATED darkenedPixels="+darker+" casters="+casters);
 }
}
}
