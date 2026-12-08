using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace Underwater.Editor {
[InitializeOnLoad] public static class WholeProjectLiveAudit {
 const string Key="WholeProjectLiveAudit";static double start;static float next;static bool ready;static int samples;static readonly Dictionary<string,float> excess=new Dictionary<string,float>();static readonly Dictionary<SkinnedMeshRenderer,Vector3[]> poses=new Dictionary<SkinnedMeshRenderer,Vector3[]>();static readonly Dictionary<string,float> motion=new Dictionary<string,float>();
 static WholeProjectLiveAudit(){EditorApplication.update+=Tick;}
 public static void Run(){SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");EditorApplication.EnterPlaymode();}
 static void Tick(){if(!SessionState.GetBool(Key,false))return;try{
  if(!EditorApplication.isPlaying||Time.timeSinceLevelLoad<2)return;
  if(!ready){ready=true;start=EditorApplication.timeSinceStartup;typeof(Diver).GetField("menu",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(Diver.Instance,false);}
  if(Time.timeSinceLevelLoad<next)return;next=Time.timeSinceLevelLoad+5;samples++;
  foreach(var guard in UnityEngine.Object.FindObjectsByType<ReefAnimalClearance>(FindObjectsSortMode.None))foreach(var skin in guard.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s=>s.enabled)){
   var points=OctopusRepairValidation.Points(skin);float max=0;foreach(var world in points){var p=guard.transform.InverseTransformPoint(world);var outside=p-guard.animatedBody.ClosestPoint(p);max=Mathf.Max(max,outside.magnitude);}string key=guard.name+" | "+skin.name;if(!excess.ContainsKey(key))excess[key]=0;excess[key]=Mathf.Max(excess[key],max);
   if(!poses.TryGetValue(skin,out var initial))poses[skin]=points.Select(p=>guard.transform.InverseTransformPoint(p)).ToArray();else{float movement=0;for(int i=0;i<points.Length;i++)movement=Mathf.Max(movement,Vector3.Distance(initial[i],guard.transform.InverseTransformPoint(points[i])));if(!motion.ContainsKey(key))motion[key]=0;motion[key]=Mathf.Max(motion[key],movement);}
  }
  if(Time.timeSinceLevelLoad<30&&EditorApplication.timeSinceStartup-start<75)return;
  Directory.CreateDirectory("Renders/WholeProjectAudit");var lines=new List<string>{"Live seconds="+Time.timeSinceLevelLoad+" samples="+samples+" skinnedParts="+excess.Count};lines.AddRange(excess.OrderByDescending(p=>p.Value).Select(p=>"envelopeExcessMetres="+p.Value+" localPoseMotion="+(motion.TryGetValue(p.Key,out var m)?m:0)+" "+p.Key));File.WriteAllLines("Renders/WholeProjectAudit/LiveEnvelopes.txt",lines);foreach(var line in lines.Take(8))Debug.Log("LIVE_ENVELOPE "+line);SessionState.SetBool(Key,false);EditorApplication.Exit(0);
 }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}}
}
}
