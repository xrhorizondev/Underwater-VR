using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace Underwater.Editor {
public static class WholeProjectFollowup {
 const string Scene="Assets/Scenes/Underwater_Realistic.unity",Output="Renders/WholeProjectAudit/";
 public static void Run(){Directory.CreateDirectory(Output);Stern();WaterAndSpawn();Shaders();Touch();Companion();}
 static void Touch(){EditorSceneManager.OpenScene(Scene);var report=new List<string>();var source=UnityEngine.Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None).First(x=>x.grabbable);
  foreach(bool remote in new[]{true,false}){var go=UnityEngine.Object.Instantiate(source.gameObject,remote?new Vector3(900,2,0):source.transform.position+Vector3.up*3,source.transform.rotation);var body=go.GetComponent<ReefSphereBody>();var touch=go.GetComponent<FishTouchBody>();var ground=go.GetComponent<ReefAnimalClearance>();var start=go.transform.position;bool clear=body.Clear(start);bool support=ground.RequiredHeight(start,go.transform.rotation,out float height);touch.Touch(start-Vector3.right*.05f,1);for(int i=0;i<72;i++)touch.StepContact(1f/72);report.Add("remote="+remote+" startClear="+clear+" hasSeabedSupport="+support+" moved="+Vector3.Distance(start,go.transform.position));UnityEngine.Object.DestroyImmediate(go);}
  File.WriteAllLines(Output+"TouchFollowup.txt",report);Debug.Log("TOUCH_FOLLOWUP "+string.Join("; ",report));
 }
 static void Companion(){var report=new List<string>();foreach(float dt in new[]{1f/30,1f/72}){EditorSceneManager.OpenScene(Scene);var viewer=new Vector3(1000,-20,1000);var fish=new GameObject("Independent companion probe");fish.transform.position=viewer-Vector3.forward*2.2f;fish.AddComponent<ReefSphereBody>().radius=.2f;var follower=fish.AddComponent<ReefFishFollower>();
   void Phase(string name,float seconds,Vector3 forward,bool moving){float min=100;Vector3 at=Vector3.zero,viewerAt=Vector3.zero;for(float t=0;t<seconds;t+=dt){if(moving)viewer+=forward*.65f*dt;follower.Step(dt,viewer,forward);float gap=Vector3.Distance(viewer,fish.transform.position);if(gap<min){min=gap;at=fish.transform.position;viewerAt=viewer;}}report.Add("hz="+1/dt+" phase="+name+" minViewerDistance="+min+" fish="+at+" viewer="+viewerAt);}
   Phase("swim",18,Vector3.forward,true);Phase("stop",30,Vector3.forward,false);Phase("look-right",20,Vector3.right,false);Phase("resume",18,Vector3.right,true);UnityEngine.Object.DestroyImmediate(fish);
  }File.WriteAllLines(Output+"CompanionFollowup.txt",report);foreach(var line in report)Debug.Log("COMPANION_FOLLOWUP "+line);
 }
 static void Stern(){EditorSceneManager.OpenScene(Scene);Physics.SyncTransforms();var report=new List<string>();var wreck=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).First(t=>t.name=="Coral colonized timber wreck"&&Mathf.Abs(t.position.z-64)<10);int best=0;
  for(float height=2.5f;height<=5;height+=.25f){int clear=0;for(int i=0;i<25;i++){var head=wreck.TransformPoint(new Vector3(0,height,Mathf.Lerp(-5.5f,7.5f,i/24f)));var hits=Physics.OverlapCapsule(head-Vector3.up*.3f,head-Vector3.up*1.25f,.31f,DiverCollisionMotor.DiverSolidMask,QueryTriggerInteraction.Ignore);if(hits.Length==0)clear++;else report.Add("height="+height+" sample="+i+" head="+head+" blockedBy="+string.Join(" | ",hits.Select(c=>PathOf(c.transform)+" [layer="+c.gameObject.layer+"]")));}best=Mathf.Max(best,clear);report.Add("HEIGHT_SUMMARY "+height+" clear="+clear+"/25");}
  report.Insert(0,"Wreck world position="+wreck.position+" bestClearSamples="+best+"/25");File.WriteAllLines(Output+"WreckRoute.txt",report);Debug.Log("INDEPENDENT_WRECK_ROUTE best="+best+"/25");
 }
 static void WaterAndSpawn(){var report=new List<string>();var diver=UnityEngine.Object.FindFirstObjectByType<Diver>();var motor=diver.GetComponent<DiverCollisionMotor>();motor.Initialize();var head=diver.transform.Find("Head");var feet=diver.transform.position;var eye=head.position;var controller=diver.GetComponent<CharacterController>();int passed=0;
  foreach(float height in new[]{.15f,1.1f,1.6f,2.1f})foreach(float yaw in new[]{0f,60f,120f,180f,240f,300f}){controller.enabled=false;diver.transform.SetPositionAndRotation(feet,Quaternion.identity);head.localPosition=new Vector3(1.2f,height,-.8f);head.localRotation=Quaternion.Euler(0,yaw,0);controller.enabled=true;motor.Initialize();bool placed=motor.TryPlaceStartingHead(eye);bool faced=motor.FaceHeading(Vector3.forward);motor.TrackHead();if(!placed||!faced||Vector3.Distance(head.position,eye)>.001f||Vector3.Dot(head.forward,Vector3.forward)<.999f)report.Add("FAIL spawn height="+height+" yaw="+yaw);else passed++;}
  report.Add("Tracked origin poses passed="+passed+"/24");
  EditorSceneManager.OpenScene(Scene);motor=UnityEngine.Object.FindFirstObjectByType<DiverCollisionMotor>();motor.Initialize();head=Camera.main.transform;motor.Move(Vector3.up*100);report.Add((head.position.y<=6.5001f?"PASS":"FAIL")+" swim ceiling headY="+head.position.y);head.localPosition+=Vector3.up*3;motor.TrackHead();report.Add((head.position.y<=6.5001f?"PASS":"FAIL")+" tracked ceiling headY="+head.position.y);var before=motor.transform.position;bool accepted=motor.TryTeleport(new Vector3(0,10,0));report.Add((!accepted&&motor.transform.position==before?"PASS":"FAIL")+" above-water teleport rejected");
  File.WriteAllLines(Output+"WaterAndSpawn.txt",report);Debug.Log("WATER_SPAWN_AUDIT "+string.Join("; ",report));
 }
 static void Shaders(){EditorSceneManager.OpenScene(Scene);var report=new List<string>();int errors=0;var shaders=AssetDatabase.FindAssets("t:Shader",new[]{"Assets"}).Select(g=>AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(g))).Where(s=>s).ToArray();foreach(var s in shaders){if(ShaderUtil.ShaderHasError(s)){errors++;report.Add("FAIL shader="+s.name);}}report.Insert(0,"Project shader assets="+shaders.Length+" shader import errors="+errors);File.WriteAllLines(Output+"Shaders.txt",report);Debug.Log("ALL_SHADER_AUDIT shaders="+shaders.Length+" errors="+errors);}
 static string PathOf(Transform t)=>t.parent?PathOf(t.parent)+"/"+t.name:t.name;
}
}
