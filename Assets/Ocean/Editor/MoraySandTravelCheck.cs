using System;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
public static class MoraySandTravelCheck {
 static void Capture(CurledMorayEncounter eel,string name){
  if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;
  var camera=Camera.main;var points=OctopusRepairValidation.Points(eel.skin);var bounds=new Bounds(points[0],Vector3.zero);foreach(var p in points)bounds.Encapsulate(p);
  camera.transform.position=bounds.center+new Vector3(1.7f,1.1f,1.6f);camera.transform.LookAt(bounds.center);camera.fieldOfView=45;
  Directory.CreateDirectory("Renders/MoraySandTravel");ReefCorrectionAudit.Capture(camera,"Renders/MoraySandTravel/"+name+".png");
 }
 public static void Run(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");Physics.SyncTransforms();
  var eel=UnityEngine.Object.FindObjectsByType<CurledMorayEncounter>(FindObjectsSortMode.None).Single();eel.Initialize();eel.Step(.02f);
  var pose=eel.skin.bones.Select(b=>b.localRotation).ToArray();var start=eel.transform.position;
  var body=eel.GetComponent<ReefSphereBody>();var clearance=eel.GetComponent<ReefAnimalClearance>();clearance.RequiredHeight(start,eel.transform.rotation,out var initialFloor);Debug.Log($"MORAY_INITIAL position={start:F4} floor={initialFloor} clear={body.Clear(start)} radius={body.radius} center={body.WorldCenter:F4}");
  for(int i=0;i<100;i++)eel.Step(.02f);
  for(int i=0;i<pose.Length;i++)if(Quaternion.Angle(pose[i],eel.skin.bones[i].localRotation)>.001f)throw new Exception("Resting eel animates");
  Capture(eel,"Resting");
  if(!eel.RequestTouch(start+eel.transform.forward))throw new Exception("No clear sand route: "+eel.LastPlanFailure);
  var guard=eel.GetComponent<ReefAnimalClearance>();float bend=0,maxStep=0,groundError=0;
  for(int f=0;f<1600&&eel.CompletedEscapes==0;f++){
   var before=eel.transform.position;eel.Step(.02f);guard.Enforce();Physics.SyncTransforms();maxStep=Mathf.Max(maxStep,Vector3.Distance(before,eel.transform.position));
   if(guard.RequiredHeight(eel.transform.position,eel.transform.rotation,out var y))groundError=Mathf.Max(groundError,Mathf.Abs(eel.transform.position.y-y));
   for(int i=0;i<pose.Length;i++)if(eel.skin.bones[i].name.StartsWith("Spine"))bend=Mathf.Max(bend,Quaternion.Angle(pose[i],eel.skin.bones[i].localRotation));
   if(f==180)Capture(eel,"Moving");
  }
  if(eel.CompletedEscapes!=1||eel.LastTravel<.65f||bend<2||groundError>.06f||maxStep>.015f)throw new Exception($"Travel failed distance={eel.LastTravel} bend={bend} ground={groundError} step={maxStep}");
  var end=eel.transform.position;pose=eel.skin.bones.Select(b=>b.localRotation).ToArray();for(int i=0;i<150;i++)eel.Step(.02f);
  if(Vector3.Distance(end,eel.transform.position)>.001f)throw new Exception("Resting eel drifts");
  for(int i=0;i<pose.Length;i++)if(Quaternion.Angle(pose[i],eel.skin.bones[i].localRotation)>.001f)throw new Exception("Settled eel animates");
  Capture(eel,"Settled");
  Directory.CreateDirectory("Renders/MoraySandTravel");File.WriteAllText("Renders/MoraySandTravel/Validation.txt",$"PASS: static before/after; distance={eel.LastTravel:F3}m; spine motion={bend:F2}deg; ground error={groundError:F4}m; max step={maxStep:F4}m\n");Debug.Log("MORAY_SAND_TRAVEL_PASS");
 }
}
}
