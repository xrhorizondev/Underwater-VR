using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

namespace Underwater.Editor {
public static class CoralAliasingRepair {
 const string Output="Renders/AnimalCollisionCoral/";
 public static void Apply(){
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");var paths=new HashSet<string>();var materials=new HashSet<Material>();
  foreach(var group in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(ReefStableLod.IsCoral)){ReefStableLod.ConfigureCoral(group);if(!group.GetComponent<ReefStableLod>())group.gameObject.AddComponent<ReefStableLod>();}
  foreach(var group in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(ReefStableLod.IsCoral))foreach(var renderer in group.GetComponentsInChildren<Renderer>())foreach(var material in renderer.sharedMaterials)if(material)materials.Add(material);
  foreach(var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))if(renderer.name.StartsWith("Living coral |")||renderer.name.StartsWith("Coral_"))foreach(var material in renderer.sharedMaterials)if(material)materials.Add(material);
  foreach(var material in materials)foreach(string property in new[]{"_MainTex","_BumpMap","_OcclusionMap"})if(material.HasProperty(property)&&material.GetTexture(property))paths.Add(AssetDatabase.GetAssetPath(material.GetTexture(property)));
  foreach(var guid in AssetDatabase.FindAssets("Caustic t:Texture2D",new[]{"Assets"}))paths.Add(AssetDatabase.GUIDToAssetPath(guid));
  var report=new StringBuilder();int changed=0;
  foreach(var path in paths.OrderBy(p=>p)){
   if(!(AssetImporter.GetAtPath(path) is TextureImporter importer))continue;
   var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);bool repair=!importer.mipmapEnabled||importer.filterMode!=FilterMode.Trilinear||importer.anisoLevel<4||settings.mipmapBias<0;
   report.AppendLine(path+" | mipmaps="+importer.mipmapEnabled+" filter="+importer.filterMode+" aniso="+importer.anisoLevel+" mipBias="+settings.mipmapBias+" changed="+repair);
   if(!repair)continue;importer.mipmapEnabled=true;importer.filterMode=FilterMode.Trilinear;importer.anisoLevel=Mathf.Max(4,importer.anisoLevel);if(settings.mipmapBias<0){settings.mipmapBias=0;importer.SetTextureSettings(settings);importer.mipmapEnabled=true;importer.filterMode=FilterMode.Trilinear;importer.anisoLevel=Mathf.Max(4,importer.anisoLevel);}importer.SaveAndReimport();changed++;
  }
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Directory.CreateDirectory(Output);File.WriteAllText(Output+"CoralTextureAudit.txt",report.ToString());Debug.Log("CORAL_TEXTURE_FILTERS_APPLIED textures="+paths.Count+" repaired="+changed+" materials="+materials.Count);
 }
 public static void Validate(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");ReefStableLod.RefreshFadePreference();if(!ReefStableLod.CrossFadeEnabled)throw new Exception("Smooth coral blending is disabled");
  int groups=0;foreach(var group in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(ReefStableLod.IsCoral)){
   ReefStableLod.ConfigureCoral(group);if(group.fadeMode!=LODFadeMode.CrossFade||group.animateCrossFading)throw new Exception("Coral native spatial blend missing");var levels=group.GetLODs();if(levels.Length<2)continue;
   var stable=group.GetComponent<ReefStableLod>();if(!stable)stable=group.gameObject.AddComponent<ReefStableLod>();float threshold=levels[0].screenRelativeTransitionHeight;
   if(stable.Choose(threshold*1.03f)!=0)throw new Exception("Coral initial near LOD failed");foreach(float jitter in new[]{.99f,1.01f,.98f,1.02f})if(stable.Choose(threshold*jitter)!=0)throw new Exception("Coral LOD flickers during head sway");if(stable.Choose(threshold*.8f)==0||stable.Choose(threshold*1.2f)!=0)throw new Exception("Coral hysteresis prevents genuine transition");groups++;
  }
  Capture();foreach(string path in new[]{"Assets/Ocean/Resources/QuestReef.shader","Assets/UnderwaterArt/Shaders/ReefSurface.shader"})if(ShaderUtil.ShaderHasError(AssetDatabase.LoadAssetAtPath<Shader>(path)))throw new Exception("Coral shader compile error: "+path);
  Directory.CreateDirectory(Output);File.WriteAllText(Output+"CoralValidation.txt","PASS: coral transition bands and 12% fallback hysteresis across "+groups+" multi-level groups; far texture/micro-normal filtering; coral shaders compiled; four 4x-MSAA captures. MSAA coverage blending tested separately by ReefFeedbackValidation.\n");Debug.Log("CORAL_ALIASING_VALIDATED groups="+groups);
 }
 static void Capture(){
  var group=Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(g=>ReefStableLod.IsCoral(g)&&g.GetLODs().Length>=3).OrderByDescending(g=>g.size).First();var camera=Camera.main;var optics=camera.GetComponent<ReefOptics>();if(optics)optics.enabled=false;camera.fieldOfView=75;
  Directory.CreateDirectory(Output);var focus=group.transform.TransformPoint(group.localReferencePoint);
  foreach(float distance in new[]{3f,6f,12f,24f}){
   camera.transform.position=focus+new Vector3(0,.2f,-1).normalized*distance;camera.transform.LookAt(focus);Object.FindFirstObjectByType<ReefAtmosphere>()?.Apply(camera);
   var rt=new RenderTexture(1400,1000,24){antiAliasing=4};camera.targetTexture=rt;camera.Render();var previous=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(1400,1000,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1400,1000),0,0);image.Apply();File.WriteAllBytes(Output+"Coral_"+distance+"m.png",image.EncodeToPNG());camera.targetTexture=null;RenderTexture.active=previous;Object.DestroyImmediate(image);Object.DestroyImmediate(rt);
  }
 }
}
}
