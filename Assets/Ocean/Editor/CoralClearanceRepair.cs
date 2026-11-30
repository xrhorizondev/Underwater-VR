using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace Underwater.Editor {
public static class CoralClearanceRepair {
 const string Scene="Assets/Scenes/Underwater_Realistic.unity",Folder="Assets/UnderwaterArt/CoralClearance";
 sealed class Surface {public MeshCollider collider;public Bounds bounds;}
 sealed class Colony {public Transform root;public MeshFilter mesh;public int[] indices;public Vector3[] points;public Bounds bounds;public Vector3 delta;public bool batch;}
 static List<Surface> surfaces;static List<Bounds> placed;
 static bool Support(string n)=>n=="Porous reef outcrop"||n=="Reef foundation stone"||n=="Grounded gap limestone"||n=="Eroded arch voussoir"||n.StartsWith("Rocks_")||n.StartsWith("Continuous seabed")||n.EndsWith("stitched sand")||n=="Broken hull plank"||n=="Exposed hull rib";
 static bool Conflict(Bounds a,Bounds b){a.Expand(new Vector3(.10f,.02f,.10f));b.Expand(new Vector3(.10f,.02f,.10f));return a.Intersects(b);}
 static Bounds BoundsOf(Vector3[] points){var b=new Bounds(points[0],Vector3.zero);foreach(var p in points)b.Encapsulate(p);return b;}
 static IEnumerable<MeshFilter> VisibleMeshes(Transform root){return root.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh&&(!f.GetComponentInParent<LODGroup>()||f.GetComponentInParent<LODGroup>().GetLODs()[0].renderers.Contains(f.GetComponent<Renderer>())));}
 static float Lift(Vector3[] points,Vector3 offset,Bounds bounds){bounds.center+=offset;var nearby=surfaces.Where(s=>s.bounds.max.x>=bounds.min.x&&s.bounds.min.x<=bounds.max.x&&s.bounds.max.z>=bounds.min.z&&s.bounds.min.z<=bounds.max.z).ToArray();float lift=float.NegativeInfinity;
  // Full vertices for simple models; a spatially distributed sample for scans.
  int step=Mathf.Max(1,points.Length/1600);
  for(int i=0;i<points.Length;i+=step){var p=points[i]+offset;foreach(var s in nearby){if(p.x<s.bounds.min.x||p.x>s.bounds.max.x||p.z<s.bounds.min.z||p.z>s.bounds.max.z)continue;
    if(s.collider.Raycast(new Ray(new Vector3(p.x,s.bounds.max.y+.2f,p.z),Vector3.down),out var hit,250)&&hit.normal.y>.2f)lift=Mathf.Max(lift,hit.point.y-p.y);
  }}return lift;
 }
 static bool Place(Colony c){for(int ring=0;ring<=24;ring++){int directions=ring==0?1:16;for(int j=0;j<directions;j++){float angle=j*Mathf.PI*2/directions;var offset=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(ring*.5f);if(ring==0)offset=Vector3.zero;
    var center=c.bounds.center+offset;if(Mathf.Abs(c.bounds.center.x)>2.8f&&Mathf.Abs(center.x-Mathf.Sin(center.z*.115f)*2)<2.7f)continue;
    var preliminary=c.bounds;preliminary.center+=offset;if(placed.Any(p=>Conflict(preliminary,p)))continue;
    float lift=Lift(c.points,offset,c.bounds);if(float.IsInfinity(lift)||Mathf.Abs(lift)>10f)continue;offset.y=lift-.012f;var bounds=c.bounds;bounds.center+=offset;
    if(placed.Any(p=>Conflict(bounds,p)))continue;c.delta=offset;placed.Add(bounds);return true;
  }}return false;}
 static int[][] Islands(Mesh mesh){var v=mesh.vertices;var parent=Enumerable.Range(0,v.Length).ToArray();Func<int,int> find=null;find=i=>{while(parent[i]!=i){parent[i]=parent[parent[i]];i=parent[i];}return i;};Action<int,int> join=(a,b)=>parent[find(a)]=find(b);var weld=new Dictionary<Vector3Int,int>();for(int i=0;i<v.Length;i++){var key=Vector3Int.RoundToInt(v[i]*100000);if(weld.TryGetValue(key,out int other))join(i,other);else weld[key]=i;}var tri=mesh.triangles;for(int i=0;i<tri.Length;i+=3){join(tri[i],tri[i+1]);join(tri[i],tri[i+2]);}return Enumerable.Range(0,v.Length).GroupBy(i=>find(i)).Where(g=>g.Count()>2).Select(g=>g.ToArray()).ToArray();}
 static Mesh Save(MeshFilter f,Vector3[] vertices){var copy=UnityEngine.Object.Instantiate(f.sharedMesh);copy.vertices=vertices;copy.RecalculateBounds();string path=Folder+"/"+f.name+"_"+AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(f.sharedMesh))+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old){EditorUtility.CopySerialized(copy,old);UnityEngine.Object.DestroyImmediate(copy);EditorUtility.SetDirty(old);copy=old;}else AssetDatabase.CreateAsset(copy,path);f.sharedMesh=copy;return copy;}
 public static void Run(){var scene=EditorSceneManager.OpenScene(Scene);Directory.CreateDirectory(Folder);AssetDatabase.Refresh();surfaces=new List<Surface>();placed=new List<Bounds>();var probes=new GameObject("Temporary coral surface probes");var meshes=UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None);
  foreach(var f in meshes){if(!f.sharedMesh||!Support(f.name)&&!f.transform.name.Contains("weathered reef bed"))continue;var go=new GameObject(f.name);go.transform.SetParent(probes.transform);go.transform.SetPositionAndRotation(f.transform.position,f.transform.rotation);go.transform.localScale=f.transform.lossyScale;var collider=go.AddComponent<MeshCollider>();collider.sharedMesh=f.sharedMesh;surfaces.Add(new Surface{collider=collider,bounds=f.GetComponent<Renderer>().bounds});}Physics.SyncTransforms();
  var colonies=new List<Colony>();foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
   if(!t.name.StartsWith("Living coral |")&&!t.name.StartsWith("Scanned "))continue;
   var points=VisibleMeshes(t).SelectMany(f=>f.sharedMesh.vertices.Select(v=>f.transform.TransformPoint(v))).ToArray();if(points.Length==0)continue;colonies.Add(new Colony{root=t,points=points,bounds=BoundsOf(points)});
  }
  foreach(var f in meshes.Where(f=>f.name.StartsWith("Coral_")&&f.sharedMesh))foreach(var indices in Islands(f.sharedMesh)){var v=f.sharedMesh.vertices;var points=indices.Select(i=>f.transform.TransformPoint(v[i])).ToArray();colonies.Add(new Colony{root=f.transform,mesh=f,indices=indices,points=points,bounds=BoundsOf(points),batch=true});}
  int moved=0,failed=0,processed=0;var changes=new List<string>();
  // Preserve the largest colonies, and move smaller neighbours around them.
  foreach(var c in colonies.OrderByDescending(c=>c.bounds.size.sqrMagnitude)){
   if(processed++%50==0)Debug.Log("CORAL_CLEARANCE_PROGRESS "+processed+"/"+colonies.Count);
   if(!Place(c)){failed++;placed.Add(c.bounds);changes.Add("UNRESOLVED "+c.root.name+" at "+c.bounds.center);continue;}
   if(c.delta.sqrMagnitude>.0004f){moved++;changes.Add(c.root.name+" delta="+c.delta);}
   if(!c.batch){c.root.position+=c.delta;PrefabUtility.RecordPrefabInstancePropertyModifications(c.root);}
  }
  foreach(var group in colonies.Where(c=>c.batch).GroupBy(c=>c.mesh)){
   var f=group.Key;var v=f.sharedMesh.vertices;foreach(var c in group){var delta=f.transform.InverseTransformVector(c.delta);foreach(int i in c.indices)v[i]+=delta;}Save(f,v);
   var low=f.transform.parent.GetComponentsInChildren<MeshFilter>().FirstOrDefault(m=>m.name.StartsWith("CoralLow_"));
   if(low){var lv=low.sharedMesh.vertices;foreach(var island in Islands(low.sharedMesh)){var center=Vector3.zero;foreach(int i in island)center+=low.transform.TransformPoint(lv[i]);center/=island.Length;var owner=group.OrderBy(c=>(c.bounds.center-center).sqrMagnitude).First();var delta=low.transform.InverseTransformVector(owner.delta);foreach(int i in island)lv[i]+=delta;}Save(low,lv);}
   var lod=f.GetComponentInParent<LODGroup>();if(lod)lod.RecalculateBounds();
  }
  UnityEngine.Object.DestroyImmediate(probes);Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Directory.CreateDirectory("Renders/CoralClearance");File.WriteAllLines("Renders/CoralClearance/Changes.txt",changes);File.WriteAllText("Renders/CoralClearance/Summary.txt",$"Colonies checked: {colonies.Count}\nAdjusted: {moved}\nUnresolved: {failed}\nSpacing uses conservative bounds with 10cm padding. Rock clearance uses visual mesh raycasts with 12mm attachment overlap. Scans sampled up to 1600 vertices.\n");ReefCollisionValidation.Run();Debug.Log($"CORAL_CLEARANCE_COMPLETE checked={colonies.Count} moved={moved} unresolved={failed}");if(failed>0)throw new Exception("Coral clearance requires review: "+failed);
 }
}
}
