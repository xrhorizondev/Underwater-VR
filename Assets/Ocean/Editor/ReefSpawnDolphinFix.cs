using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
public static class ReefSpawnDolphinFix {
 public static void ApplyAndValidate() {
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  var diver=UnityEngine.Object.FindAnyObjectByType<Diver>();
  var motor=diver.GetComponent<DiverCollisionMotor>();motor.Initialize();
  var feet=diver.transform.position;var head=diver.transform.Find("Head");var eye=head.position;
  Require(motor.TryTeleport(feet),"Authored spawn is obstructed");
  foreach(var dolphin in UnityEngine.Object.FindObjectsByType<DolphinSwimController>()) {
   var swim=dolphin.suppliedSwim;var patrol=dolphin.GetComponent<ReefLargeAnimalPatrol>();
   swim.exactTravelSync=true;swim.minimumTravelRate=0;swim.speed=1;
   swim.referenceTravelSpeed=patrol?patrol.speed:dolphin.compactPatrol?dolphin.compactSpeed:dolphin.referenceSpeed;
   EditorUtility.SetDirty(swim);
  }
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  int poses=0;
  foreach(float height in new[]{.15f,1.1f,1.6f,2.1f})foreach(float yaw in new[]{0f,60f,120f,180f,240f,300f}) {
   var controller=motor.GetComponent<CharacterController>();controller.enabled=false;
   diver.transform.SetPositionAndRotation(feet,Quaternion.identity);
   head.localPosition=new Vector3(1.2f,height,-.8f);head.localRotation=Quaternion.Euler(0,yaw,0);controller.enabled=true;
   motor.Initialize();Require(motor.TryPlaceStartingHead(eye),"Tracked spawn placement failed");
   Require(motor.FaceHeading(Vector3.forward),"Tracked heading failed");motor.TrackHead();
   Require(Vector3.Distance(head.position,eye)<.001f,"Tracking origin shifted spawn");
   Require(Vector3.Dot(head.forward,Vector3.forward)>.999f,"Initial view faces away from reef");
   Require(head.position.y<=6.5f,"Spawn above water ceiling");poses++;
  }
  Debug.Log($"SPAWN_VALIDATED trackedPoses={poses} authoredEye={eye}");
  // Never save simulated tracked poses or dolphin patrol positions.
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  int animals=0;
  foreach(var dolphin in UnityEngine.Object.FindObjectsByType<DolphinSwimController>()) {
   var swim=dolphin.suppliedSwim;var patrol=dolphin.GetComponent<ReefLargeAnimalPatrol>();
   float reference=patrol?patrol.speed:dolphin.referenceSpeed;
   swim.InitializePlayback();float before=swim.CycleTime,travel=0;
   for(int f=0;f<3600;f++) {
    float dt=f%2==0?1f/72:1f/36;var old=dolphin.transform.position;
    dolphin.Step(dt);swim.StepPlayback(dt);float distance=Vector3.Distance(old,dolphin.transform.position);travel+=distance;
    Require(Mathf.Abs(swim.CurrentRate-distance/dt/reference)<.002f,"Dolphin stroke/travel rates differ");
   }
   Require(travel>10,"Dolphin patrol stalled");
   Require(Mathf.Abs(swim.CycleTime-before-travel/reference)<.02f,"Dolphin stroke phase drifts from distance");
   before=swim.CycleTime;swim.MatchTravel(0,reference);swim.StepPlayback(.05f);
   Require(swim.CurrentRate==0&&swim.CycleTime==before,"Stationary dolphin keeps swimming");
   foreach(float rate in new[]{.25f,.5f,1f,2f}){swim.MatchTravel(reference*rate,reference);swim.StepPlayback(.02f);Require(Mathf.Abs(swim.CurrentRate-rate)<.0001f,"Dolphin speed change not synchronized");}
   Debug.Log($"DOLPHIN_SYNC_VALIDATED {dolphin.name} travel={travel:F2} reference={reference} stopped=true variableStep=true");animals++;
  }
  Require(animals==3,"Expected three dolphins");
  ReefCollisionValidation.Run();
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  Debug.Log("SPAWN_DOLPHIN_VALIDATED");
 }
 static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
 public static void Inspect() {
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  var diver=UnityEngine.Object.FindAnyObjectByType<Diver>();
  var motor=diver.GetComponent<DiverCollisionMotor>();motor.Initialize();
  var start=diver.transform.position;
  Debug.Log($"SPAWN_INSPECT feet={start} clear={motor.TryTeleport(start)} floor={ReefGeometry.Floor(start.x,start.z)}");
  for(int z=-12;z<=0;z+=2)for(int x=-4;x<=4;x+=2){var p=new Vector3(x,-1.3f,z);if(motor.TryTeleport(p))Debug.Log("SPAWN_CANDIDATE "+p);}
  foreach(var dolphin in UnityEngine.Object.FindObjectsByType<DolphinSwimController>()) {
   var swim=dolphin.suppliedSwim;var patrol=dolphin.GetComponent<ReefLargeAnimalPatrol>();
   Debug.Log($"DOLPHIN_INSPECT {dolphin.name} patrol={patrol?.speed} compact={dolphin.compactPatrol} compactSpeed={dolphin.compactSpeed} reference={dolphin.referenceSpeed} clipLength={swim.GetComponent<Animation>().clip.length} animationReference={swim.referenceTravelSpeed} minimum={swim.minimumTravelRate}");
  }
  motor.TryTeleport(start);var cam=diver.transform.Find("Head").GetComponent<Camera>();
  Directory.CreateDirectory("Renders/SpawnDolphin");ReefCorrectionAudit.Capture(cam,"Renders/SpawnDolphin/Before.png");
 }
}
}
