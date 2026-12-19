using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
namespace Underwater.Editor {
internal static class QuestShadowBudget {
 public static void Apply(){
  var farMeshes=new Dictionary<Mesh,Mesh>();int farCount=0;
  foreach(var group in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)){
   if(!group.enabled)continue;
   if(!group.name.StartsWith("Scanned "))continue;var levels=group.GetLODs();if(levels.Length!=3)continue;var distant=new List<Renderer>();
   foreach(var renderer in levels[2].renderers){var f=renderer?renderer.GetComponent<MeshFilter>():null;if(!f||!f.sharedMesh)continue;
    if(!renderer.enabled||renderer.forceRenderingOff)continue;
    if(!farMeshes.TryGetValue(f.sharedMesh,out var mesh)){mesh=CoralDistanceMesh.Create(f.sharedMesh,10);farMeshes.Add(f.sharedMesh,mesh);}
    var child=new GameObject("Quest far coral silhouette");child.transform.SetParent(f.transform,false);child.AddComponent<MeshFilter>().sharedMesh=mesh;var r=child.AddComponent<MeshRenderer>();r.sharedMaterials=renderer.sharedMaterials;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=true;r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;distant.Add(r);
   }if(distant.Count>0){float farHeight=Mathf.Min(.005f,levels[levels.Length-1].screenRelativeTransitionHeight*.5f);group.SetLODs(levels.Concat(new[]{new LOD(farHeight,distant.ToArray())}).ToArray());group.RecalculateBounds();farCount++;}
  }
  var proxyMeshes=new Dictionary<Mesh,Mesh>();int count=0;long before=0,after=0;
  foreach(var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){
   if(!renderer.enabled||renderer.forceRenderingOff)continue;
   if(renderer.shadowCastingMode!=ShadowCastingMode.On)continue;var f=renderer.GetComponent<MeshFilter>();if(!f||!f.sharedMesh)continue;
   var source=f.sharedMesh;if(!proxyMeshes.TryGetValue(source,out var mesh)){mesh=source.GetIndexCount(0)>768?CoralDistanceMesh.Create(source,8):source;proxyMeshes.Add(source,mesh);}
   var child=new GameObject("Quest shadow silhouette");child.layer=renderer.gameObject.layer;child.transform.SetParent(renderer.transform,false);child.AddComponent<MeshFilter>().sharedMesh=mesh;
   var proxy=child.AddComponent<MeshRenderer>();proxy.sharedMaterials=renderer.sharedMaterials;proxy.shadowCastingMode=ShadowCastingMode.ShadowsOnly;proxy.receiveShadows=false;proxy.lightProbeUsage=LightProbeUsage.Off;proxy.reflectionProbeUsage=ReflectionProbeUsage.Off;
   renderer.shadowCastingMode=ShadowCastingMode.Off;
   var group=renderer.GetComponentInParent<LODGroup>();if(group){var levels=group.GetLODs();for(int i=0;i<levels.Length;i++)if(levels[i].renderers.Contains(renderer))levels[i].renderers=levels[i].renderers.Concat(new Renderer[]{proxy}).ToArray();group.SetLODs(levels);}
   before+=(long)source.GetIndexCount(0)/3;after+=(long)mesh.GetIndexCount(0)/3;count++;
  }
  int animals=0;foreach(var renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)){
   if(!(renderer is MeshRenderer)&&!(renderer is SkinnedMeshRenderer))continue;
   var life=renderer.GetComponentInParent<SeaLife>();string kind=life?life.kind.ToLowerInvariant():"";
   bool animal=renderer.GetComponentInParent<FishAgent>()||renderer.GetComponentInParent<FishBodyMotion>()||renderer.GetComponentInParent<MarineSwimmer>()||kind.Contains("turtle")||kind.Contains("shark")||kind.Contains("lionfish")||kind.Contains("grouper");
   if(!animal||renderer.sharedMaterials.Any(m=>!m||m.renderQueue>=3000))continue;
   // Keep the actual renderer so animated skinning and per-fish material
   // property blocks also deform the shadow correctly.
   renderer.shadowCastingMode=ShadowCastingMode.On;renderer.receiveShadows=true;animals++;
  }
  Debug.Log($"QUEST_SHADOW_BUDGET proxies={count} shadowTrianglesAllLODsBefore={before} after={after} farCoralGroups={farCount} animalCasters={animals}");
 }
}
}
