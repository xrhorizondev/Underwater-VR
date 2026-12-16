using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Underwater.Editor {
public static class ReefCoralReplacement {
 const string ScenePath="Assets/Scenes/Underwater_Realistic.unity";
 static bool Legacy(Transform t)=>t.name.StartsWith("Living coral |") || t.name.StartsWith("Scanned ");
 static Bounds BoundsOf(IEnumerable<Vector3> points){var a=points.ToArray();var b=new Bounds(a[0],Vector3.zero);foreach(var p in a)b.Encapsulate(p);return b;}
 static Bounds VisualBounds(GameObject go){return BoundsOf(go.GetComponentsInChildren<Renderer>(true).SelectMany(r=>Enumerable.Range(0,8).Select(i=>r.bounds.center+Vector3.Scale(r.bounds.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)))));}
 public static void Run(){
  var scene=EditorSceneManager.OpenScene(ScenePath);
  var prefabs=Enumerable.Range(1,10).Select(i=>AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/UnderwaterArt/upated Models/Corals/Coral {i}/Corals_{i}.fbx")).ToArray();
  if(prefabs.Any(p=>!p))throw new Exception("Missing user coral model");
  var targets=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(Legacy).Where(t=>!t.GetComponentsInParent<Transform>(true).Any(p=>p!=t&&Legacy(p))).ToArray();
  var batches=UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(f=>f.name.StartsWith("Coral_")&&f.sharedMesh).ToArray();
  var random=new System.Random(15122028);int total=0;var counts=new int[10];var changed=new List<string>();
  void Replace(Transform owner,IEnumerable<Bounds> colonies){
   if(owner.Find("User coral replacements"))throw new Exception("Already replaced: "+owner.name);
   var existing=owner.GetComponentsInChildren<Renderer>(true);
   foreach(var lod in owner.GetComponentsInChildren<LODGroup>(true)){lod.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(lod);}
   foreach(var r in existing){r.enabled=false;r.forceRenderingOff=true;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
   var root=new GameObject("User coral replacements");root.transform.SetParent(owner,false);
   foreach(var bounds in colonies){
    int model=(total+random.Next(10))%10;
    var go=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[model],scene);go.transform.SetParent(root.transform,false);
    go.transform.localRotation=ReefCoralOrientation.RotationFor(model+1,(float)random.NextDouble()*360);
    var actual=VisualBounds(go);float oldSize=Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z);
    go.transform.localScale*=oldSize/Mathf.Max(actual.size.x,actual.size.y,actual.size.z);
    actual=VisualBounds(go);
    go.transform.position+=new Vector3(bounds.center.x,bounds.min.y-.015f,bounds.center.z)-new Vector3(actual.center.x,actual.min.y,actual.center.z);
    go.name=$"User coral {model+1:00} - {total+1:0000}";
    foreach(var r in go.GetComponentsInChildren<Renderer>()){r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
    var detail=go.AddComponent<LODGroup>();detail.SetLODs(new[]{new LOD(.012f,go.GetComponentsInChildren<Renderer>())});detail.RecalculateBounds();
    var fitted=VisualBounds(go);
    if(Mathf.Abs(fitted.min.y-(bounds.min.y-.015f))>.01f || float.IsNaN(fitted.size.x))throw new Exception("Replacement fit failed");
    counts[model]++;total++;
   }
   changed.Add(owner.name);
  }
  foreach(var target in targets)Replace(target,new[]{VisualBounds(target.gameObject)});
  var islandMethod=typeof(CoralAttachmentRepair).GetMethod("Islands",BindingFlags.NonPublic|BindingFlags.Static);
  foreach(var batch in batches){
   var vertices=batch.sharedMesh.vertices;
   var islands=(int[][])islandMethod.Invoke(null,new object[]{batch.sharedMesh});
   var groups=islands.Select(ids=>BoundsOf(ids.Select(i=>batch.transform.TransformPoint(vertices[i])))).ToList();
   // Rejoin disconnected plate layers/fan branches belonging to the same colony.
   bool merged=true;while(merged){merged=false;for(int i=0;i<groups.Count&&!merged;i++)for(int j=i+1;j<groups.Count;j++){
    var padded=groups[i];padded.Expand(.07f);
    if(!padded.Intersects(groups[j]))continue;
    var b=groups[i];b.Encapsulate(groups[j]);groups[i]=b;groups.RemoveAt(j);merged=true;break;
   }}
   Replace(batch.transform.parent,groups);
  }
  if(total==0||counts.Any(c=>c==0))throw new Exception("Incomplete replacement coverage");
  var remaining=UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(r=>r.enabled&&!r.forceRenderingOff&&(r.name.StartsWith("Coral_")||r.name.StartsWith("CoralLow_")||r.GetComponentsInParent<Transform>(true).Any(Legacy))&& !AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(r.gameObject)).StartsWith("Assets/UnderwaterArt/upated Models/Corals/")).ToArray();
  if(remaining.Length>0)throw new Exception("Old coral renderers still visible: "+remaining.Length);
  if(!EditorSceneManager.SaveScene(scene))throw new Exception("Scene save failed");
  Directory.CreateDirectory("Renders/CoralReplacement");
  File.WriteAllText("Renders/CoralReplacement/report.json",JsonUtility.ToJson(new Report{replacements=total,individualRoots=targets.Length,batchedRoots=batches.Length,modelCounts=counts},true));
  Debug.Log($"CORAL_REPLACEMENT PASSED: {total} user corals; {targets.Length} individual roots; {batches.Length} legacy batches; no visible legacy coral renderers.");
 }
 [Serializable] class Report{public int replacements,individualRoots,batchedRoots;public int[] modelCounts;}
}
}
