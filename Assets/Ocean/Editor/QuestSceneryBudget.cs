using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Underwater.Editor {
// Derived build meshes only; authored near meshes, colliders and occluders remain.
internal static class QuestSceneryBudget {
 static bool Candidate(string name)=>name=="Rock arch_v004"||name.StartsWith("Porous reef")||name.StartsWith("Grounded gap limestone")||name=="Reef foundation stone"||name.StartsWith("Rocks_")||name.StartsWith("Coral_")||name.StartsWith("CoralLow_")||name.StartsWith("Photogrammetry | weathered reef bed");
 public static void Apply(){
  var cache=new Dictionary<Mesh,(Mesh medium,Mesh far)>();int count=0;long original=0,distant=0;
  foreach(var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){
   if(!renderer.enabled||renderer.shadowCastingMode==ShadowCastingMode.ShadowsOnly||renderer.GetComponentInParent<SeaLife>()||renderer.GetComponentInParent<LODGroup>()||!Candidate(renderer.name))continue;
   bool rock=renderer.name=="Grounded gap limestone"||renderer.name=="Reef foundation stone"||renderer.name=="Rock arch_v004"||renderer.name.StartsWith("Rocks_");
   var filter=renderer.GetComponent<MeshFilter>();if(!filter||!filter.sharedMesh||filter.sharedMesh.subMeshCount!=1||filter.sharedMesh.GetIndexCount(0)<(rock?600:1200))continue;var full=filter.sharedMesh;
   if(!cache.TryGetValue(full,out var pair)){bool small=full.GetIndexCount(0)<1200;
    pair=(FishDistanceMesh.Create(full,small?12:32,false),FishDistanceMesh.Create(full,small?6:16,false));cache[full]=pair;}
   if(rock && (pair.far.GetIndexCount(0)==0 || pair.medium.GetIndexCount(0)>=full.GetIndexCount(0) || pair.far.GetIndexCount(0)>=pair.medium.GetIndexCount(0)))continue;
   if(pair.far.GetIndexCount(0)>=full.GetIndexCount(0)*.85f)continue;
   var group=renderer.gameObject.AddComponent<LODGroup>();var levels=new LOD[3];levels[0]=new LOD(.15f,new[]{renderer});
   for(int i=1;i<3;i++){var child=new GameObject("Quest scenery detail "+i);child.layer=renderer.gameObject.layer;child.transform.SetParent(renderer.transform,false);child.AddComponent<MeshFilter>().sharedMesh=i==1?pair.medium:pair.far;var r=child.AddComponent<MeshRenderer>();r.sharedMaterials=renderer.sharedMaterials;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=renderer.receiveShadows;r.lightProbeUsage=renderer.lightProbeUsage;r.reflectionProbeUsage=renderer.reflectionProbeUsage;levels[i]=new LOD(i==1?.05f:.005f,new[]{r});}
   group.SetLODs(levels);group.RecalculateBounds();var stable=group.gameObject.AddComponent<ReefStableLod>();stable.boundedScenery=true;bool bed=renderer.name.StartsWith("Photogrammetry");bool coral=renderer.name.StartsWith("Coral");stable.detailDistances=bed?new Vector3(24,48,140):coral?new Vector3(20,40,100):new Vector3(16,36,120);original+=(long)full.GetIndexCount(0)/3;distant+=(long)pair.far.GetIndexCount(0)/3;count++;
  }
  Debug.Log("QUEST_SCENERY_BUDGET renderers="+count+" fullTriangles="+original+" farTriangles="+distant+" authoredNearMeshesAndCollidersPreserved=true");
 }
}
}
