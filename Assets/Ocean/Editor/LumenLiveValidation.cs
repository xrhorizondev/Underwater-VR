using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
[InitializeOnLoad]
public static class LumenLiveValidation {
 const string Key="LumenLiveValidation";static double began;static ReefFishFollower fish;static Vector3 viewer;static float travel;static int samples,lastFrame=-1;static Camera camera;
 static LumenLiveValidation(){EditorApplication.playModeStateChanged+=State;}
 public static void Run(){EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
 static void State(PlayModeStateChange state){if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){began=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;}}
 static void Tick(){try{
  if(EditorApplication.timeSinceStartup-began<3)return;
  if(Time.frameCount==lastFrame)return;lastFrame=Time.frameCount;
  if(!fish){fish=UnityEngine.Object.FindFirstObjectByType<ReefFishFollower>();if(!fish)throw new Exception("Missing authored Lumen");fish.enabled=false;viewer=fish.transform.position+Vector3.forward*2.2f;}
  float dt=Mathf.Min(Time.deltaTime,.05f);if(dt<=0)return;
  float elapsed=(float)(EditorApplication.timeSinceStartup-began)-3;
  if(elapsed<8||elapsed>22)viewer+=Vector3.forward*.5f*dt;
  var before=fish.transform.position;fish.Step(dt,viewer,Vector3.forward,viewer);travel+=Vector3.Distance(before,fish.transform.position);samples++;
  if(!fish.GetComponent<ReefSphereBody>().Clear(fish.transform.position))throw new Exception("Authored Lumen overlapped scenery");
  if(elapsed<32)return;
  if(travel<2||samples<100)throw new Exception("Authored companion did not swim");
  camera=new GameObject("Lumen review camera").AddComponent<Camera>();camera.CopyFrom(Camera.main);camera.enabled=false;camera.transform.position=fish.transform.position+new Vector3(2,.6f,2);camera.transform.LookAt(fish.transform.position);
  var rt=new RenderTexture(960,720,24);var previous=RenderTexture.active;camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(960,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,960,720),0,0);image.Apply();Directory.CreateDirectory("Renders/LumenValidation");File.WriteAllBytes("Renders/LumenValidation/PlayMode.png",image.EncodeToPNG());camera.targetTexture=null;RenderTexture.active=previous;UnityEngine.Object.Destroy(image);UnityEngine.Object.Destroy(rt);
  Debug.Log("LUMEN_LIVE_VALIDATED seconds="+elapsed+" samples="+samples+" travel="+travel+" authoredScene=true desktopPlayMode=true");Finish(0);
 }catch(Exception e){Debug.LogException(e);Finish(1);}}
 static void Finish(int code){EditorApplication.update-=Tick;SessionState.SetBool(Key,false);EditorApplication.Exit(code);}
}
}
