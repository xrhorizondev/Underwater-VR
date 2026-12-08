using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
// Read-only scene inventory. Run in an isolated project for build-derived geometry.
public static class ReefLodAudit {
 public static long Triangles(Mesh mesh){long n=0;if(mesh)for(int i=0;i<mesh.subMeshCount;i++)n+=(long)mesh.GetIndexCount(i)/3;return n;}
 public static Mesh MeshOf(Renderer r){if(r is SkinnedMeshRenderer s)return s.sharedMesh;var f=r.GetComponent<MeshFilter>();return f?f.sharedMesh:null;}
 static string Csv(string s)=>"\""+(s??"").Replace("\"","\"\"")+"\"";
 public static void Run(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  Inventory("Authored");
  QuestReefBuild.OptimizeScene();Inventory("Quest");
 }
 public static void Inventory(string label){
  Directory.CreateDirectory("Renders/LodReview");var text=new StringBuilder("path,creature,mesh,triangles,vertices,submeshes,materials,shader,skinned,lodLevels,enabled,active\n");
  int creatures=0,renderers=0,groups=0;long triangles=0;foreach(var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)){
   var mesh=MeshOf(r);if(!mesh)continue;var life=r.GetComponentInParent<SeaLife>();var group=r.GetComponentInParent<LODGroup>();
   string path=r.name;for(var t=r.transform.parent;t;t=t.parent)path=t.name+"/"+path;
   long count=Triangles(mesh);text.AppendLine(string.Join(",",Csv(path),Csv(life?life.kind:""),Csv(mesh.name),count,mesh.vertexCount,mesh.subMeshCount,r.sharedMaterials.Length,Csv(string.Join(";",r.sharedMaterials.Select(m=>m&&m.shader?m.shader.name:"missing"))),r is SkinnedMeshRenderer,group?group.lodCount:0,r.enabled,r.gameObject.activeInHierarchy));renderers++;triangles+=count;if(life)creatures++;
  }
  groups=UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Length;File.WriteAllText("Renders/LodReview/"+label+"-meshes.csv",text.ToString());
  Debug.Log($"LOD_INVENTORY {label} renderers={renderers} creatureRenderers={creatures} groups={groups} allLevelTriangles={triangles}");
 }
}
}
