using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Underwater.Editor {
public static class ReefCoralSevenReplacement {
 public static void Run(){
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  const string oldPath="Assets/UnderwaterArt/upated Models/Corals/Coral 7/Corals_7.fbx";
  const string newPath="Assets/UnderwaterArt/upated Models/Corals/Coral 7/Corel_new.fbx";
  var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(newPath);
  if(!prefab)throw new Exception("Missing Corel_new replacement model");
  var targets=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)
   .Where(t=>PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)&&PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)==oldPath).ToArray();
  int count=0;
  foreach(var t in targets){
   if(t.Find("Coral 7 new visual"))throw new Exception("Coral 7 already replaced");
   var oldRenderers=t.GetComponentsInChildren<Renderer>(true);
   var bounds=BoundsOf(oldRenderers);
   Vector3 position=t.localPosition,scale=t.localScale;Quaternion rotation=t.localRotation;
   var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);go.name="Coral 7 new visual";go.transform.SetParent(t,false);
   var renderers=go.GetComponentsInChildren<Renderer>(true);
   var actual=BoundsOf(renderers);
   float size=Mathf.Max(actual.size.x,Mathf.Max(actual.size.y,actual.size.z));
   if(size<.00001f)throw new Exception("Empty replacement coral geometry");
   go.transform.localScale*=Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z))/size;
   actual=BoundsOf(renderers);
   go.transform.position+=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)-new Vector3(actual.center.x,actual.min.y,actual.center.z);
   foreach(var lod in t.GetComponentsInChildren<LODGroup>(true)){lod.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(lod);}
   foreach(var r in oldRenderers){r.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
   foreach(var r in renderers){r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
   PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);PrefabUtility.RecordPrefabInstancePropertyModifications(go);
   var detail=go.AddComponent<LODGroup>();detail.SetLODs(new[]{new LOD(.012f,renderers)});detail.RecalculateBounds();
   var fitted=BoundsOf(renderers);
   if(t.localPosition!=position||t.localScale!=scale||Quaternion.Angle(t.localRotation,rotation)>.001f||Mathf.Abs(fitted.min.y-bounds.min.y)>.01f||Vector2.Distance(new Vector2(fitted.center.x,fitted.center.z),new Vector2(bounds.center.x,bounds.center.z))>.01f)
    throw new Exception("Coral replacement placement changed");
   if(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go)!=newPath)throw new Exception("New coral lost its prefab connection");
   count++;
  }
  if(count==0)throw new Exception("No Coral 7 instances found");
  if(targets.Any(t=>t.GetComponentsInChildren<Renderer>(true).Any(r=>r.enabled&&PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(r.gameObject)==oldPath)))
   throw new Exception("Old Coral 7 renderers remain visible");
  if(!EditorSceneManager.SaveScene(scene))throw new Exception("Scene save failed");
  Directory.CreateDirectory("Renders/CoralSeven");
  File.WriteAllText("Renders/CoralSeven/report.json","{\"passed\":true,\"replacements\":"+count+",\"model\":\"Corel_new.fbx\"}");
  Debug.Log("CORAL_SEVEN PASSED: "+count+" Corel_new connected visuals; original anchors, world bases and sizes preserved; no visible old Coral 7");
 }
 static Bounds BoundsOf(Renderer[] renderers){
  if(renderers.Length==0)throw new Exception("Coral has no renderers");
  var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);return bounds;
 }
 public static void ValidateSaved(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  const string oldPath="Assets/UnderwaterArt/upated Models/Corals/Coral 7/Corals_7.fbx",newPath="Assets/UnderwaterArt/upated Models/Corals/Coral 7/Corel_new.fbx";
  var all=UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None);
  if(all.Any(r=>r.enabled&&PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(r.gameObject)==oldPath))throw new Exception("Saved scene still shows old Coral 7");
  var instances=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)
   .Where(t=>PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)&&PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)==newPath).ToArray();
  if(instances.Length!=129)throw new Exception("Saved replacement count changed: "+instances.Length);
  var specimen=instances.OrderBy(t=>t.position.sqrMagnitude).First();var renderers=specimen.GetComponentsInChildren<Renderer>(true);var bounds=BoundsOf(renderers);
  foreach(var r in renderers)r.gameObject.layer=31;
  var camera=new GameObject("Coral specimen camera").AddComponent<Camera>();camera.cullingMask=1<<31;camera.nearClipPlane=.005f;camera.farClipPlane=30;camera.fieldOfView=40;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.07f,.1f,.13f);
  camera.transform.position=bounds.center+new Vector3(1,.7f,-1).normalized*bounds.size.magnitude*2;camera.transform.LookAt(bounds.center);
  RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=Color.gray;
  var light=new GameObject("Coral specimen light").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.5f;light.transform.rotation=Quaternion.Euler(45,-30,0);
  var target=new RenderTexture(640,640,24);RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
  var before=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(640,640,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,640,640),0,0);image.Apply();
  Directory.CreateDirectory("Renders/CoralSeven");File.WriteAllBytes("Renders/CoralSeven/NewCoral.png",image.EncodeToPNG());
  RenderTexture.active=before;UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(target);
  Debug.Log("CORAL_SEVEN_SAVED PASSED: 129 connected new models; zero enabled old renderers; specimen rendered");
 }
}
}
