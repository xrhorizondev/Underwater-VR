using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
public static class FeaturedCreatureFullDetail {
 public static bool Required(Transform transform){
  var life=transform.GetComponentInParent<SeaLife>();string kind=life?life.kind.ToLowerInvariant():"";
  return kind.Contains("shark")||kind.Contains("dolphin")||kind.Contains("squid")||transform.GetComponentInParent<SquidSwimmer>();
 }
 public static void Apply(){
  int details=0,groups=0;
  foreach(var detail in UnityEngine.Object.FindObjectsByType<ReefFishDetail>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
   if(!Required(detail.transform))continue;var source=detail.GetComponent<Renderer>();
   if(source is SkinnedMeshRenderer skin)skin.sharedMesh=detail.full;else if(source){var filter=source.GetComponent<MeshFilter>();if(filter)filter.sharedMesh=detail.full;}
   if(detail.renderLevels!=null)foreach(var renderer in detail.renderLevels)if(renderer&&renderer!=source)renderer.enabled=false;
   if(source)source.enabled=true;UnityEngine.Object.DestroyImmediate(detail);details++;
  }
  foreach(var group in UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
   if(!Required(group.transform))continue;var levels=group.GetLODs();var full=new HashSet<Renderer>(levels.Length>0?levels[0].renderers:Array.Empty<Renderer>());
   group.ForceLOD(-1);
   foreach(var renderer in levels.SelectMany(l=>l.renderers).Where(r=>r).Distinct())renderer.enabled=full.Contains(renderer);
   var stable=group.GetComponent<ReefStableLod>();if(stable)UnityEngine.Object.DestroyImmediate(stable);
   UnityEngine.Object.DestroyImmediate(group);groups++;
  }
  Debug.Log("FEATURED_FULL_DETAIL_APPLIED marineDetails="+details+" lodGroups="+groups);
 }
 public static void RepairScene(){
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");Apply();Validate();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  QuestReefBuild.OptimizeScene();Validate();Debug.Log("FEATURED_FULL_DETAIL_SCENE_AND_BUILD_PASSED");
 }
 public static void Validate(){
  if(UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include,FindObjectsSortMode.None).Any(g=>Required(g.transform))||UnityEngine.Object.FindObjectsByType<ReefFishDetail>(FindObjectsInactive.Include,FindObjectsSortMode.None).Any(d=>Required(d.transform)))throw new Exception("Featured creature LOD remains");
  var actors=UnityEngine.Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None).Where(a=>Required(a.transform)).ToArray();
  foreach(var actor in actors){if(!actor.GetComponentsInChildren<Renderer>().Any(r=>r.enabled))throw new Exception("No full-detail renderer: "+actor.name);Debug.Log("FEATURED_FULL_DETAIL_PASS "+actor.kind+" / "+actor.name);}
  var squid=UnityEngine.Object.FindObjectsByType<SquidSwimmer>(FindObjectsSortMode.None);
  foreach(var actor in squid){if(!actor.GetComponentsInChildren<Renderer>().Any(r=>r.enabled))throw new Exception("No full-detail squid renderer: "+actor.name);Debug.Log("FEATURED_FULL_DETAIL_PASS Squid / "+actor.name);}
  if(!actors.Any(a=>a.kind.Contains("Dolphin"))||!actors.Any(a=>a.kind.ToLowerInvariant().Contains("shark"))||squid.Length==0)throw new Exception("Featured species coverage missing");
 }
}
}
