using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
namespace Underwater.Editor {
public static class ReefCompanionSceneryFix {
 const string Scene="Assets/Scenes/Underwater_Realistic.unity",Output="Renders/CompanionSceneryFix/";
 public static void Companion(){
  Directory.CreateDirectory(Output);var report=new StringBuilder();
  foreach(float dt in new[]{1f/30,1f/72,.08f}){
   EditorSceneManager.OpenScene(Scene);var viewer=new Vector3(1000,-20,1000);var fish=new GameObject("Companion comfort regression");fish.transform.position=viewer-Vector3.forward*2.2f;var body=fish.AddComponent<ReefSphereBody>();body.radius=.2f;var follower=fish.AddComponent<ReefFishFollower>();float closest=100,maxStep=0,maxTurn=0;
   void Phase(string name,float seconds,Vector3 forward,bool moving){float minimum=100;for(float t=0;t<seconds;t+=dt){if(moving)viewer+=forward*.65f*dt;var before=fish.transform.position;var heading=fish.transform.forward;follower.Step(dt,viewer,forward);float step=Vector3.Distance(before,fish.transform.position);float turn=Vector3.Angle(heading,fish.transform.forward)/dt;maxStep=Mathf.Max(maxStep,step);maxTurn=Mathf.Max(maxTurn,turn);minimum=Mathf.Min(minimum,Vector3.Distance(viewer,fish.transform.position));if(step>1.5f*dt+.00015f||turn>40.2f||!body.Clear(fish.transform.position))throw new Exception("Companion motion jumped or collided: phase="+name+" step="+step+" turn="+turn+" clear="+body.Clear(fish.transform.position));}closest=Mathf.Min(closest,minimum);report.AppendLine("hz="+1/dt+" phase="+name+" minimumViewerDistance="+minimum);}
   try{
    Phase("swim",18,Vector3.forward,true);if(Vector3.Dot(fish.transform.position-viewer,Vector3.forward)>-1)throw new Exception("Companion failed to trail");
    Phase("stop",30,Vector3.forward,false);if(Vector3.Dot(fish.transform.position-viewer,Vector3.forward)<1.3f||Vector3.Dot(fish.transform.forward,(viewer-fish.transform.position).normalized)<.95f)throw new Exception("Companion failed front hover/facing");
    Phase("look-right",20,Vector3.right,false);if(Vector3.Dot(fish.transform.position-viewer,Vector3.right)<1.3f)throw new Exception("Companion failed camera-direction hover: "+(fish.transform.position-viewer));
    Phase("resume",18,Vector3.right,true);if(Vector3.Dot(fish.transform.position-viewer,Vector3.right)>-1)throw new Exception("Companion failed to resume trailing");
    if(closest<1)throw new Exception("Companion violated comfort distance: "+closest);
    viewer+=Vector3.forward*64;var p=fish.transform.position;follower.Step(dt,viewer,Vector3.back);if(Vector3.Distance(p,fish.transform.position)>1.5f*dt+.00015f)throw new Exception("Companion snapped after teleport");
    report.AppendLine("PASS hz="+1/dt+" minimum="+closest+" maxStep="+maxStep+" maxTurn="+maxTurn+" trailing/frontHover/facing/resume/teleport=passed");
   }finally{UnityEngine.Object.DestroyImmediate(fish);File.WriteAllText(Output+"Companion.txt",report.ToString());}
  }Debug.Log("COMPANION_COMFORT_VALIDATED\n"+report);
 }
 public static void Run(){
  Companion();var scene=EditorSceneManager.OpenScene(Scene);var report=new StringBuilder();
  var colliders=UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Include,FindObjectsSortMode.None).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));
  var sand=UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(f=>f.name=="East stitched sand"||f.name=="East stitched sand (1)").OrderBy(f=>f.name).ToArray();
  int removed=0;if(sand.Length==2){var a=sand[0];var b=sand[1];if(a.sharedMesh!=b.sharedMesh||a.transform.localToWorldMatrix!=b.transform.localToWorldMatrix||!a.GetComponent<Renderer>().sharedMaterials.SequenceEqual(b.GetComponent<Renderer>().sharedMaterials)||b.GetComponentsInChildren<Collider>(true).Length>0||b.transform.childCount>0)throw new Exception("Duplicate sand no longer matches safe removal criteria");UnityEngine.Object.DestroyImmediate(b.gameObject);removed++;}
  report.AppendLine("Duplicate seabed objects removed="+removed);
  long before=DuplicateFaces();ReefClarityAudit.OptimizeGeometry(true);long after=DuplicateFaces();
  foreach(var entry in colliders)if(!entry.Key||EditorJsonUtility.ToJson(entry.Key)!=entry.Value)throw new Exception("Geometry cleanup changed a collider");
  report.AppendLine("Source opaque reef duplicate non-degenerate faces before="+before+" after="+after+" collidersPreserved="+colliders.Count);if(after!=0)throw new Exception("Source duplicate reef faces remain: "+after);
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();ReefCollisionValidation.Run();QuestReefBuild.GloveTravelCheck();
  EditorSceneManager.OpenScene(Scene);QuestReefBuild.OptimizeScene();long quest=DuplicateFaces();report.AppendLine("Quest opaque reef duplicate non-degenerate faces="+quest);if(quest!=0)throw new Exception("Quest simplification reintroduced duplicate faces: "+quest);
  foreach(var name in new[]{"Underwater/Quest Reef","Underwater/Reef Surface","Underwater/Instanced Marine"})if(ShaderUtil.ShaderHasError(Shader.Find(name)))throw new Exception("Shader errors: "+name);
  var camera=Camera.main;camera.useOcclusionCulling=false;camera.fieldOfView=90;camera.aspect=1.4f;QualitySettings.antiAliasing=4;
  foreach(int zone in new[]{0,3,5,6,7}){camera.transform.position=OceanWorld.Centers[zone]+Vector3.up*1.6f;camera.transform.rotation=Quaternion.identity;UnityEngine.Object.FindFirstObjectByType<ReefAtmosphere>()?.Apply(camera);ReefCorrectionAudit.Capture(camera,Output+"Habitat_"+zone+".png");}
  File.WriteAllText(Output+"Geometry.txt",report.ToString());Debug.Log("COMPANION_SCENERY_FIX_VALIDATED\n"+report);
 }
 static long DuplicateFaces(){long total=0;var meshes=UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(f=>f.sharedMesh&&f.GetComponent<Renderer>()&&!f.GetComponentInParent<SeaLife>()&&!f.GetComponentInParent<SquidSwimmer>()&&f.GetComponent<Renderer>().shadowCastingMode!=ShadowCastingMode.ShadowsOnly&&f.GetComponent<Renderer>().sharedMaterials.Any(m=>m&&(m.shader.name=="Underwater/Reef Surface"||m.shader.name=="Underwater/Quest Reef"))).Select(f=>f.sharedMesh).Distinct();foreach(var mesh in meshes){var v=mesh.vertices;for(int sub=0;sub<mesh.subMeshCount;sub++){var seen=new HashSet<(Vector3,Vector3,Vector3)>();var tri=mesh.GetTriangles(sub);for(int i=0;i<tri.Length;i+=3){var p=new[]{v[tri[i]],v[tri[i+1]],v[tri[i+2]]};if(Vector3.Cross(p[1]-p[0],p[2]-p[0]).sqrMagnitude<1e-16f)continue;Array.Sort(p,(a,b)=>a.x!=b.x?a.x.CompareTo(b.x):a.y!=b.y?a.y.CompareTo(b.y):a.z.CompareTo(b.z));if(!seen.Add((p[0],p[1],p[2])))total++;}}}return total;}
}
}
