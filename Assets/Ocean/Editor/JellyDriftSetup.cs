using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
public static class JellyDriftSetup {
 const string Scene="Assets/Scenes/Underwater_Realistic.unity";
 public static void Inspect(){EditorSceneManager.OpenScene(Scene);foreach(var life in UnityEngine.Object.FindObjectsByType<SeaLife>().Where(a=>a.kind=="Box jelly"))Debug.Log("BOX_INSPECT "+life.transform.position+" components="+string.Join(",",life.GetComponents<Component>().Select(c=>c.GetType().Name))+" bounds="+string.Join(",",life.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).Select(r=>r.bounds.ToString())));}
 [MenuItem("Underwater/Jellies/Configure wandering drift")]
 public static void ApplyAndValidate(){
  var scene=EditorSceneManager.OpenScene(Scene);
  var animals=UnityEngine.Object.FindObjectsByType<SeaLife>().Where(a=>a.kind=="Comb jelly"||a.kind=="Box jelly"||a.kind=="Moon jelly").OrderBy(a=>a.transform.position.z).ThenBy(a=>a.transform.position.x).ToArray();
  int index=0;foreach(var animal in animals){
   var drift=animal.GetComponent<JellyDrift>();if(!drift)drift=animal.gameObject.AddComponent<JellyDrift>();
   drift.seed=1729+index++*7919;drift.speed=animal.kind=="Box jelly"?.24f:animal.kind=="Comb jelly"?.16f:.19f;
   drift.radius=4.5f;drift.verticalRange=1.2f;EditorUtility.SetDirty(drift);
   var body=animal.GetComponent<ReefSphereBody>();
   if(!body){
    var ground=animal.GetComponent<ReefAnimalClearance>();Require(ground,"Jelly has no animated clearance envelope");
    body=animal.gameObject.AddComponent<ReefSphereBody>();body.centerOffset=ground.animatedBody.center;
    var scale=animal.transform.lossyScale;body.radius=Mathf.Max(.2f,Mathf.Max(ground.animatedBody.extents.x*Mathf.Abs(scale.x),ground.animatedBody.extents.z*Mathf.Abs(scale.z)));
   }
   if(!body.Clear(animal.transform.position)){
    var previous=animal.transform.position;Require(body.PlaceNear(previous),"No clear jelly starting position");
    Debug.Log($"JELLY_START_REPAIRED {animal.kind} from={previous} to={animal.transform.position}");
   }
   foreach(var renderer in animal.GetComponentsInChildren<Renderer>()){
    var flags=GameObjectUtility.GetStaticEditorFlags(renderer.gameObject);
    Require((flags&(StaticEditorFlags.OccluderStatic|StaticEditorFlags.OccludeeStatic))==0,"Jelly is baked static");
   }
  }
  Require(animals.Length==53,"Expected 53 jellies");
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  Validate();
 }
 public static void Validate(){
  EditorSceneManager.OpenScene(Scene);Physics.SyncTransforms();
  var drifts=UnityEngine.Object.FindObjectsByType<JellyDrift>();Require(drifts.Length==53,"Jelly drift coverage incomplete");
  foreach(var kind in new[]{"Comb jelly","Box jelly","Moon jelly"}){
   float minTravel=float.MaxValue,minExtent=float.MaxValue;int count=0;var rates=new System.Collections.Generic.HashSet<int>();
   foreach(var drift in drifts.Where(d=>d.GetComponent<SeaLife>().kind==kind)){
    var body=drift.GetComponent<ReefSphereBody>();var ground=drift.GetComponent<ReefAnimalClearance>();
    var start=drift.transform.position;drift.Initialize();rates.Add(Mathf.RoundToInt(drift.AnimationRate*10000));
    var animation=drift.GetComponent<JellyReferenceMotion>();
    if(animation){
     Require(Mathf.Abs(animation.playbackRate-drift.AnimationRate)<.0001f,"Animation rate was not randomized");
     animation.Step(.01f);var bones=animation.player.GetComponentsInChildren<Transform>();var poses=bones.Select(t=>Matrix4x4.TRS(t.localPosition,t.localRotation,t.localScale)).ToArray();
     animation.Step(1.1f);Require(bones.Where((t,i)=>Matrix4x4.TRS(t.localPosition,t.localRotation,t.localScale)!=poses[i]).Any(),"Jelly skeleton is not animating");
    }
    drift.GetComponent<ReefJellyMotion>()?.Initialize();
    foreach(var renderer in drift.GetComponentsInChildren<Renderer>().Where(r=>r.sharedMaterial&&r.sharedMaterial.shader.name=="Underwater/Translucent Jelly Tissue")){
     var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block);Require(Mathf.Abs(block.GetFloat("_JellyRate")-drift.AnimationRate)<.0001f,"Moon shader rate was reset");
    }
    Require(body&&body.Clear(start),"Jelly starts in reef: "+drift.name);
    drift.Step(0);Require(drift.transform.position==start,"Zero timestep moved jelly");
    float travel=0,extent=0;
    for(int frame=0;frame<3600;frame++){
     const float dt=1f/30;var old=drift.transform.position;drift.Step(dt);
     var distance=Vector3.Distance(old,drift.transform.position);travel+=distance;extent=Mathf.Max(extent,Vector3.Distance(start,drift.transform.position));
     Require(body.Clear(drift.transform.position),"Jelly entered reef: "+drift.name);
     Require(distance<=drift.speed*1.3f*dt+.005f,"Jelly jumped: "+drift.name);
     Require(Vector3.Distance(start,drift.transform.position)<drift.radius+2,"Jelly left habitat");
     if(ground)Require(drift.transform.position.y>=ground.ConstrainPosition(drift.transform.position).y-.001f,"Tentacles entered seabed");
    }
    Debug.Log($"JELLY_DRIFT_ANIMAL kind={kind} seed={drift.seed} travel={travel:F2} extent={extent:F2} animationRate={drift.AnimationRate:F3}");
    Require(travel>3&&extent>1,"Jelly still appears stationary: "+drift.name);
    minTravel=Mathf.Min(minTravel,travel);minExtent=Mathf.Min(minExtent,extent);count++;
   }
   Require(rates.Count>1,"Jelly animations remain synchronized");
   Debug.Log($"JELLY_DRIFT_VALIDATED species={kind} count={count} minTravel120s={minTravel:F2} minExtent={minExtent:F2} distinctRates={rates.Count}");
  }
  Require(!ShaderUtil.ShaderHasError(Shader.Find("Underwater/Translucent Jelly Tissue")),"Moon jelly shader errors");
  EditorSceneManager.OpenScene(Scene);Debug.Log("JELLY_WANDERING_VALIDATED");
 }
 static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
}
}
