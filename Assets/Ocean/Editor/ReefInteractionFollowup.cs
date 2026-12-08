using System;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
public static class ReefInteractionFollowup {
 public static void Run(){
  GrabOrientation();SmallFishSnapRepair.Validate();
  OctopusMotion();OctopusCrawlIntegration.Validate();OctopusRestCycleCheck.Run();
 }
 public static void VerifyOctopus(){OctopusMotion();OctopusCrawlIntegration.Validate();OctopusRestCycleCheck.Run();}
 public static void GrabOrientation(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");int cases=0;float maxTurn=0;
  var sources=UnityEngine.Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None).Where(f=>f.grabbable&&!f.danger&&!f.observationOnly).GroupBy(f=>f.kind).Select(g=>g.First()).ToArray();
  foreach(var source in sources)foreach(bool left in new[]{false,true}){
   var fish=UnityEngine.Object.Instantiate(source);var rig=new GameObject("Catch orientation regression");var glove=ScubaGlove.Create(rig.transform,left);
   try{foreach(var snap in FishGrabSnaps.Find(fish.kind).points)for(int angle=0;angle<360;angle+=30){
    fish.Release();fish.transform.SetPositionAndRotation(source.transform.position,source.transform.rotation);var initial=fish.transform.rotation;var normal=fish.transform.TransformDirection(snap.normal);
    rig.transform.rotation=Quaternion.FromToRotation(glove.GripAnchor.up,-normal)*rig.transform.rotation;rig.transform.rotation=Quaternion.AngleAxis(angle,normal)*rig.transform.rotation;rig.transform.position+=fish.transform.TransformPoint(snap.position)-glove.GripAnchor.position;
    fish.Grab(glove.GripAnchor);float turn=Quaternion.Angle(initial,glove.GripAnchor.rotation*fish.HeldRelativeRotation);
    var before=Vector3.ProjectOnPlane(initial*Vector3.forward,glove.GripAnchor.up).normalized;
    var after=Vector3.ProjectOnPlane(glove.GripAnchor.rotation*fish.HeldRelativeRotation*Vector3.forward,glove.GripAnchor.up).normalized;
    if(Vector3.Dot(before,after)<-.01f||Quaternion.Angle(initial,fish.transform.rotation)>.001f)throw new Exception("Catch reverses fish heading: "+fish.kind+" hand="+left+" turn="+turn);maxTurn=Mathf.Max(maxTurn,turn);cases++;
   }}finally{UnityEngine.Object.DestroyImmediate(fish.gameObject);UnityEngine.Object.DestroyImmediate(rig);}
  }
  Debug.Log("GRAB_ORIENTATION_PASSED cases="+cases+" maximumCatchTurn="+maxTurn+" bothHands=true");
 }
 public static void OctopusMotion(){
  foreach(float dt in new[]{1f/30,1f/72}){
   EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");Physics.SyncTransforms();
   var actor=UnityEngine.Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None).Single(a=>a.kind=="Octopus");var travel=actor.GetComponent<OctopusTravel>();travel.Initialize();var crawl=actor.GetComponent<OctopusCrawlMotion>();
   var lengths=new float[8,5];var previous=new Vector3[8,6];var rendered=new Vector3[8,6];float maxStretch=0,maxStep=0,maxRendered=0;int stepArm=0,stepJoint=0;float stepTime=0;
   for(int a=0;a<8;a++)for(int j=0;j<6;j++){previous[a,j]=crawl.JointPosition(a,j);rendered[a,j]=crawl.RenderedJointPosition(a,j);if(j<5)lengths[a,j]=Vector3.Distance(crawl.JointPosition(a,j),crawl.JointPosition(a,j+1));}
   for(int frame=0;frame<60/dt;frame++){
    travel.Step(dt,actor.transform.position+Vector3.right*5,5);Physics.SyncTransforms();
    for(int a=0;a<8;a++)for(int j=0;j<6;j++){var p=crawl.JointPosition(a,j);float step=Vector3.Distance(previous[a,j],p);if(step>maxStep){maxStep=step;stepArm=a;stepJoint=j;stepTime=frame*dt;}previous[a,j]=p;var visible=crawl.RenderedJointPosition(a,j);maxRendered=Mathf.Max(maxRendered,Vector3.Distance(rendered[a,j],visible));rendered[a,j]=visible;if(j<5)maxStretch=Mathf.Max(maxStretch,Vector3.Distance(p,crawl.JointPosition(a,j+1))/Mathf.Max(.001f,lengths[a,j]));}
   }
   Debug.Log("OCTOPUS_CONTINUITY dt="+dt+" maxSegmentRatio="+maxStretch+" maxJointStep="+maxStep+" maxRenderedJointStep="+maxRendered+" arm="+stepArm+" joint="+stepJoint+" time="+stepTime);
   if(maxStep>.06f||maxRendered>.075f)throw new Exception("Octopus arm pose discontinuity");
  }
 }
}
}
