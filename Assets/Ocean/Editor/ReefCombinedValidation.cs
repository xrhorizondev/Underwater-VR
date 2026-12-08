using System;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
public static class ReefCombinedValidation {
 public static void Dolphins(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  var dolphins=UnityEngine.Object.FindObjectsByType<DolphinSwimController>(FindObjectsSortMode.None);
  if(dolphins.Length!=3)throw new Exception("Expected three dolphins");
  foreach(var d in dolphins){
   d.Initialize();var driver=d.suppliedSwim;
   if(!driver||!driver.enabled||!driver.gameObject.activeInHierarchy)throw new Exception("Inactive dolphin stroke: "+d.name);
   var bones=d.skin.bones;var initial=bones.Select(b=>b.localRotation).ToArray();float maxAngle=0;
   for(int frame=0;frame<144;frame++){
    d.transform.position+=d.transform.forward*(1f/72);driver.StepPlayback(1f/72);
    for(int i=0;i<bones.Length;i++)maxAngle=Mathf.Max(maxAngle,Quaternion.Angle(initial[i],bones[i].localRotation));
   }
   if(maxAngle<3)throw new Exception("Dolphin bones frozen: "+d.name+" maxAngle="+maxAngle);
   Debug.Log("COMBINED_DOLPHIN_PASS "+d.name+" boneMotionDegrees="+maxAngle+" clip="+d.animationPlayer.clip.name);
  }
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");Physics.SyncTransforms();
  dolphins=UnityEngine.Object.FindObjectsByType<DolphinSwimController>(FindObjectsSortMode.None);
  var stopped=new float[dolphins.Length];float longestStop=0;
  for(int frame=0;frame<9000;frame++){
   for(int i=0;i<dolphins.Length;i++){
    var d=dolphins[i];var before=d.transform.position;d.GetComponent<WreckCreature>().Step(1f/30);d.GetComponent<ReefAnimalClearance>().Enforce();d.suppliedSwim.StepPlayback(1f/30);
    stopped[i]=Vector3.Distance(before,d.transform.position)<.0001f?stopped[i]+1f/30:0;longestStop=Mathf.Max(longestStop,stopped[i]);
   }
   Physics.SyncTransforms();
  }
  Debug.Log("COMBINED_DOLPHIN_POD seconds=300 longestStop="+longestStop);
  if(longestStop>3)throw new Exception("Dolphin pod deadlock: "+longestStop+" seconds");
 }
 public static void Run(){
  Directory.CreateDirectory("Renders/CombinedValidation");var results=new System.Collections.Generic.List<string>();bool failed=false;
  void Check(string name,Action action){try{action();results.Add("PASS "+name);}catch(Exception e){failed=true;results.Add("FAIL "+name+": "+e.Message);Debug.LogWarning("COMBINED_CHECK "+name+": "+e);}}
  Check("Dolphin bone deformation",Dolphins);
  Check("Performance and collision",QuestReefBuild.Performance);
  Check("Hands",SmallFishSnapRepair.Validate);
  Check("Lumen",LumenMovementValidation.Run);
  // Hands are covered by the current contact-fit suite, rather than the
  // historical three-morph glove design in VrProjectReview.Validate.
  Check("World and imported animation",VrProjectReview.ValidateWorld);
  Check("Animal movement and interaction",VrProjectReview.Regressions);
  File.WriteAllLines("Renders/CombinedValidation/Results.txt",results);
  foreach(var result in results)Debug.Log("COMBINED_RESULT "+result);
  if(failed)throw new Exception("Combined validation has failures; inspect Results.txt");
 }
}
}
