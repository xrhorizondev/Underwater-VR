using System.Collections.Generic;
using UnityEngine;
namespace Underwater.Editor {
internal static class FishDistanceMesh {
 public static Mesh Create(Mesh source,int resolution,bool protectEyes=true){var vertices=source.vertices;var sourceColors=source.colors;var sourceWeights=source.boneWeights;bool skinned=sourceWeights.Length==vertices.Length;var representatives=new List<int>();var colorSums=new List<Color>();var uv=source.uv;var tags=source.uv2;var normals=source.normals;var bins=new Dictionary<(Vector3Int,int,int,int),int>();var positions=new List<Vector3>();var texcoords=new List<Vector2>();var eyeTags=new List<Vector2>();var normalSums=new List<Vector3>();var counts=new List<int>();var remap=new int[vertices.Length];float cell=source.bounds.size.magnitude/resolution;
  for(int i=0;i<vertices.Length;i++){bool eye=protectEyes&&tags.Length==vertices.Length&&tags[i].x>.5f;var tex=uv.Length==vertices.Length?uv[i]:Vector2.zero;var key=(Vector3Int.FloorToInt((vertices[i]-source.bounds.min)/cell),Mathf.FloorToInt(tex.x*8),Mathf.FloorToInt(tex.y*8),skinned?sourceWeights[i].boneIndex0:-1);int id;if(eye||!bins.TryGetValue(key,out id)){id=positions.Count;representatives.Add(i);colorSums.Add(Color.clear);if(!eye)bins.Add(key,id);positions.Add(Vector3.zero);texcoords.Add(Vector2.zero);eyeTags.Add(Vector2.zero);normalSums.Add(Vector3.zero);counts.Add(0);}remap[i]=id;eyeTags[id]+=tags.Length==vertices.Length?tags[i]:Vector2.zero;colorSums[id]+=sourceColors.Length==vertices.Length?sourceColors[i]:Color.white;positions[id]+=vertices[i];texcoords[id]+=tex;normalSums[id]+=normals.Length==vertices.Length?normals[i]:Vector3.up;counts[id]++;}
  for(int i=0;i<positions.Count;i++){positions[i]/=counts[i];eyeTags[i]/=counts[i];colorSums[i]/=counts[i];texcoords[i]/=counts[i];normalSums[i]=normalSums[i].normalized;}
  var submeshes=new List<int[]>();for(int sub=0;sub<source.subMeshCount;sub++){var faces=new List<int>();var unique=new HashSet<(int,int,int)>();var surfaceFaces=new HashSet<(Vector3,Vector3,Vector3)>();var sourceFaces=source.GetTriangles(sub);for(int i=0;i<sourceFaces.Length;i+=3){int a=remap[sourceFaces[i]],b=remap[sourceFaces[i+1]],c=remap[sourceFaces[i+2]];if(a==b||b==c||a==c||!unique.Add((a,b,c)))continue;
   // UV seam vertices retain distinct attributes but can collapse to identical
   // positions. Index-only deduplication misses these coplanar scenery faces.
   if(!protectEyes&&!skinned&&source.blendShapeCount==0){var p=new[]{positions[a],positions[b],positions[c]};if(Vector3.Cross(p[1]-p[0],p[2]-p[0]).sqrMagnitude<1e-16f)continue;System.Array.Sort(p,(x,y)=>x.x!=y.x?x.x.CompareTo(y.x):x.y!=y.y?x.y.CompareTo(y.y):x.z.CompareTo(y.z));if(!surfaceFaces.Add((p[0],p[1],p[2])))continue;}
   faces.Add(a);faces.Add(b);faces.Add(c);}submeshes.Add(faces.ToArray());}
  var result=new Mesh{name=source.name+" Quest distance "+resolution,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};result.SetVertices(positions);result.SetUVs(0,texcoords);result.SetUVs(1,eyeTags);result.SetNormals(normalSums);result.SetColors(colorSums);if(skinned){var weights=new BoneWeight[representatives.Count];for(int i=0;i<weights.Length;i++)weights[i]=sourceWeights[representatives[i]];result.boneWeights=weights;result.bindposes=source.bindposes;}
  // Preserve authored auxiliary UV streams (comb-row coordinates use UV3).
  for(int channel=2;channel<8;channel++){var input=new List<Vector4>();source.GetUVs(channel,input);if(input.Count!=vertices.Length)continue;var output=new Vector4[positions.Count];for(int i=0;i<vertices.Length;i++)output[remap[i]]+=input[i]/counts[remap[i]];result.SetUVs(channel,new List<Vector4>(output));}
  for(int shape=0;shape<source.blendShapeCount;shape++)for(int frame=0;frame<source.GetBlendShapeFrameCount(shape);frame++){var dv=new Vector3[vertices.Length];var dn=new Vector3[vertices.Length];var dt=new Vector3[vertices.Length];source.GetBlendShapeFrameVertices(shape,frame,dv,dn,dt);var v=new Vector3[positions.Count];var n=new Vector3[v.Length];var t=new Vector3[v.Length];for(int i=0;i<vertices.Length;i++){int id=remap[i];v[id]+=dv[i]/counts[id];n[id]+=dn[i]/counts[id];t[id]+=dt[i]/counts[id];}result.AddBlendShapeFrame(source.GetBlendShapeName(shape),source.GetBlendShapeFrameWeight(shape,frame),v,n,t);}result.subMeshCount=submeshes.Count;for(int sub=0;sub<submeshes.Count;sub++)result.SetTriangles(submeshes[sub],sub);result.RecalculateTangents();result.bounds=source.bounds;return result;
 }
 public static void Install(){
  FeaturedCreatureFullDetail.Apply();
  var renderers=UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
  var counts=new Dictionary<Mesh,int>();foreach(var r in renderers){if(!r.enabled||!r.gameObject.activeInHierarchy||!r.GetComponentInParent<SeaLife>())continue;var m=ReefLodAudit.MeshOf(r);if(m)counts[m]=counts.TryGetValue(m,out var n)?n+1:1;}
  var cache=new Dictionary<Mesh,(Mesh,Mesh)>();int kept=0,skipped=0;long before=0,after=0;
  foreach(var r in renderers){
   if(!r.enabled||!r.gameObject.activeInHierarchy||r.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly||r.GetComponentInParent<LODGroup>()||r.GetComponent<ReefFishDetail>())continue;
   var life=r.GetComponentInParent<SeaLife>();if(!life||FeaturedCreatureFullDetail.Required(r.transform)||life.kind=="Octopus"||life.kind=="Coral"||life.kind=="Fire coral"||life.kind=="Ray tail"||life.kind=="Anemone")continue;
   var full=ReefLodAudit.MeshOf(r);if(!full)continue;long triangles=ReefLodAudit.Triangles(full);bool school=counts.TryGetValue(full,out int instances)&&instances>=16&&triangles*instances>=60000;
   if(triangles<8000&&!school||triangles<2000){skipped++;continue;}
   if(System.Array.Exists(r.sharedMaterials,m=>!m||!ReefLodReview.SupportsFade(m.shader))){skipped++;continue;}
   if(!cache.TryGetValue(full,out var pair)){bool eyes=r.GetComponent<FishAgent>();pair=(Create(full,48,eyes),Create(full,24,eyes));cache.Add(full,pair);}
   long far=ReefLodAudit.Triangles(pair.Item2),mid=ReefLodAudit.Triangles(pair.Item1);
   if(far>triangles*.65f||mid>=triangles||triangles-far<1000){skipped++;continue;}
   var detail=r.gameObject.AddComponent<ReefFishDetail>();detail.full=full;detail.medium=pair.Item1;detail.distant=pair.Item2;
   float size=Mathf.Max(r.bounds.size.x,Mathf.Max(r.bounds.size.y,r.bounds.size.z));detail.closeDistance=Mathf.Clamp(6+size*2,7,18);detail.ConfigureRenderers();kept++;before+=triangles;after+=far;
  }
  Debug.Log($"QUEST_SELECTIVE_ANIMAL_LODS retained={kept} singleMesh={skipped} fullTriangles={before} farTriangles={after} originalNearMeshes=true");
 }
}
}
