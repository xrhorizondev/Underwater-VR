using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
[InitializeOnLoad]
public static class DolphinLiveValidation {
 const string Key="DolphinLiveValidation";static double began;static DolphinSwimController[] dolphins;static Vector3[] start;static Quaternion[][] rotations;static float[] motion;static int frames,last=-1;
 static DolphinLiveValidation(){EditorApplication.update+=Tick;}
 public static void Run(){EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");QuestReefBuild.OptimizeScene();SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||Time.timeSinceLevelLoad<3||Time.frameCount==last)return;last=Time.frameCount;
  try{
   var diver=Diver.Instance;if(!diver)return;
   if(dolphins==null){typeof(Diver).GetField("menu",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(diver,false);dolphins=UnityEngine.Object.FindObjectsByType<DolphinSwimController>(FindObjectsSortMode.None);start=dolphins.Select(d=>d.transform.position).ToArray();rotations=dolphins.Select(d=>d.skin.bones.Select(b=>b.localRotation).ToArray()).ToArray();motion=new float[dolphins.Length];began=EditorApplication.timeSinceStartup;
    if(!diver.GetComponent<DiverCollisionMotor>().TryTeleport(OceanWorld.Centers[2]))throw new Exception("Wreck landing blocked");
   }
   frames++;for(int i=0;i<dolphins.Length;i++)for(int j=0;j<rotations[i].Length;j++)motion[i]=Mathf.Max(motion[i],Quaternion.Angle(rotations[i][j],dolphins[i].skin.bones[j].localRotation));
   if(EditorApplication.timeSinceStartup-began<15)return;
   foreach(var pair in dolphins.Select((d,i)=>(d,i))){var d=pair.d;int i=pair.i;float travel=Vector3.Distance(start[i],d.transform.position);Debug.Log("DOLPHIN_LIVE actor="+d.name+" travel="+travel+" boneDegrees="+motion[i]+" cycle="+d.suppliedSwim.CycleTime+" speed="+d.ActualSpeed+" frames="+frames);if(travel<.5f||motion[i]<3)throw new Exception("Live dolphin frozen: "+d.name);}
   Debug.Log("DOLPHIN_LIVE_PASSED mobileOptimizedScene=true");Finish(0);
  }catch(Exception error){Debug.LogException(error);Finish(1);}
 }
 static void Finish(int code){SessionState.SetBool(Key,false);EditorApplication.Exit(code);}
}
}
