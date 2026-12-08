using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Underwater.Editor {
public static class LivingReefReview {
 public static void Run(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  Directory.CreateDirectory("Renders/LivingReefReview");var report=new StringBuilder();
  report.AppendLine("Editor checks only. Quest headset, stereo comfort and frame timing NOT verified.");
  foreach(var life in Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None)){
   if(life.kind.Contains("coral",StringComparison.OrdinalIgnoreCase)||life.kind=="Ray tail")continue;
   float radius=ReefSimulationRange.Radius(life.transform,24);
   if(radius<110)throw new Exception("Visible simulation cutoff: "+life.name);
   var animations=life.GetComponentsInChildren<Animation>();
   report.AppendLine($"CREATURE {life.name} kind={life.kind} wake={radius}m legacy={animations.Length} animators={life.GetComponentsInChildren<Animator>().Length} drivers={string.Join(",",life.GetComponents<MonoBehaviour>().Select(c=>c.GetType().Name))}");
   foreach(var animation in animations){
    if(!animation.clip)throw new Exception("Missing clip: "+life.name);
    var imported=animation.GetComponent<ReefImportedAnimation>();
    if(imported){imported.InitializePlayback();if(!imported.distanceClock)animation.cullingType=AnimationCullingType.AlwaysAnimate;}
    var skin=animation.GetComponentInChildren<SkinnedMeshRenderer>();
    if(!skin)continue;
    animation.clip.SampleAnimation(animation.gameObject,animation.clip.length*.13f);var before=skin.bones.Select(b=>b.localRotation).ToArray();
    animation.clip.SampleAnimation(animation.gameObject,animation.clip.length*.43f);
    float delta=skin.bones.Select((b,i)=>Quaternion.Angle(before[i],b.localRotation)).DefaultIfEmpty().Max();
    report.AppendLine($"  clip={animation.clip.name} boneDelta={delta:F4} culling={animation.cullingType} custom={life.GetComponent<OctopusCrawlMotion>()!=null||life.GetComponent<CurledMorayEncounter>()!=null}");
   }
  }
  // Reopen to discard clip sampling before exercising the custom octopus solver.
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  foreach(var crawl in Object.FindObjectsByType<OctopusCrawlMotion>(FindObjectsSortMode.None)){
   crawl.Initialize();var bones=crawl.player.GetComponentsInChildren<Transform>();var before=bones.Select(b=>b.localRotation).ToArray();
   var encounter=crawl.GetComponent<ReefEncounter>();var viewer=crawl.transform.position+Vector3.back*40;
   for(int frame=0;frame<60;frame++)encounter.StepViewer(1f/30,viewer,viewer,viewer);
   float delta=bones.Select((b,i)=>Quaternion.Angle(before[i],b.localRotation)).Max();
   if(delta<.1f)throw new Exception("Octopus full motion stalled with viewer at 40 m");
   if(crawl.GetComponentsInChildren<LODGroup>().Any(g=>g.enabled))throw new Exception("Octopus still has active LOD");
   report.AppendLine($"OCTOPUS {crawl.name} fullMotionAt40mBoneDelta={delta:F3} activeLOD=false");
  }
  HandContactRevision.Validate();
  var sources=Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None).Where(f=>f.grabbable&&!f.danger&&!f.observationOnly).ToArray();int cases=0;
  foreach(var source in sources)foreach(bool left in new[]{true,false}){
   var rig=new GameObject("Individual grip review");rig.transform.position=new Vector3(900,2,0);
   var glove=ScubaGlove.Create(rig.transform,left);var fish=Object.Instantiate(source.gameObject,rig.transform.position,Quaternion.identity).GetComponent<SeaLife>();
   try{
    var clearance=fish.GetComponent<ReefAnimalClearance>();if(clearance)Object.DestroyImmediate(clearance);
    var body=fish.GetComponent<FishTouchBody>();if(!body)throw new Exception("Missing fish contact: "+source.name);
    glove.transform.position+=body.PalmSupport(glove.GripAnchor.up)-glove.GripAnchor.position;fish.Grab(glove.GripAnchor);
    for(int i=0;i<36;i++){fish.StepHeld(1f/72,Time.time+i/72f);glove.Animate(0,1,1f/72,fish);glove.ResolveContact();}
    ContactFitValidation.AssertIntact(glove);
    if(glove.PenetratingVertices(body)>glove.PenetratingVertices(body,false))throw new Exception("Contact fitting increases penetration: "+source.kind);
    float gap=Vector3.Distance(fish.HeldContactPosition,glove.GripAnchor.position);if(gap>.012f)throw new Exception("Palm gap "+source.name+" "+gap);
    report.AppendLine($"GRIP {source.name} kind={source.kind} left={left} anchor={fish.HeldSnapName} thickness={fish.HeldThickness:F3} gap={gap:F5} fingerPenetrations={glove.PenetratingVertices(body,true,true)} penetratingVertices={glove.PenetratingVertices(body)} unfittedPenetratingVertices={glove.PenetratingVertices(body,false)}");
    fish.Release();glove.Animate(0,0,1);glove.ResolveContact();ContactFitValidation.AssertIntact(glove);cases++;
   }finally{Object.DestroyImmediate(fish.gameObject);Object.DestroyImmediate(rig);}
  }
  report.AppendLine("Individual grip cases="+cases);
  File.WriteAllText("Renders/LivingReefReview/Validation.txt",report.ToString());
  HandContactRevision.Capture();
  Debug.Log("LIVING_REEF_REVIEW_PASSED individualGrips="+cases);
 }
}
}
