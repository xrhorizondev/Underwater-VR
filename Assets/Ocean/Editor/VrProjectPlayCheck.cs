using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Underwater.Editor {
[InitializeOnLoad]
public static class VrProjectPlayCheck {
 const string Key="VrProjectPlayCheck";static double started,next;static int zone,frames;static string failure;static bool configured;
 static CurledMorayEncounter eel;static Quaternion[] idle;static Vector3 eelRoot;static float idleMotion;
 static VrProjectPlayCheck(){EditorApplication.update+=Tick;}
 public static void Run(){SessionState.SetInt(Key,1);EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");EditorApplication.EnterPlaymode();}
 static void Log(string condition,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)failure=condition;}
 static void Tick(){
  int phase=SessionState.GetInt(Key,0);if(phase==0)return;
  if(phase>=2&&!EditorApplication.isPlayingOrWillChangePlaymode){SessionState.SetInt(Key,0);Application.logMessageReceived-=Log;EditorApplication.Exit(phase==2?0:1);return;}
  if(!EditorApplication.isPlaying||Time.timeSinceLevelLoad<2)return;
  try{
   var diver=Diver.Instance;if(!diver||!diver.Head)return;
   if(!configured){
    configured=true;Application.logMessageReceived+=Log;typeof(Diver).GetField("menu",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(diver,false);started=EditorApplication.timeSinceStartup;next=started+5;
    eel=Object.FindFirstObjectByType<CurledMorayEncounter>();eel.Initialize();idle=eel.skin.bones.Select(b=>b.localRotation).ToArray();eelRoot=eel.transform.position;
   }
   frames++;if(failure!=null)throw new Exception("Runtime error: "+failure);
   var guard=diver.Head.GetComponent<ReefHeadClearance>();if(!guard||guard.SurfaceCount<300)throw new Exception("Incomplete animal head coverage");
   if(EditorApplication.timeSinceStartup-started<5)for(int i=0;i<idle.Length;i++)idleMotion=Mathf.Max(idleMotion,Quaternion.Angle(idle[i],eel.skin.bones[i].localRotation));
   if(EditorApplication.timeSinceStartup>=next&&zone<8){
    var motor=diver.GetComponent<DiverCollisionMotor>();bool placed=false;foreach(float offset in new[]{0f,.6f,-.6f,1.2f,-1.2f})if(motor.TryTeleport(OceanWorld.Centers[zone]+Vector3.right*offset)){placed=true;break;}
    if(!placed)throw new Exception("No clear habitat landing "+zone);zone++;next=EditorApplication.timeSinceStartup+2;
   }
   if(EditorApplication.timeSinceStartup-started<25)return;
   if(idleMotion<1||Vector3.ProjectOnPlane(eel.transform.position-eelRoot,Vector3.up).magnitude>.001f)throw new Exception("Live resting moray froze or moved");
   var issues=new System.Collections.Generic.List<string>();
   foreach(var clearance in Object.FindObjectsByType<ReefAnimalClearance>(FindObjectsSortMode.None))foreach(var skin in clearance.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s=>s.enabled)){
    var vertices=OctopusRepairValidation.Points(skin);
    for(int i=0;i<vertices.Length;i+=8)if(!clearance.animatedBody.Contains(clearance.transform.InverseTransformPoint(vertices[i]))){issues.Add(clearance.name+" / "+skin.name);break;}
   }
   if(issues.Count>0)throw new Exception("Live skins escaped clearance envelopes: "+string.Join("; ",issues));
   var head=diver.Head.position;long memory=GC.GetAllocatedBytesForCurrentThread();var watch=System.Diagnostics.Stopwatch.StartNew();for(int i=0;i<200;i++)guard.Refresh(0);watch.Stop();long allocated=GC.GetAllocatedBytesForCurrentThread()-memory;
   if(diver.Head.position!=head)throw new Exception("Head comfort changed camera position");
   Directory.CreateDirectory("Renders/VrProjectReview");File.WriteAllText("Renders/VrProjectReview/PlayMode.txt",$"PASS: 25 seconds of live Play mode, frames={frames}, habitats={zone}/8, head-protected surfaces={guard.SurfaceCount}, live moray bone motion={idleMotion:F2}deg, idle root unchanged horizontally.\nNo runtime errors. Head comfort did not move the camera.\nDesktop guard Refresh average={watch.Elapsed.TotalMilliseconds/200:F4}ms; measured allocation={allocated}bytes/200 calls (includes stopwatch object). Not a headset performance measurement.\n");
   Debug.Log("VR_PLAYMODE_PASSED frames="+frames+" habitats="+zone+" surfaces="+guard.SurfaceCount+" morayMotion="+idleMotion);SessionState.SetInt(Key,2);EditorApplication.ExitPlaymode();
  }catch(Exception error){Debug.LogException(error);SessionState.SetInt(Key,3);EditorApplication.ExitPlaymode();}
 }
}
}
