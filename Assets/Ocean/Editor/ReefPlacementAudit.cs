using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
public static class ReefPlacementAudit {
 public static void CaptureHands(){SwimmerBackdropRevision.ReviewHands();Debug.Log("TROPICAL_GLOVE_CAPTURE_VALIDATED");}
 const string Scene="Assets/Scenes/Underwater_Realistic.unity";
 static bool Rock(string n)=>n=="Porous reef outcrop"||n=="Reef foundation stone"||n=="Grounded gap limestone"||n.StartsWith("Rocks_");
 static bool Sand(string n)=>n.StartsWith("Continuous seabed")||n.EndsWith("stitched sand");
 static bool Coral(string n)=>n.StartsWith("Living coral |")||n.StartsWith("Coral_")||n.StartsWith("Scanned ");
 static bool Plant(string n)=>n=="Seagrass patch"||n=="Batched gap seagrass"||n.StartsWith("Plants_");
 static string PathOf(Transform t){string p=t.name;while(t.parent){t=t.parent;p=t.name+"/"+p;}return p;}
 sealed class Surface {public MeshCollider collider;public Transform owner;public bool sand;public Bounds bounds;}
 static List<Surface> surfaces;
 static List<Surface> nearby;
 static float Gap(Vector3 p,Transform owner,bool sandOnly){
  float top=float.NegativeInfinity;
  foreach(var s in nearby){if(s.owner==owner||s.owner.IsChildOf(owner)||sandOnly&&!s.sand)continue;
   if(p.x<s.bounds.min.x||p.x>s.bounds.max.x||p.z<s.bounds.min.z||p.z>s.bounds.max.z)continue;
   float start=s.sand?s.bounds.max.y+.1f:Mathf.Min(p.y+.15f,s.bounds.max.y+.1f);
   if(s.collider.Raycast(new Ray(new Vector3(p.x,start,p.z),Vector3.down),out var h,250)&&h.normal.y>.15f)top=Mathf.Max(top,h.point.y);
  }return float.IsNegativeInfinity(top)?float.PositiveInfinity:p.y-top;
 }
 public static void Run(){
  var scene=EditorSceneManager.OpenScene(Scene);Directory.CreateDirectory("Renders/PlacementAudit");
  var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Ocean/Resources/TropicalDiveGlove.shader");
  if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Tropical glove shader failed");
  if(!AssetDatabase.LoadAssetAtPath<Material>("Assets/Ocean/Resources/TropicalDiveGlove.mat"))AssetDatabase.CreateAsset(new Material(shader){name="Tropical Dive Glove"},"Assets/Ocean/Resources/TropicalDiveGlove.mat");
  var meshes=UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None);
  var probes=new GameObject("Placement audit temporary visual surfaces");surfaces=new List<Surface>();
  foreach(var f in meshes){if(!f.sharedMesh)continue;var n=f.name;
   if(!Rock(n)&&!Sand(n)&&n!="Eroded arch voussoir"&&n!="Broken hull plank"&&n!="Exposed hull rib"&&!PathOf(f.transform).Contains("weathered reef bed"))continue;
   var go=new GameObject(n);go.transform.SetParent(probes.transform);go.transform.SetPositionAndRotation(f.transform.position,f.transform.rotation);go.transform.localScale=f.transform.lossyScale;
   var c=go.AddComponent<MeshCollider>();c.sharedMesh=f.sharedMesh;
   surfaces.Add(new Surface{collider=c,owner=f.transform,sand=Sand(n),bounds=f.GetComponent<Renderer>().bounds});
  }Physics.SyncTransforms();
  var report=new StringBuilder("path,part,vertices,gap_m,status\n");int checkedParts=0,floating=0,moved=0;
  // Recover triangle-connected islands, welding UV seam duplicates. This also
  // inspects individual disconnected pieces in combined scenery meshes.
  foreach(var f in meshes.OrderBy(f=>Rock(f.name)?0:1)){
   if(!f.sharedMesh||f.name=="Distance geometry"||f.name.StartsWith("CoralLow_"))continue;
   Transform root=f.transform;for(var t=f.transform;t;t=t.parent)if(t.name.StartsWith("Scanned ")){root=t;break;}
   if(!Rock(f.name)&&!Coral(root.name)&&!Plant(f.name))continue;
   var lod=f.GetComponentInParent<LODGroup>();if(lod&&lod.GetLODs().Length>0&&!lod.GetLODs()[0].renderers.Contains(f.GetComponent<Renderer>()))continue;
   var bounds=f.GetComponent<Renderer>().bounds;
   nearby=surfaces.Where(s=>s.bounds.max.x>=bounds.min.x&&s.bounds.min.x<=bounds.max.x&&s.bounds.max.z>=bounds.min.z&&s.bounds.min.z<=bounds.max.z).ToList();
   var v=f.sharedMesh.vertices;var parent=Enumerable.Range(0,v.Length).ToArray();
   Func<int,int> find=null;find=i=>{while(parent[i]!=i){parent[i]=parent[parent[i]];i=parent[i];}return i;};
   Action<int,int> join=(a,b)=>parent[find(a)]=find(b);
   var weld=new Dictionary<Vector3Int,int>();for(int i=0;i<v.Length;i++){var key=Vector3Int.RoundToInt(v[i]*100000);if(weld.TryGetValue(key,out int other))join(i,other);else weld[key]=i;}
   var tri=f.sharedMesh.triangles;for(int i=0;i<tri.Length;i+=3){join(tri[i],tri[i+1]);join(tri[i],tri[i+2]);}
   bool batch=f.name.StartsWith("Rocks_")||f.name.StartsWith("Plants_")||f.name.StartsWith("Coral_")||f.name=="Batched gap seagrass";
   IEnumerable<int>[] groups=batch?Enumerable.Range(0,v.Length).GroupBy(i=>find(i)).Where(g=>g.Count()>2).Cast<IEnumerable<int>>().ToArray():new IEnumerable<int>[]{Enumerable.Range(0,v.Length)};
   float wholeGap=float.PositiveInfinity;var rows=new List<(int part,int count,float gap)>();int part=0;
   int bladesMoved=0;
   foreach(var group in groups){float gap=float.PositiveInfinity;foreach(int i in group){var p=f.transform.TransformPoint(v[i]);gap=Mathf.Min(gap,Gap(p,root,false));}
    if(batch&&Plant(f.name)&&gap>.04f&&gap<2){var delta=f.transform.InverseTransformVector(Vector3.down*(gap+.025f));foreach(int i in group)v[i]+=delta;gap=-.025f;bladesMoved++;}
    rows.Add((part++,group.Count(),gap));wholeGap=Mathf.Min(wholeGap,gap);
   }
   if(bladesMoved>0){const string folder="Assets/UnderwaterArt/PlacementRepair";Directory.CreateDirectory(folder);AssetDatabase.Refresh();var mesh=UnityEngine.Object.Instantiate(f.sharedMesh);mesh.name=f.sharedMesh.name+" grounded";mesh.vertices=v;mesh.RecalculateBounds();
    string path=folder+"/"+AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(f.sharedMesh))+".asset";
    var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing){EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);mesh=existing;EditorUtility.SetDirty(mesh);}else AssetDatabase.CreateAsset(mesh,path);
    f.sharedMesh=mesh;PrefabUtility.RecordPrefabInstancePropertyModifications(f);if(lod)lod.RecalculateBounds();moved+=bladesMoved;
   }
   float shift=0;
   if(!batch&&wholeGap>.04f&&wholeGap<2){shift=wholeGap+.025f;root.position-=Vector3.up*shift;PrefabUtility.RecordPrefabInstancePropertyModifications(root);moved++;
    foreach(var s in surfaces.Where(s=>s.owner==root||s.owner.IsChildOf(root))){s.collider.transform.position-=Vector3.up*shift;s.bounds.center-=Vector3.up*shift;}Physics.SyncTransforms();
   }
   foreach(var row in rows){float gap=row.gap-shift;string status=float.IsInfinity(gap)?"NO_SUPPORT":gap>.04f?"FLOATING":gap<-.25f?"INTERSECTS_SUBSTRATE":"CONTACT";if(status=="FLOATING"||status=="NO_SUPPORT")floating++;checkedParts++;report.AppendLine($"\"{PathOf(root)}\",{row.part},{row.count},{gap},{status}");}
   if(checkedParts%100==0)Debug.Log("PLACEMENT_PROGRESS pieces="+checkedParts);
  }
  UnityEngine.Object.DestroyImmediate(probes);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
  File.WriteAllText("Renders/PlacementAudit/Contacts.csv",report.ToString());
  File.WriteAllText("Renders/PlacementAudit/Summary.txt",$"Scenery objects / individual batched pieces checked: {checkedParts}\nFloating objects / grass blades lowered in this pass: {moved}\nPieces requiring further review: {floating}\nTolerance: 0.04m. Standalone coral colonies checked as a whole; batches checked per connected island. Arches preserved.\n");
  ReefCollisionValidation.Run();Debug.Log($"PLACEMENT_AUDIT_COMPLETE checked={checkedParts} moved={moved} review={floating}");
 }
 public static void Inventory(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  Directory.CreateDirectory("Renders/PlacementAudit");var s=new StringBuilder("path,mesh,vertices,minY,maxY,active\n");
  foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
   if(!f.sharedMesh)continue;string path=f.name;for(var t=f.transform.parent;t;t=t.parent)path=t.name+"/"+path;
   var r=f.GetComponent<Renderer>();if(!r)continue;
   s.AppendLine($"\"{path.Replace("\"","'")}\",\"{AssetDatabase.GetAssetPath(f.sharedMesh)}\",{f.sharedMesh.vertexCount},{r.bounds.min.y},{r.bounds.max.y},{f.gameObject.activeInHierarchy}");
  }
  File.WriteAllText("Renders/PlacementAudit/Inventory.csv",s.ToString());Debug.Log("PLACEMENT_INVENTORY_COMPLETE");
 }
}
}
