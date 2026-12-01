using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
[InitializeOnLoad]public static class OctopusCrawlPreview {
 const string Key="Underwater.OctopusPreview";
 static OctopusCrawlPreview(){EditorApplication.playModeStateChanged+=state=>{
  if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false))EditorApplication.update+=Show;
  if(state==PlayModeStateChange.ExitingPlayMode&&Selection.activeGameObject&&Selection.activeGameObject.GetComponentInParent<OctopusTravel>()){Selection.objects=Array.Empty<UnityEngine.Object>();ActiveEditorTracker.sharedTracker.ForceRebuild();}
 };}
 [MenuItem("Underwater/Octopus/Preview grounded crawl")]
 public static void Preview(){
  if(EditorApplication.isPlaying)return;
  AssetDatabase.Refresh();AssetDatabase.ImportAsset("Assets/UnderwaterArt/OctopusCrawl/OctopusCrawl.fbx",ImportAssetOptions.ForceUpdate);
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;
 }
 static void Show(){
  if(!Diver.Instance)return;EditorApplication.update-=Show;SessionState.SetBool(Key,false);
  typeof(Diver).GetField("menu",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(Diver.Instance,false);
  var actor=UnityEngine.Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None).Single(a=>a.kind=="Octopus");actor.GetComponent<OctopusTravel>().Initialize();var skin=actor.transform.Find("Prepared animated model").GetComponentInChildren<SkinnedMeshRenderer>();var points=OctopusRepairValidation.Points(skin);var bounds=new Bounds(points[0],Vector3.zero);foreach(var p in points)bounds.Encapsulate(p);
  var camera=new GameObject("Temporary grounded octopus preview").AddComponent<Camera>();camera.CopyFrom(Camera.main);camera.stereoTargetEye=StereoTargetEyeMask.None;camera.ResetProjectionMatrix();camera.ResetWorldToCameraMatrix();camera.depth=Camera.main.depth+1;camera.enabled=true;camera.fieldOfView=50;camera.transform.position=bounds.center+new Vector3(4,2.7f,4);camera.transform.LookAt(bounds.center);Selection.objects=Array.Empty<UnityEngine.Object>();Debug.Log("OCTOPUS_PREVIEW bounds="+bounds+" camera="+camera.transform.position);
  var gameView=Type.GetType("UnityEditor.GameView,UnityEditor");if(gameView!=null)EditorWindow.GetWindow(gameView).Focus();
 }
}
}
