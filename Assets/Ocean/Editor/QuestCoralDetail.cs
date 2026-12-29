using System.Collections.Generic;using System.Linq;using UnityEngine;using UnityEditor;
namespace Underwater.Editor {
internal static class QuestCoralDetail {
 internal static void PrepareCorals(ReefAtmosphere atmosphere){
  var visible=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
   .Where(r=>r.enabled&&!r.forceRenderingOff&&IsColony(r)).ToArray();
  var owned=new HashSet<Renderer>(Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)
   .Where(g=>g.enabled).SelectMany(g=>g.GetLODs()).SelectMany(l=>l.renderers));
  int added=0;
  foreach(var r in visible){
   if(owned.Contains(r)||r.GetComponent<LODGroup>()||r.GetComponentInParent<SeaLife>())continue;
   var group=r.gameObject.AddComponent<LODGroup>();
   group.SetLODs(new[]{new LOD(.01f,new Renderer[]{r})});
   if(!r.GetComponent<ReefStableLod>())r.gameObject.AddComponent<ReefStableLod>();
   ReefStableLod.ConfigureCoral(group);
   added++;
  }
  if(!atmosphere)return;
  atmosphere.questCorals=visible.Where(r=>r.gameObject.layer==8&&
   r.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off&&
   !r.GetComponentInParent<SeaLife>()&&!r.GetComponentInParent<Rigidbody>()&&
   !r.GetComponentInParent<Animator>()).ToArray();
  Debug.Log($"CORAL_PLANAR added={added} registered={atmosphere.questCorals.Length} total={visible.Length}");
 }
 internal static bool IsColony(MeshRenderer r){
  const string folder="Assets/UnderwaterArt/upated Models/Corals/";
  return r.name.StartsWith("Living coral |")||r.name.StartsWith("Scanned ")||
   (r.TryGetComponent<MeshFilter>(out var f)&&f.sharedMesh&&AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(folder,System.StringComparison.Ordinal))||
   PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(r.gameObject)?.StartsWith(folder,System.StringComparison.Ordinal)==true;
 }
 internal static bool Coral(LODGroup g)=>!ReefStableLod.IsGrass(g)&&(g.name.StartsWith("Scanned ")||g.GetLODs().SelectMany(l=>l.renderers).Where(r=>r).SelectMany(r=>r.sharedMaterials).Any(m=>m&&(m.name.ToLowerInvariant().Contains("coral")||m.name.ToLowerInvariant().Contains("brain")||m.name.ToLowerInvariant().Contains("acropora"))));
 public static void Apply(){var cache=new Dictionary<(Mesh,int),Mesh>();int count=0,improved=0;long saved=0;foreach(var group in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)){if(!group.enabled||!Coral(group))continue;var old=group.GetLODs();if(old.Length==0)continue;
  long full=Cost(old[0].renderers);var levels=(LOD[])old.Clone();
  if(full>=3000&&old.Length>=2){
   // A distant authored mesh can still be expensive. Replace a lower level
   // only when a derived version measurably reduces geometry. LOD0 is intact.
   for(int i=1;i<levels.Length;i++){int resolution=i==1?32:i==2?16:10;var candidates=Make(old[0].renderers,resolution,group,cache);long previous=Cost(old[i].renderers),next=Cost(candidates);
    if(next<previous*.7f&&previous-next>=500){levels[i]=new LOD(old[i].screenRelativeTransitionHeight,candidates);saved+=previous-next;improved++;}else foreach(var r in candidates)if(r)Object.DestroyImmediate(r.gameObject);
   }
   var used=new HashSet<Renderer>(levels.SelectMany(l=>l.renderers));foreach(var r in old.SelectMany(l=>l.renderers).Where(r=>r))if(!used.Contains(r))r.enabled=false;group.SetLODs(levels);group.RecalculateBounds();
  }
  var stable=group.GetComponent<ReefStableLod>();if(!stable)stable=group.gameObject.AddComponent<ReefStableLod>();stable.distanceDriven=false;stable.detailDistances=ReefStableLod.RecommendedDistances(group);ReefStableLod.ConfigureCoral(group);count++;
 }Debug.Log($"QUEST_CORAL_LODS groups={count} cheaperLowerLevels={improved} savedAllLevelTriangles={saved} originalNearMeshes=true");}
 static long Cost(Renderer[] renderers)=>renderers.Where(r=>r&&r.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly).Sum(r=>ReefLodAudit.Triangles(ReefLodAudit.MeshOf(r))); static Renderer[] Make(Renderer[] original,int resolution,LODGroup group,Dictionary<(Mesh,int),Mesh> cache){var result=new List<Renderer>();foreach(var renderer in original){var filter=renderer?renderer.GetComponent<MeshFilter>():null;if(!filter||!filter.sharedMesh)continue;var key=(filter.sharedMesh,resolution);if(!cache.TryGetValue(key,out var mesh)){mesh=CoralDistanceMesh.Create(key.Item1,resolution);cache.Add(key,mesh);}var child=new GameObject("Quest uniform coral detail "+resolution);child.transform.SetParent(renderer.transform,false);child.AddComponent<MeshFilter>().sharedMesh=mesh;var r=child.AddComponent<MeshRenderer>();r.sharedMaterials=renderer.sharedMaterials;r.shadowCastingMode=renderer.shadowCastingMode;r.receiveShadows=renderer.receiveShadows;r.lightProbeUsage=renderer.lightProbeUsage;r.reflectionProbeUsage=renderer.reflectionProbeUsage;result.Add(r);}return result.ToArray();}
 public static void MarkRigidBatching(){int count=0;foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){if(!r.enabled||!r.GetComponent<MeshFilter>()||r.GetComponentInParent<SeaLife>())continue;if(IsColony(r)||r.sharedMaterials.Any(m=>m&&m.IsKeywordEnabled("REEF_THIN_CORAL"))){GameObjectUtility.SetStaticEditorFlags(r.gameObject,GameObjectUtility.GetStaticEditorFlags(r.gameObject)&~StaticEditorFlags.BatchingStatic);continue;}if(r.sharedMaterials.Any(m=>!m||m.renderQueue>=3000||m.HasProperty("_Sway")&&Mathf.Abs(m.GetFloat("_Sway"))>.0001f||m.HasProperty("_Swim")&&Mathf.Abs(m.GetFloat("_Swim"))>.0001f))continue;GameObjectUtility.SetStaticEditorFlags(r.gameObject,GameObjectUtility.GetStaticEditorFlags(r.gameObject)|StaticEditorFlags.BatchingStatic);count++;}Debug.Log("QUEST_RIGID_BATCHING renderers="+count);}
}
}
