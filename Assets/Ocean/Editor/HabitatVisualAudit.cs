using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace Underwater.Editor {
public static class HabitatVisualAudit {
 const string Output="Renders/HabitatVisualAudit/";
 public static void Run(){
  Directory.CreateDirectory(Output);EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  var report=new List<string>();Prepare(report);Inspect(report);Capture("Source",report);
  QuestReefBuild.OptimizeScene();Inspect(report);Capture("Quest",report);
  File.WriteAllLines(Output+"Results.txt",report);Debug.Log("HABITAT_VISUAL_AUDIT_FINISHED");
 }
 static void Prepare(List<string> report){foreach(var g in UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)){if(!g.GetLODs().Any(l=>l.renderers.Any(r=>!r)))continue;var root=PrefabUtility.GetOutermostPrefabInstanceRoot(g.gameObject);if(root)PrefabUtility.UnpackPrefabInstance(root,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);var renderers=g.GetComponentsInChildren<Renderer>(true).Where(r=>r).ToArray();report.Add("REPAIRED missing LOD references "+g.name+" retained renderers="+renderers.Length);if(renderers.Length==0){var stable=g.GetComponent<ReefStableLod>();if(stable)UnityEngine.Object.DestroyImmediate(stable);UnityEngine.Object.DestroyImmediate(g);}else{g.SetLODs(new[]{new LOD(.001f,renderers)});g.RecalculateBounds();}}foreach(string p in new[]{"Assets/UnderwaterArt/BottlenoseDolphin/dolphin_diffuse_009.png","Assets/UnderwaterArt/BottlenoseDolphin/dolphin_normal_007.png","Assets/UnderwaterArt/SuppliedSharkDolphin/Shark/textures/Shark_Skin.jpeg"}){var t=(TextureImporter)AssetImporter.GetAtPath(p);if(t.filterMode==FilterMode.Trilinear&&t.anisoLevel>=4)continue;t.mipmapEnabled=true;t.filterMode=FilterMode.Trilinear;t.anisoLevel=4;t.SaveAndReimport();report.Add("FILTERED "+p);}EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());}
 static void Inspect(List<string> report){
  var renderers=UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
  var materials=renderers.SelectMany(r=>r.sharedMaterials).Where(m=>m).Distinct().ToArray();
  foreach(var m in materials)if(!m.shader||ShaderUtil.ShaderHasError(m.shader))throw new Exception("Broken shader: "+m.name);
  var paths=new HashSet<string>();foreach(var m in materials)foreach(var slot in m.GetTexturePropertyNames()){var t=m.GetTexture(slot);if(t)paths.Add(AssetDatabase.GetAssetPath(t));}
  foreach(var p in paths.OrderBy(p=>p))if(AssetImporter.GetAtPath(p) is TextureImporter t)report.Add("TEXTURE "+p+" mip="+t.mipmapEnabled+" filter="+t.filterMode+" aniso="+t.anisoLevel);
  int count=0;foreach(var g in UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)){var levels=g.GetLODs();for(int i=0;i<levels.Length;i++)if(levels[i].renderers.Any(r=>!r))report.Add("MISSING LOD renderer "+g.name+" parent="+g.transform.parent?.name+" scene="+g.gameObject.scene.name+" flags="+g.hideFlags+" level="+i+" references="+levels[i].renderers.Length);count++;}
  report.Add("PASS material shader compilation="+materials.Length+" LOD references="+count);
 }
 static void Capture(string scope,List<string> report){
  var camera=Camera.main;var optics=camera.GetComponent<ReefOptics>();if(optics)optics.enabled=false;camera.fieldOfView=75;camera.nearClipPlane=.03f;camera.allowMSAA=true;
  var scenery=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.gameObject.activeInHierarchy&&r.enabled&&r.sharedMaterial&&(r.sharedMaterial.shader.name.Contains("Reef")||r.name.Contains("coral")||r.name.Contains("Coral"))).ToArray();
  foreach(bool coral in new[]{false,true}){
   var sheet=new Texture2D(1440,2400,TextureFormat.RGB24,false);
   for(int zone=0;zone<8;zone++){
    var candidates=scenery.Where(r=>coral||r.bounds.size.y>.6f).Where(r=>r.bounds.size.magnitude>.6f&&r.bounds.size.magnitude<15).Where(r=>(r.name.IndexOf("coral",StringComparison.OrdinalIgnoreCase)>=0||r.transform.GetComponentsInParent<LODGroup>().Any(ReefStableLod.IsCoral))==coral).OrderBy(r=>(r.bounds.center-OceanWorld.Centers[zone]).sqrMagnitude).ToArray();
    if(candidates.Length==0)throw new Exception("No scenery for capture");var target=candidates[0];var focus=target.bounds.center;bool absent=coral&&Vector3.Distance(focus,OceanWorld.Centers[zone])>24;if(absent){focus=OceanWorld.Centers[zone];report.Add("NO LOCAL CORAL "+OceanWorld.Names[zone]+"; habitat overview captured instead");}
    for(int range=0;range<3;range++){
     float distance=new[]{3f,9f,22f}[range];camera.transform.position=focus+new Vector3(.25f,.24f,-1).normalized*distance;if(Physics.Raycast(new Ray(camera.transform.position+Vector3.up*80,Vector3.down),out var floor,160,1<<8,QueryTriggerInteraction.Ignore))camera.transform.position=new Vector3(camera.transform.position.x,Mathf.Max(camera.transform.position.y,floor.point.y+1.6f),camera.transform.position.z);camera.transform.LookAt(focus);UnityEngine.Object.FindFirstObjectByType<ReefAtmosphere>()?.Apply(camera);
     foreach(var detail in UnityEngine.Object.FindObjectsByType<ReefFishDetail>(FindObjectsSortMode.None))detail.Select(camera.transform.position);
     var rt=new RenderTexture(960,600,24){antiAliasing=4};camera.targetTexture=rt;camera.Render();var old=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(960,600,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,960,600),0,0);image.Apply();
     string file=scope+"_"+(coral?"Coral":"Rock")+"_"+(zone+1)+"_"+distance+"m.png";File.WriteAllBytes(Output+file,image.EncodeToPNG());
     for(int y=0;y<300;y++)for(int x=0;x<480;x++)sheet.SetPixel(range*480+x,(7-zone)*300+y,image.GetPixelBilinear(x/479f,y/299f));
     camera.targetTexture=null;RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(image);rt.Release();UnityEngine.Object.DestroyImmediate(rt);
     report.Add("CAPTURE "+file+" habitat="+OceanWorld.Names[zone]+" target="+(absent?"habitat overview":target.name)+" actualDistance="+Vector3.Distance(camera.transform.position,focus)+" focus="+focus);
    }
   }
   sheet.Apply();File.WriteAllBytes(Output+scope+"_"+(coral?"Coral":"Rock")+"_Sheet.png",sheet.EncodeToPNG());UnityEngine.Object.DestroyImmediate(sheet);
  }
 }
}
}
