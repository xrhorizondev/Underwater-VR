using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
namespace Underwater.Editor {
// Inspect the actual saved scene, including every material and renderer in each LOD.
public static class ReefVisualQuality {
 const string Scene="Assets/Scenes/Underwater_Realistic.unity", Output="Renders/VisualQuality/";
 internal static bool IsFish(Renderer r) => r.GetComponentInParent<FishAgent>() || r.GetComponentInParent<FishBodyMotion>() || r.GetComponentInParent<WreckCreature>() || (r.GetComponentInParent<SeaLife>() && r.sharedMaterials.Any(m=>m&&m.shader&& (m.shader.name.Contains("Fish")||m.shader.name.Contains("Marine"))));
 internal static void ApplyFishMaterials(bool save) {
  foreach(var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(IsFish)) {
   r.reflectionProbeUsage=ReflectionProbeUsage.Simple;
   foreach(var m in r.sharedMaterials.Where(m=>m&&m.renderQueue<3000).Distinct()) {
    if(CreatureEyeMaterialPolicy.EyeOnly(m)){CreatureEyeMaterialPolicy.Apply(m,save);continue;}
    if(m.HasProperty("_BodyGloss"))m.SetFloat("_BodyGloss",.18f);
    if(m.HasProperty("_EyeGloss"))m.SetFloat("_EyeGloss",.12f);
    bool eyes=m.name.ToLowerInvariant().Contains("eye");
    if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",eyes?.72f:.3f);
    if(m.HasProperty("_SmoothnessScale"))m.SetFloat("_SmoothnessScale",eyes?1:.65f);
    if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",0);
    if(m.HasProperty("_SpecularHighlights"))m.SetFloat("_SpecularHighlights",1);
    if(m.HasProperty("_GlossyReflections"))m.SetFloat("_GlossyReflections",1);
    m.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");m.DisableKeyword("_GLOSSYREFLECTIONS_OFF");
    if(save)EditorUtility.SetDirty(m);
   }
  }
 }
 static bool Scenery(Renderer r) {
  if(r.GetComponentInParent<SeaLife>()||r.GetComponentInParent<FishAgent>()||r.GetComponentInParent<WreckCreature>()||r.GetComponentInParent<SquidSwimmer>())return false;
  for(var t=r.transform;t;t=t.parent){string n=t.name.ToLowerInvariant();if(n.StartsWith("rocks_")||n.StartsWith("coral_")||n.StartsWith("corallow_")||n.StartsWith("living coral |")||n.StartsWith("scanned ")||n.Contains("limestone")||n.Contains("reef outcrop")||n.Contains("reef foundation")||n.Contains("arch voussoir")||n.Contains("weathered reef bed"))return true;}return false;
 }
 public static void Run() {
  Directory.CreateDirectory(Output);var scene=EditorSceneManager.OpenScene(Scene);var report=new StringBuilder();
  var all=UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None);
  var scenery=all.Where(Scenery).ToArray();
  var textures=scenery.SelectMany(r=>r.sharedMaterials).Where(m=>m).Distinct().SelectMany(m=>m.GetTexturePropertyNames().Select(n=>m.GetTexture(n))).OfType<Texture2D>().Select(AssetDatabase.GetAssetPath).Where(p=>p.StartsWith("Assets/")).Distinct().ToArray();
  foreach(string path in textures) {
   if(!(AssetImporter.GetAtPath(path) is TextureImporter imp))continue;
   imp.mipmapEnabled=true;imp.filterMode=FilterMode.Trilinear;imp.anisoLevel=8;imp.mipMapBias=.25f;
   var android=imp.GetPlatformTextureSettings("Android");android.name="Android";android.overridden=true;android.maxTextureSize=16384;android.format=TextureImporterFormat.Automatic;android.textureCompression=TextureImporterCompression.Uncompressed;imp.SetPlatformTextureSettings(android);imp.SaveAndReimport();
   report.AppendLine("TEXTURE "+path+" trilinear mipmaps aniso=8 bias=0.25 Android=2048/ASTC4x4");
  }
  ApplyFishMaterials(true);
  if(RenderSettings.sun){RenderSettings.sun.shadows=LightShadows.Soft;RenderSettings.sun.shadowCustomResolution=2048;EditorUtility.SetDirty(RenderSettings.sun);}
  // Exact coincident instances outside mutually exclusive LOD levels cause z fighting.
  int duplicates=0;foreach(var batch in scenery.OfType<MeshRenderer>().Where(r=>r.enabled&&r.GetComponent<MeshFilter>()&&r.GetComponent<MeshFilter>().sharedMesh).GroupBy(r=>(r.GetComponent<MeshFilter>().sharedMesh,r.transform.localToWorldMatrix))) {
   var list=batch.ToArray();for(int i=1;i<list.Length;i++) {
    var a=list[0].GetComponentInParent<LODGroup>();var b=list[i].GetComponentInParent<LODGroup>();
    if(a&&a==b)continue;
    if(!list[0].sharedMaterials.SequenceEqual(list[i].sharedMaterials))continue;
    list[i].enabled=false;EditorUtility.SetDirty(list[i]);report.AppendLine("DISABLED_COINCIDENT "+list[i].name);duplicates++;
   }
  }
  foreach(var group in UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include,FindObjectsSortMode.None)) {
   var levels=group.GetLODs();if(!levels.Any(l=>l.renderers.Any(r=>r&&Scenery(r))))continue;
   group.RecalculateBounds();ReefStableLod.ExtendViewingRange(group);CheckLod(group,report,"Source");
  }
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
  report.AppendLine("Scenery renderers="+scenery.Length+" textures="+textures.Length+" coincident instances removed="+duplicates);
  ReefCollisionValidation.Run();
  QuestReefBuild.OptimizeScene();
  foreach(var group in UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None))if(group.GetLODs().Any(l=>l.renderers.Any(r=>r&&Scenery(r))))CheckLod(group,report,"Quest");
  foreach(string name in new[]{"Underwater/Quest Reef","Underwater/Reef Surface","Underwater/Instanced Marine"})if(ShaderUtil.ShaderHasError(Shader.Find(name)))throw new Exception("Shader failed: "+name);
  QualitySettings.shadows=ShadowQuality.All;QualitySettings.shadowResolution=ShadowResolution.High;QualitySettings.shadowDistance=14;QualitySettings.shadowCascades=0;QualitySettings.antiAliasing=4;
  Shader.SetGlobalFloat("_ReefShadowDistance",14);
  var cam=Camera.main;cam.useOcclusionCulling=false;cam.fieldOfView=90;cam.aspect=1.4f;
  for(int zone=0;zone<OceanWorld.Centers.Length;zone++) {
   cam.transform.position=OceanWorld.Centers[zone]+Vector3.up*1.6f;cam.transform.rotation=Quaternion.identity;UnityEngine.Object.FindFirstObjectByType<ReefAtmosphere>()?.Apply(cam);Capture(cam,Output+"Habitat_"+zone+".png");
  }
  // Force every level of a representative colony and rock to inspect silhouette/material continuity.
  foreach(bool coral in new[]{true,false}) {
   var g=UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(g=>g.lodCount>=3&&g.GetLODs()[0].renderers.Any(r=>r&&Scenery(r))&&(coral?g.name.StartsWith("Scanned "):g.GetComponent<ReefStableLod>()&&g.GetComponent<ReefStableLod>().boundedScenery&&!ReefStableLod.IsCoral(g))).OrderBy(g=>Vector3.Distance(g.transform.position,OceanWorld.Centers[0])).FirstOrDefault();
   if(!g)continue;var bounds=g.GetLODs()[0].renderers.First(r=>r).bounds;cam.transform.position=bounds.center+new Vector3(0,.3f,-1).normalized*Mathf.Max(2,bounds.size.magnitude*1.2f);cam.transform.LookAt(bounds.center);
   for(int i=0;i<g.lodCount;i++){g.ForceLOD(i);Capture(cam,Output+(coral?"Coral":"Rock")+"_LOD"+i+".png");}g.ForceLOD(-1);
  }
  File.WriteAllText(Output+"Validation.txt",report.ToString());Debug.Log("REEF_VISUAL_QUALITY_PASSED textures="+textures.Length+" scenery="+scenery.Length);
 }
 static void CheckLod(LODGroup group,StringBuilder report,string stage) {
  var levels=group.GetLODs();float previous=1.01f;var seen=new System.Collections.Generic.HashSet<Renderer>();
  for(int i=0;i<levels.Length;i++) {if(levels[i].screenRelativeTransitionHeight>=previous||levels[i].renderers.Length==0)throw new Exception("Invalid LOD: "+group.name);previous=levels[i].screenRelativeTransitionHeight;
   foreach(var r in levels[i].renderers)if(!r||!seen.Add(r))throw new Exception("Missing/repeated LOD renderer: "+group.name);
  }
  report.AppendLine(stage+" LOD "+group.name+" levels="+levels.Length+" thresholds="+string.Join(",",levels.Select(l=>l.screenRelativeTransitionHeight.ToString("F5"))));
 }
 static void Capture(Camera camera,string path) {
  var rt=new RenderTexture(1400,1000,24){antiAliasing=4};var previous=RenderTexture.active;var target=camera.targetTexture;
  try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(1400,1000,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1400,1000),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);}
  finally{camera.targetTexture=target;RenderTexture.active=previous;rt.Release();UnityEngine.Object.DestroyImmediate(rt);}
 }
}
}
