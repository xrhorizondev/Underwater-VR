using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Underwater.Editor {
public sealed class ReefUrpMigration:IProcessSceneWithReport {
 public int callbackOrder=>int.MaxValue;
 public void OnProcessScene(Scene scene,BuildReport report) {
  if(!GraphicsSettings.currentRenderPipeline)return;
  foreach(var root in scene.GetRootGameObjects())foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))
   foreach(var material in renderer.sharedMaterials)ReefUrpMaterials.Convert(material);
 }
 [MenuItem("Underwater/Convert materials to stock URP")]
 public static void Run() {
  if(!GraphicsSettings.currentRenderPipeline)throw new Exception("Assign a URP pipeline before conversion.");
  int converted=0;var changed=new System.Collections.Generic.List<string>();
  foreach(var pair in new[]{("UrpRuntimeParticles","Universal Render Pipeline/Particles/Unlit"),("UrpContactFeedback","Universal Render Pipeline/Unlit")}) {
   string path="Assets/Ocean/Resources/"+pair.Item1+".mat";
   if(AssetDatabase.LoadAssetAtPath<Material>(path))continue;
   var material=new Material(Shader.Find(pair.Item2));ReefUrpMaterials.Surface(material,true,false);material.SetFloat("_Cull",0);
   AssetDatabase.CreateAsset(material,path);changed.Add(path);
  }
  foreach(string guid in AssetDatabase.FindAssets("t:Material",new[]{"Assets"})) {
   string path=AssetDatabase.GUIDToAssetPath(guid);
   // Embedded model materials are read-only; authored .mat assets are converted in place.
   if(!path.EndsWith(".mat",StringComparison.OrdinalIgnoreCase))continue;
   var material=AssetDatabase.LoadAssetAtPath<Material>(path);
   if(!ReefUrpMaterials.Convert(material))continue;
   EditorUtility.SetDirty(material);converted++;changed.Add(path);
  }
  // The newly imported arch already used Lit but its base map was unassigned.
  const string archFolder="Assets/UnderwaterArt/upated Models/Rock arch/";
  var arch=AssetDatabase.LoadAssetAtPath<Material>(archFolder+"New folder/02 Encrusted limestone [mat_00001].mat");
  var originalArch=AssetDatabase.LoadAssetAtPath<Material>(archFolder+"02 Encrusted limestone [mat_00001].mat");
  if(arch&&originalArch&&!arch.GetTexture("_BaseMap")&&originalArch.GetTexture("_BaseMap")) {
   arch.SetTexture("_BaseMap",originalArch.GetTexture("_BaseMap"));EditorUtility.SetDirty(arch);changed.Add(AssetDatabase.GetAssetPath(arch));
  }
  AssetDatabase.SaveAssets();
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  int checkedMaterials=0;
  foreach(var root in scene.GetRootGameObjects())foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))foreach(var material in renderer.sharedMaterials) {
   if(!material)throw new Exception("Missing material on "+renderer.name);
   if(ReefUrpMaterials.Convert(material))throw new Exception("Unconverted embedded material: "+renderer.name+" / "+material.name);
   if(ShaderUtil.ShaderHasError(material.shader))throw new Exception("Shader error: "+material.shader.name);
   checkedMaterials++;
  }
  Directory.CreateDirectory("Renders/URP");
  File.WriteAllLines("Renders/URP/SceneMaterials.txt",UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None).SelectMany(r=>r.sharedMaterials.Where(m=>m).Select(m=>r.name+" | "+m.name+" | "+(m.HasProperty("_BaseMap")&&m.GetTexture("_BaseMap")?m.GetTexture("_BaseMap").name:"NO BASE MAP")+" | "+AssetDatabase.GetAssetPath(m))));
  var camera=Camera.main;if(!camera)throw new Exception("Missing main camera");
  var target=new RenderTexture(960,540,24);
  RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
  var previous=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(960,540,TextureFormat.RGB24,false);
  image.ReadPixels(new Rect(0,0,960,540),0,0);image.Apply();File.WriteAllBytes("Renders/URP/Scene.png",image.EncodeToPNG());
  int magenta=image.GetPixels32().Count(c=>c.r>240&&c.b>240&&c.g<15);
  if(magenta>960*540/100)throw new Exception("Preview contains error-pink pixels: "+magenta);
  RenderTexture.active=previous;camera.targetTexture=null;UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(target);
  File.WriteAllLines("Renders/URP/ChangedMaterials.txt",changed);
  File.WriteAllText("Renders/URP/Validation.json",JsonUtility.ToJson(new Result{converted=converted,checkedMaterials=checkedMaterials,passed=true},true));
  Debug.Log($"URP_MIGRATION_PASSED converted={converted} checkedSceneSlots={checkedMaterials}");
 }
 [Serializable]class Result {public int converted,checkedMaterials;public bool passed;}
}
}
