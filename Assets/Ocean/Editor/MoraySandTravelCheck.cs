using System;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
public static class MoraySandTravelCheck {
 static void CheckSand(CurledMorayEncounter eel){
  float minimum=float.PositiveInfinity;
  foreach(var point in OctopusRepairValidation.Points(eel.skin)){
   if(!Physics.Raycast(point+Vector3.up*2,Vector3.down,out var hit,5,ReefSphereBody.SolidMask,QueryTriggerInteraction.Ignore))throw new Exception("Missing sand beneath moray mesh");
   float gap=point.y-hit.point.y;minimum=Mathf.Min(minimum,gap);
   if(gap<-.002f)throw new Exception($"Moray mesh penetrates substrate by {-gap:F4}m");
  }
  if(minimum>.025f)throw new Exception($"Moray floats above sand by {minimum:F4}m");
 }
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
  var positions=eel.skin.bones.Select(b=>b.localPosition).ToArray();var scales=eel.skin.bones.Select(b=>b.localScale).ToArray();
  var body=eel.GetComponent<ReefSphereBody>();var clearance=eel.GetComponent<ReefAnimalClearance>();clearance.RequiredHeight(start,eel.transform.rotation,out var initialFloor);Debug.Log($"MORAY_INITIAL position={start:F4} floor={initialFloor} clear={body.Clear(start)} radius={body.radius} center={body.WorldCenter:F4}");
  for(int i=0;i<100;i++){eel.Step(.02f);if(i%10==0)CheckSand(eel);}
  if(!pose.Where((q,i)=>Quaternion.Angle(q,eel.skin.bones[i].localRotation)>.3f).Any())throw new Exception("Resting eel is frozen");
  if(Vector3.ProjectOnPlane(start-eel.transform.position,Vector3.up).magnitude>.001f)throw new Exception("Idle root drifts horizontally");
  Capture(eel,"Resting");
  if(!eel.RequestTouch(start+eel.transform.forward))throw new Exception("No clear sand route: "+eel.LastPlanFailure);
  var forward=eel.ForwardDirection;var travelStart=eel.transform.position;
  var guard=eel.GetComponent<ReefAnimalClearance>();float bend=0,maxStep=0,groundError=0,maxJointStep=0;
  for(int f=0;f<1600&&eel.CompletedEscapes==0;f++){
   var before=eel.transform.position;var previous=eel.skin.bones.Select(b=>b.localRotation).ToArray();eel.Step(.02f);guard.Enforce();Physics.SyncTransforms();maxStep=Mathf.Max(maxStep,Vector3.Distance(before,eel.transform.position));
   if(f%10==0)CheckSand(eel);
   var horizontal=Vector3.ProjectOnPlane(eel.transform.position-travelStart,Vector3.up);
   if(Vector3.Dot(horizontal,forward)<-.001f||Vector3.Cross(horizontal,forward).magnitude>.001f)throw new Exception("Moray moved sideways or backwards");
   for(int i=0;i<previous.Length;i++){
    maxJointStep=Mathf.Max(maxJointStep,Quaternion.Angle(previous[i],eel.skin.bones[i].localRotation));
    if(Vector3.Distance(positions[i],eel.skin.bones[i].localPosition)>.00001f||Vector3.Distance(scales[i],eel.skin.bones[i].localScale)>.00001f)throw new Exception("Moray skeleton stretched");
   }
   if(guard.RequiredHeight(eel.transform.position,eel.transform.rotation,out var y))groundError=Mathf.Max(groundError,Mathf.Abs(eel.transform.position.y-y));
   for(int i=0;i<pose.Length;i++)if(eel.skin.bones[i].name.StartsWith("Spine"))bend=Mathf.Max(bend,Quaternion.Angle(pose[i],eel.skin.bones[i].localRotation));
   if(f==180)Capture(eel,"Moving");
  }
  if(eel.CompletedEscapes!=1||eel.LastTravel<.65f||bend<2||groundError>.06f||maxStep>.015f||maxJointStep>12)throw new Exception($"Travel failed distance={eel.LastTravel} bend={bend} ground={groundError} step={maxStep} jointStep={maxJointStep}");
  var end=eel.transform.position;pose=eel.skin.bones.Select(b=>b.localRotation).ToArray();for(int i=0;i<150;i++)eel.Step(.02f);
  if(Vector3.ProjectOnPlane(end-eel.transform.position,Vector3.up).magnitude>.001f)throw new Exception("Resting eel drifts horizontally");
  if(!pose.Where((q,i)=>Quaternion.Angle(q,eel.skin.bones[i].localRotation)>.3f).Any())throw new Exception("Settled eel is frozen");
  Capture(eel,"Settled");
  Directory.CreateDirectory("Renders/MoraySandTravel");File.WriteAllText("Renders/MoraySandTravel/Validation.txt",$"PASS: breathing before/after without root drift; distance={eel.LastTravel:F3}m; spine motion={bend:F2}deg; ground error={groundError:F4}m; max step={maxStep:F4}m\n");Debug.Log("MORAY_SAND_TRAVEL_PASS");
 }
}
}
