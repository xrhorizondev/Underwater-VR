using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Underwater.Editor {
public static class ReefCoralOrientation {
 static readonly Dictionary<int,Vector3> Originals=new Dictionary<int,Vector3>{
  {9,new Vector3(284.637512f,41.4666939f,273.651489f)},
  {6,new Vector3(275.439911f,139.69957f,170.038223f)},
  {2,new Vector3(297.321747f,76.063179f,314.311859f)},
  {3,new Vector3(279.19223f,230.76445f,156.004425f)},
  // Stack the branching tiers along world up, keeping the closest original heading.
  {8,new Vector3(-90f,57.5f,0f)},
  {5,new Vector3(300.823517f,252.853775f,70.5346603f)}
 };
 public static bool HasOriginal(int model)=>Originals.ContainsKey(model);
 public static Quaternion RotationFor(int model,float yaw){
  if(Originals.TryGetValue(model,out var angles))return Quaternion.Euler(angles);
  // Coral 10's branches grow along local +Z. Preserve its imported upright axis.
  return Quaternion.Euler(model==10?-90f:0f,yaw,0f);
 }
 public static void Run(){
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  var counts=new Dictionary<int,int>();foreach(var model in Originals.Keys)counts[model]=0;
  foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
   if(!PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject))continue;
   string path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
   foreach(var pair in Originals){
    if(path!=$"Assets/UnderwaterArt/upated Models/Corals/Coral {pair.Key}/Corals_{pair.Key}.fbx")continue;
    var position=t.localPosition;var scale=t.localScale;
    t.localRotation=Quaternion.Euler(pair.Value);
    var serialized=new SerializedObject(t);serialized.FindProperty("m_LocalEulerAnglesHint").vector3Value=pair.Value;serialized.ApplyModifiedPropertiesWithoutUndo();
    PrefabUtility.RecordPrefabInstancePropertyModifications(t);
    if(Quaternion.Angle(t.localRotation,Quaternion.Euler(pair.Value))>.01f || t.localPosition!=position || t.localScale!=scale)throw new Exception("Orientation verification failed");
    counts[pair.Key]++;
   }
  }
  foreach(var count in counts)if(count.Value==0)throw new Exception("No coral instances found: "+count.Key);
  if(!EditorSceneManager.SaveScene(scene))throw new Exception("Save failed");
  Directory.CreateDirectory("Renders/CoralOrientation");
  var rows=new List<string>();foreach(var count in counts)rows.Add($"Coral {count.Key:00}: {count.Value}");
  File.WriteAllLines("Renders/CoralOrientation/report.txt",rows);
  Debug.Log("CORAL_ORIENTATION PASSED: "+string.Join("; ",rows)+"; local positions/scales preserved.");
 }
}
}
