using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace Underwater.Editor {
public static class ReefMovementClearanceFix {
 const string Scene="Assets/Scenes/Underwater_Realistic.unity",Output="Renders/MovementClearanceFix/";
 public static void Apply(){
  Directory.CreateDirectory(Output);var scene=EditorSceneManager.OpenScene(Scene);var report=new List<string>();
  var bodies=UnityEngine.Object.FindObjectsByType<ReefSphereBody>(FindObjectsSortMode.None);
  foreach(var body in bodies){var ground=body.GetComponent<ReefAnimalClearance>();var space=body.GetComponent<ReefAnimalSpace>();if(!space)space=body.gameObject.AddComponent<ReefAnimalSpace>();space.envelope=ground?ground.animatedBody:new Bounds(body.centerOffset,Vector3.one*body.radius*2);var contact=body.GetComponent<AnimalHeadCollision>();if(contact&&contact.queryBounds.size.sqrMagnitude>.0001f)space.envelope.Encapsulate(contact.queryBounds);space.scenery=body.GetComponent<JellyDrift>();space.margin=.045f;EditorUtility.SetDirty(space);}
  var octopus=UnityEngine.Object.FindFirstObjectByType<OctopusTravel>();if(octopus){var ground=octopus.GetComponent<ReefAnimalClearance>();octopus.obstacleEnvelope=ground?ground.animatedBody:octopus.GetComponent<ReefAnimalSpace>().envelope;octopus.obstacleEnvelope.Expand(new Vector3(.3f,.08f,.3f));EditorUtility.SetDirty(octopus);}
  var accepted=new List<ReefAnimalSpace>();int moved=0;
  var spaces=UnityEngine.Object.FindObjectsByType<ReefAnimalSpace>(FindObjectsSortMode.None).OrderByDescending(s=>s.envelope.size.magnitude*Mathf.Abs(s.transform.lossyScale.x)).ToArray();
  foreach(var space in spaces){var body=space.GetComponent<ReefSphereBody>();var ground=space.GetComponent<ReefAnimalClearance>();var crawl=space.GetComponent<OctopusTravel>();var origin=space.transform.position;bool found=false;if(space.GetComponent<CurledMorayEncounter>()){accepted.Add(space);continue;}
   for(int attempt=0;attempt<1200;attempt++){
    float radius=attempt==0?0:.12f*Mathf.Ceil(attempt/48f);float angle=attempt*2.399963f;var p=origin+new Vector3(Mathf.Cos(angle)*radius,attempt==0?0:((attempt%7)-3)*.12f,Mathf.Sin(angle)*radius);
    if(ground&&ground.RequiredHeight(p,space.transform.rotation,out float height))p.y=Mathf.Max(p.y,height+.025f);
    if(crawl){var octGround=crawl.GetComponent<OctopusGroundClearance>();float y=octGround.RequiredHeight(p);if(float.IsInfinity(y))continue;p.y=y;}
    if(!body.Clear(p)||crawl&&!crawl.SceneryClear(p))continue;var box=space.BoundsAt(p,space.transform.rotation);box.Expand(space.margin*2);if(box.max.y>7.5f)continue;
    bool overlap=false;foreach(var other in accepted){var b=other.WorldBounds;b.Expand(other.margin*2);if(box.Intersects(b)){overlap=true;break;}}if(overlap)continue;
    space.transform.position=p;space.WorldBounds.ToString();accepted.Add(space);found=true;if(Vector3.Distance(origin,p)>.001f){moved++;report.Add("PLACED "+space.name+" "+origin+" -> "+p);}break;
   }
   if(!found)throw new Exception("Cannot fit safe animated envelope near "+space.name+" at "+origin+" bounds="+space.envelope);
  }
  Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();report.Add("Profiles="+spaces.Length+" initial clear placements adjusted="+moved+" octopus full arm envelope=true");File.WriteAllLines(Output+"Placement.txt",report);Debug.Log("MOVEMENT_CLEARANCE_INSTALLED profiles="+spaces.Length+" moved="+moved);
 }
}
}
