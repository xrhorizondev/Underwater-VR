using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Underwater.Editor {
// One-time saved-scene authoring; no runtime spawner or editor window.
public static class ReefCoralLayout {
 const string ScenePath = "Assets/Scenes/Underwater_Realistic.unity";
 public static void Run() {
  var scene = EditorSceneManager.OpenScene(ScenePath);
  // Keep the earlier rock-edge gardens; this pass adds a separate sand layer.
  var old = GameObject.Find("Authored sand coral gardens");
  if (old) UnityEngine.Object.DestroyImmediate(old);
  var surfaces = UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)
   .Where(m => m.name.StartsWith("Continuous seabed") && m.sharedMesh).ToArray();
  if (surfaces.Length != 8) throw new Exception("Expected eight authored seabeds.");
  var obstacles = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
   .Where(r => r.enabled && r.gameObject.activeInHierarchy && !(r is ParticleSystemRenderer)
    && r is MeshRenderer && !r.name.StartsWith("Continuous seabed")
    && r.bounds.size.y > .12f
    && r.bounds.size.x < 35 && r.bounds.size.z < 35).Select(r => r.bounds).ToList();
  var prefabs = Enumerable.Range(1,10).Select(i => AssetDatabase.LoadAssetAtPath<GameObject>(
   $"Assets/UnderwaterArt/upated Models/Corals/Coral {i}/Corals_{i}.fbx")).ToArray();
  if (prefabs.Any(p => !p)) throw new Exception("Missing imported coral model.");
  var root = new GameObject("Authored sand coral gardens");
  var scratch = EditorSceneManager.NewPreviewScene();
  var proxies = new List<MeshCollider>();
  var rng = new System.Random(15122027);
  float Next(float a,float b) => a+(float)rng.NextDouble()*(b-a);
  var counts = new int[10]; int total=0, gardens=0;
  try {
   foreach(var surface in surfaces) {
    var proxy = new GameObject("Ground query");
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(proxy,scratch);
    proxy.transform.SetPositionAndRotation(surface.transform.position,surface.transform.rotation);
    proxy.transform.localScale=surface.transform.lossyScale;
    proxy.AddComponent<MeshCollider>().sharedMesh=surface.sharedMesh;
    proxies.Add(proxy.GetComponent<MeshCollider>());
   }
   Physics.SyncTransforms();
   // Offset colonies along both sides of the route, leaving the central channel open.
   foreach(int habitat in new[]{0,1,2,7}) for(int patch=0;patch<12;patch++) {
    float z=habitat*32+Next(-11,15);
    float x=(patch%2==0?-1:1)*(patch%3==0?Next(5.8f,9):Next(18,29))+Mathf.Sin(z*.115f)*2;
    var group=new GameObject($"Sand coral garden {habitat+1}.{patch+1}");
    group.transform.SetParent(root.transform); int accepted=0;
    int dominant=(habitat*3+patch)%10;
    int targetCount=rng.Next(5,10);
    for(int attempt=0;attempt<220 && accepted<targetCount;attempt++) {
     float angle=Next(0,Mathf.PI*2), radius=Mathf.Sqrt(Next(0,1))*Next(1.6f,3.6f);
     var point=new Vector3(x+Mathf.Cos(angle)*radius,30,z+Mathf.Sin(angle)*radius*.65f);
     if(Mathf.Abs(point.x-Mathf.Sin(point.z*.115f)*2)<4.5f)continue;
     RaycastHit ground=default; bool found=false; float distance=200;
     foreach(var proxy in proxies) if(proxy.Raycast(new Ray(point,Vector3.down),out var hit,distance)) {ground=hit;distance=hit.distance;found=true;}
     if(!found || Vector3.Angle(ground.normal,Vector3.up)>32)continue;
     int model=accepted%3==0?dominant:(dominant+accepted*3)%10;
     var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[model],scene);
     instance.transform.SetParent(group.transform,false);
     var yaw=Next(0,360);
     if(ReefCoralOrientation.HasOriginal(model+1))instance.transform.localRotation=ReefCoralOrientation.RotationFor(model+1,0);
     else instance.transform.rotation=Quaternion.FromToRotation(Vector3.up,Vector3.Slerp(Vector3.up,ground.normal,.65f))*ReefCoralOrientation.RotationFor(model+1,yaw);
     var renderers=instance.GetComponentsInChildren<Renderer>();
     if(renderers.Length==0)throw new Exception("Coral has no renderer.");
     Bounds BoundsNow(){var b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);return b;}
     var bounds=BoundsNow();
     // Normalize actual visible dimensions: imported pivots and model units differ.
     float width=Next(.45f,1.05f)*(accepted==0?1.3f:1);
     instance.transform.localScale*=width/Mathf.Max(bounds.size.x,bounds.size.z);
     bounds=BoundsNow();
     instance.transform.position+=ground.point-new Vector3(bounds.center.x,bounds.min.y+.015f,bounds.center.z);
     bounds=BoundsNow(); var clearance=bounds;clearance.Expand(.10f);
     bool supported=true;
     foreach(var delta in new[]{new Vector2(-.35f,-.35f),new Vector2(-.35f,.35f),new Vector2(.35f,-.35f),new Vector2(.35f,.35f)}) {
      var corner=ground.point+new Vector3(delta.x*bounds.size.x,1,delta.y*bounds.size.z);
      if(!ground.collider.Raycast(new Ray(corner,Vector3.down),out var edge,2) || Mathf.Abs(edge.point.y-ground.point.y)>.25f) supported=false;
     }
     if(!supported || obstacles.Any(b=>b.Intersects(clearance))) {UnityEngine.Object.DestroyImmediate(instance);continue;}
     instance.name=$"Coral {model+1:00} - {accepted+1:00}";
     obstacles.Add(bounds);counts[model]++;accepted++;total++;
    }
    if(accepted==0)UnityEngine.Object.DestroyImmediate(group);else gardens++;
   }
  } finally {EditorSceneManager.ClosePreviewScene(scratch);}
  if(total<50 || counts.Any(c=>c==0))throw new Exception("Insufficient coral coverage: "+total);
  if(!EditorSceneManager.SaveScene(scene))throw new Exception("Scene save failed.");
  Directory.CreateDirectory("Renders/CoralLayout");
  File.WriteAllText("Renders/CoralLayout/report.json",JsonUtility.ToJson(new Report{total=total,gardens=gardens,modelCounts=counts},true));
  var camera=Camera.main;
  if(camera) {
   camera.stereoTargetEye=StereoTargetEyeMask.None;
   camera.farClipPlane=65;
   for(int i=0;i<2;i++) {
    var garden=root.transform.GetChild(i*4);var renderers=garden.GetComponentsInChildren<Renderer>();
    var b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);
    camera.transform.position=b.center+new Vector3(1,4,-5);
    camera.transform.LookAt(b.center);
    var target=new RenderTexture(1280,720,24);
    RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
    var before=RenderTexture.active;RenderTexture.active=target;
    var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();
    File.WriteAllBytes($"Renders/CoralLayout/Garden{i}.png",image.EncodeToPNG());
    RenderTexture.active=before;UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(target);
   }
  }
  Debug.Log($"CORAL_LAYOUT PASSED: {total} corals, {gardens} gardens, all ten models; scene saved.");
 }
 [Serializable] class Report {public int total,gardens;public int[] modelCounts;}
}
}
