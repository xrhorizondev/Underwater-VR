using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace Underwater.Editor {
public static class WholeProjectAudit {
 const string Scene="Assets/Scenes/Underwater_Realistic.unity", Output="Renders/WholeProjectAudit/";
 static List<string> results=new List<string>();static byte[] baseline;
 public static void Run(){
  Directory.CreateDirectory(Output);baseline=File.ReadAllBytes(Scene);
  Check("Scene integrity",Integrity);
  Check("Collision and walls",()=>ReefCollisionValidation.Run());
  Check("Hands and contact fit",()=>ContactFitValidation.ValidateHands());
  Check("Grab latch",()=>QuestReefBuild.GrabCheck());
  Check("Fish holding pose",()=>FishGrabPoseValidation.Run());
  Check("Travel and glove clearance",()=>QuestReefBuild.GloveTravelCheck());
  Check("Performance simulation cadence",()=>QuestReefBuild.Performance());
  Check("Diver and shark",()=>DiverRevision.Validate());
  Check("Warnings and hazards",()=>VRFeedbackRepair.Validate());
  Check("Captions bubbles and sound startup",()=>ReefExperienceValidation.Run());
  Check("Habitat placement and shark animation",()=>HabitatDocumentAudit.ValidatePlacementsAndShark());
  Check("Creature inventory",()=>NaturalFishMotionAudit.Inventory());
  Check("Fish movement 60-second simulation",()=>NaturalFishMotionAudit.Run());
  Check("Ray long movement and touch",()=>ReefFollowupValidation.Run());
  Check("Dolphin routes 30 60 72Hz",()=>DolphinVariedRoutesValidation.Run());
  Check("Dolphin and moray body clearance",()=>DolphinMorayBodyValidation.Run());
  Check("Companion flow",()=>CompanionFlowValidation.Run());
  Check("Turtle tracked head",()=>TurtleHeadContactValidation.Validate());
  Check("Octopus travel",()=>OctopusTravelValidation.Run());
  Check("Coral LOD coverage and dolphin contact",()=>ReefFeedbackValidation.Run());
  Check("Recorded audio and spatialization",()=>UnderwaterAudioValidation.Run());
  Check("Rock overlap and texture inventory",()=>ReefClarityAudit.Inspect());
  File.WriteAllBytes(Scene,baseline);AssetDatabase.Refresh();
  File.WriteAllLines(Output+"Results.txt",results);Debug.Log("WHOLE_PROJECT_AUDIT_FINISHED suites="+results.Count+" failed="+results.Count(r=>r.StartsWith("FAIL")));
 }
 static void Check(string name,Action action){
  var timer=System.Diagnostics.Stopwatch.StartNew();Debug.Log("PROJECT_CHECK_START "+name);
  try{File.WriteAllBytes(Scene,baseline);AssetDatabase.Refresh();EditorSceneManager.OpenScene(Scene);Physics.SyncTransforms();action();results.Add("PASS "+name+" seconds="+timer.Elapsed.TotalSeconds.ToString("F1"));}
  catch(Exception e){while(e is TargetInvocationException&&e.InnerException!=null)e=e.InnerException;results.Add("FAIL "+name+" seconds="+timer.Elapsed.TotalSeconds.ToString("F1")+"\n"+e);}
  File.WriteAllLines(Output+"Results.txt",results);Debug.Log("PROJECT_CHECK_RESULT "+results.Last());
 }
 static void Integrity(){
  var report=new List<string>();int missing=0,broken=0,invalid=0;var roots=EditorSceneManager.GetActiveScene().GetRootGameObjects();
  foreach(var t in roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true))){int count=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);if(count>0){missing+=count;report.Add("MISSING_SCRIPT "+PathOf(t));}if(!float.IsFinite(t.position.sqrMagnitude)||!float.IsFinite(t.lossyScale.sqrMagnitude)){invalid++;report.Add("INVALID_TRANSFORM "+PathOf(t));}}
  foreach(var r in roots.SelectMany(g=>g.GetComponentsInChildren<Renderer>(true)).Where(r=>r.enabled&&r.gameObject.activeInHierarchy&&(r is MeshRenderer||r is SkinnedMeshRenderer))){
   foreach(var m in r.sharedMaterials)if(!m||!m.shader||ShaderUtil.ShaderHasError(m.shader)){broken++;report.Add("BROKEN_MATERIAL "+PathOf(r.transform));}
   if(r is SkinnedMeshRenderer s&&s.sharedMesh){if(s.bones.Any(b=>!b)){broken++;report.Add("MISSING_BONES "+PathOf(s.transform));}if(s.localBounds.size.sqrMagnitude<.000001f){broken++;report.Add("EMPTY_SKIN_BOUNDS "+PathOf(s.transform));}}
  }
  var cameras=roots.SelectMany(r=>r.GetComponentsInChildren<Camera>(true)).Where(c=>c.enabled&&c.gameObject.activeInHierarchy).ToArray();var listeners=roots.SelectMany(r=>r.GetComponentsInChildren<AudioListener>(true)).Where(l=>l.enabled&&l.gameObject.activeInHierarchy).ToArray();
  report.Add("activeCameras="+cameras.Length+" activeListeners="+listeners.Length+" missingScripts="+missing+" brokenMaterialsOrSkins="+broken+" invalidTransforms="+invalid);
  report.Add("enabledScenes="+string.Join(",",EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path)));
  report.Add("activeTarget="+EditorUserBuildSettings.activeBuildTarget+" unity="+Application.unityVersion+" pipeline="+(UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline?"SRP":"Built-in"));
  File.WriteAllLines(Output+"Integrity.txt",report);if(missing+broken+invalid>0||listeners.Length!=1)throw new Exception("Scene integrity errors; see Integrity.txt");
 }
 static string PathOf(Transform t)=>t.parent?PathOf(t.parent)+"/"+t.name:t.name;
}
}
