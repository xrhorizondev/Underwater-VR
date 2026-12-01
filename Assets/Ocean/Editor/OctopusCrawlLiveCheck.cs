using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
[InitializeOnLoad]public static class OctopusCrawlLiveCheck {
 const string Key="OctopusCrawlLiveCheck",Output="Renders/OctopusCrawlLive/";static OctopusTravel travel;static OctopusCrawlMotion crawl;static SeaLife actor;static Camera camera;static float began,nextCapture;static int frame,peakParticles;static bool touched,paused;static float pausedPhase;static double pauseAt,wallStart;
 static OctopusCrawlLiveCheck(){EditorApplication.playModeStateChanged+=State;}
 public static void Run(){Directory.CreateDirectory(Output);SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");EditorApplication.isPlaying=true;}
 public static void VerifyAll(){OctopusCrawlIntegration.Validate();Run();}
 static void State(PlayModeStateChange state){if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){wallStart=EditorApplication.timeSinceStartup;EditorApplication.update+=Check;}}
 static void Check(){try{
  if(EditorApplication.timeSinceStartup-wallStart>90)throw new Exception("Octopus live check timeout");
  if(!actor){if(!Diver.Instance)return;typeof(Diver).GetField("menu",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(Diver.Instance,false);actor=UnityEngine.Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None).Single(a=>a.kind=="Octopus");travel=actor.GetComponent<OctopusTravel>();travel.Initialize();crawl=actor.GetComponent<OctopusCrawlMotion>();began=nextCapture=Time.time;
   camera=new GameObject("Temporary octopus review camera").AddComponent<Camera>();camera.CopyFrom(Camera.main);camera.enabled=true;camera.depth=Camera.main.depth+1;camera.fieldOfView=45;var skin=actor.transform.Find("Prepared animated model").GetComponentInChildren<SkinnedMeshRenderer>();var points=OctopusRepairValidation.Points(skin);var b=new Bounds(points[0],Vector3.zero);foreach(var p in points)b.Encapsulate(p);camera.transform.position=b.center+new Vector3(3.8f,2.8f,3.8f);camera.transform.LookAt(b.center);return;}
  if(paused){if(EditorApplication.timeSinceStartup-pauseAt<.6)return;if(Mathf.Abs(crawl.Phase-pausedPhase)>.00001f)throw new Exception("Crawl ignored menu pause");
   if(travel.Travelled<.4f||peakParticles<1||crawl.MaxPlantSlip>.002f)throw new Exception("Live movement/ink/plant failure");
   File.WriteAllText(Output+"Validation.txt","Actual Update travel="+travel.Travelled+" m.\nPlanted tip slip="+crawl.MaxPlantSlip+" m.\nBlue ink peak particles="+peakParticles+"; dissipated after lifetime.\nMenu pause passed.\nFrames="+frame+"\n");Finish(0);return;}
  float elapsed=Time.time-began;
  if(elapsed>=4&&!touched){touched=true;actor.GetComponent<ReefEncounter>().Step(.001f,actor.transform.position+Vector3.right,.01f);}
  var ink=actor.GetComponentInChildren<ParticleSystem>();if(ink)peakParticles=Mathf.Max(peakParticles,ink.particleCount);
  if(Time.time>=nextCapture&&frame<100){nextCapture=Time.time+.12f;ReefCorrectionAudit.Capture(camera,Output+"Frame_"+(frame++).ToString("000")+".png");}
  if(elapsed<11)return;if(!ink||ink.particleCount!=0)throw new Exception("Ink did not dissipate");paused=true;pausedPhase=crawl.Phase;pauseAt=EditorApplication.timeSinceStartup;typeof(Diver).GetField("menu",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(Diver.Instance,true);
 }catch(Exception e){Debug.LogException(e);Finish(1);}}
 static void Finish(int code){EditorApplication.update-=Check;SessionState.SetBool(Key,false);Debug.Log("OCTOPUS_LIVE_CHECK_EXIT "+code);EditorApplication.Exit(code);}
}
}
