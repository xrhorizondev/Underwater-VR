using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Underwater.Editor {
// Run in an isolated project: captures real Play mode frames without saving the scene.
[InitializeOnLoad]
public static class CoralLodPlayModeCheck {
 const string Key="CoralLodPlayModeCheck";
 static Camera review;static LODGroup[] groups;static LODGroup target;
 static double next;static int sample;static readonly float[] distances={5,8,12,16,24,36};
 static readonly StringBuilder report=new StringBuilder();
 static string Output=>"Renders/CoralDistancePlayMode/";
 static CoralLodPlayModeCheck(){EditorApplication.playModeStateChanged+=State;}
 public static void Run(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  if(Environment.GetCommandLineArgs().Contains("-coralQuest"))
   typeof(QuestReefBuild).GetMethod("OptimizeScene",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,null);
  Camera.main.fieldOfView=90;
  SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;
 }
 static void State(PlayModeStateChange state){
  if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Key,false))return;
  next=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Check;
 }
 static long Triangles(Renderer[] renderers){long n=0;foreach(var r in renderers){if(!r)continue;var f=r.GetComponent<MeshFilter>();if(f&&f.sharedMesh)for(int i=0;i<f.sharedMesh.subMeshCount;i++)n+=(long)f.sharedMesh.GetIndexCount(i)/3;}return n;}
 static float Size(LODGroup g){var s=g.transform.lossyScale;return g.size*Mathf.Max(Mathf.Abs(s.x),Mathf.Abs(s.y),Mathf.Abs(s.z));}
 static int Selected(LODGroup g,Camera c){float height=Size(g)*QualitySettings.lodBias/(2*Mathf.Max(.01f,Vector3.Distance(c.transform.position,g.transform.TransformPoint(g.localReferencePoint)))*Mathf.Tan(c.fieldOfView*Mathf.Deg2Rad*.5f));var levels=g.GetLODs();for(int i=0;i<levels.Length;i++)if(height>=levels[i].screenRelativeTransitionHeight)return i;return -1;}
 static void Check(){try{
  if(EditorApplication.timeSinceStartup<next)return;
  if(!review){
   Directory.CreateDirectory(Output);groups=UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(ReefStableLod.IsCoral).ToArray();
   var source=Camera.main;target=groups.Where(g=>g.name.StartsWith("Scanned ")&&g.GetLODs().Length>=3).OrderBy(g=>(g.transform.position-source.transform.position).sqrMagnitude).First();
   // This review camera is separate from the diver rig and does not move the player.
   review=new GameObject("Coral distance review camera").AddComponent<Camera>();review.CopyFrom(source);review.enabled=false;review.fieldOfView=90;review.aspect=1.4f;
   report.AppendLine("Play mode; projection FOV=90; lodBias="+QualitySettings.lodBias+"; target="+target.name+"; groups="+groups.Length);
  }
  if(sample<distances.Length){
   var focus=target.transform.TransformPoint(target.localReferencePoint);review.transform.position=focus+new Vector3(0,.12f,-1).normalized*distances[sample];review.transform.LookAt(focus);
   UnityEngine.Object.FindFirstObjectByType<ReefAtmosphere>()?.Apply(review);
   ReefCorrectionAudit.Capture(review,Output+"Coral_"+distances[sample]+"m.png");
   int level=Selected(target,review);report.AppendLine(distances[sample]+"m: LOD"+level+" triangles="+(level<0?0:Triangles(target.GetLODs()[level].renderers)));
   sample++;next=EditorApplication.timeSinceStartup+.2;return;
  }
  if(Environment.GetCommandLineArgs().Contains("-coralAssertRanges")){
   var main=Camera.main;float originalBias=QualitySettings.lodBias,originalFov=main.fieldOfView;
   foreach(float bias in new[]{.4f,1.15f,2f})foreach(float fov in new[]{64f,90f,110f}){
    QualitySettings.lodBias=bias;main.fieldOfView=fov;
    foreach(var g in groups){ReefStableLod.ConfigureCoral(g);var levels=g.GetLODs();float size=Size(g),factor=ReefStableLod.CoralProjectionFactor(main);
     for(int i=1;i<levels.Length;i++)if(levels[i].screenRelativeTransitionHeight>=levels[i-1].screenRelativeTransitionHeight)throw new Exception("LOD ordering: "+g.name);
     if(levels.Length<2)continue;
     var ranges=ReefStableLod.Distances(g);float near=ranges.x*.8f;
     float height=size*factor/(2*(near+size*.5f));float start=levels[0].screenRelativeTransitionHeight+(1-levels[0].screenRelativeTransitionHeight)*levels[0].fadeTransitionWidth;
     if(height<=start)throw new Exception("Full detail lost before near blend, bias="+bias+" fov="+fov+" group="+g.name);
     if(levels.Length>=3&&size*factor/(2*(ranges.y*.8f+size*.5f))<levels[1].screenRelativeTransitionHeight)throw new Exception("Middle detail lost before its blend: "+g.name);
    }
   }
   QualitySettings.lodBias=originalBias;main.fieldOfView=originalFov;foreach(var g in groups)ReefStableLod.ConfigureCoral(g);
   report.AppendLine("PASS: full and middle detail before their configured transition bands across 3 quality biases and 3 FOVs; strict LOD ordering.");
  }
  long fullSum=0,selectedSum=0,peakFull=0,peakSelected=0;
  foreach(var center in OceanWorld.Centers)for(int yaw=0;yaw<360;yaw+=45){
   review.transform.SetPositionAndRotation(center+Vector3.up*1.6f,Quaternion.Euler(0,yaw,0));review.aspect=1;var planes=GeometryUtility.CalculateFrustumPlanes(review);long full=0,selected=0;
   foreach(var g in groups){var levels=g.GetLODs();if(!levels[0].renderers.Any(r=>r&&GeometryUtility.TestPlanesAABB(planes,r.bounds)))continue;full+=Triangles(levels[0].renderers);int i=Selected(g,review);if(i>=0){selected+=Triangles(levels[i].renderers);if(i+1<levels.Length&&ReefStableLod.NeedsCoralFade(levels,Size(g)*QualitySettings.lodBias/(2*Mathf.Max(.01f,Vector3.Distance(review.transform.position,g.transform.TransformPoint(g.localReferencePoint))))))selected+=Triangles(levels[i+1].renderers);}}
   fullSum+=full;selectedSum+=selected;peakFull=Math.Max(peakFull,full);peakSelected=Math.Max(peakSelected,selected);
  }
  report.AppendLine("64 habitat views; conservative geometry estimate, not headset FPS: full="+fullSum+" selected="+selectedSum+" reduction="+(1-(double)selectedSum/fullSum).ToString("P1")+" peakFull="+peakFull+" peakSelected="+peakSelected);
  if(selectedSum>=fullSum*.8)throw new Exception("Insufficient distant geometry reduction");
  File.WriteAllText(Output+"Validation.txt",report.ToString());Debug.Log("CORAL_DISTANCE_PLAYMODE_PASS\n"+report);Finish(0);
 }catch(Exception e){Debug.LogException(e);Finish(1);}}
 static void Finish(int code){EditorApplication.update-=Check;SessionState.SetBool(Key,false);EditorApplication.Exit(code);}
}
}
