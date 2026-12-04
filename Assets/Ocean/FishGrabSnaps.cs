using System;
using System.Collections.Generic;
using UnityEngine;
namespace Underwater {
// Baked from each catchable species' full body mesh, never its LOD bounds.
public static class FishGrabSnaps {
 [Serializable] public sealed class Point {public string name;public Vector3 position,normal;public float thickness;}
 [Serializable] public sealed class Profile {public string kind;public Point[] points;}
 [Serializable] public sealed class Library {public Profile[] profiles;}
 static Dictionary<string,Profile> profiles;
 public static void Reload(){profiles=null;}
 public static Profile Find(string kind){
  if(profiles==null){profiles=new Dictionary<string,Profile>();var asset=Resources.Load<TextAsset>("SmallFishGrabSnaps");if(asset){var library=JsonUtility.FromJson<Library>(asset.text);foreach(var p in library.profiles)profiles[p.kind]=p;}}
  return kind!=null&&profiles.TryGetValue(kind,out var profile)?profile:null;
 }
 public static bool Select(SeaLife fish,Transform hand,out Point point){
  point=null;var profile=Find(fish.kind);if(profile==null)return false;float best=float.PositiveInfinity;
  foreach(var p in profile.points){var normal=fish.transform.TransformDirection(p.normal).normalized;float score=(fish.transform.TransformPoint(p.position)-hand.position).sqrMagnitude+.01f*(1-Vector3.Dot(normal,-hand.up));if(score<best){best=score;point=p;}}
  return point!=null;
 }
}
}
