using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
[InitializeOnLoad]
public static class ReefLodLiveCheck {
 const string Key="ReefLodLiveCheck";static double began,next;static int samples,phaseChanges;static ReefFishDetail[] details;static float[] phases;static Camera review;static LODGroup target;static ReefDiagnosticExploration exploration;
 static ReefLodLiveCheck(){EditorApplication.playModeStateChanged+=State;}
 public static void Run(){EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");QuestReefBuild.OptimizeScene();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
 static void State(PlayModeStateChange state){if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){began=EditorApplication.timeSinceStartup;next=began+3;EditorApplication.update+=Check;}}
 static void Check(){try{
  if(EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+.2;
  if(details==null){exploration=new ReefDiagnosticExploration();details=UnityEngine.Object.FindObjectsByType<ReefFishDetail>(FindObjectsSortMode.None);phases=new float[details.Length];review=new GameObject("LOD diagnostic camera").AddComponent<Camera>();review.CopyFrom(Camera.main);review.enabled=false;target=UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).First(g=>ReefStableLod.IsCoral(g)&&g.lodCount>=3);}
  for(int i=0;i<details.Length;i++){var d=details[i];var source=d.GetComponent<Renderer>();var a=new MaterialPropertyBlock();source.GetPropertyBlock(a);float phase=a.GetFloat("_TailPhase");if(phase!=phases[i])phaseChanges++;phases[i]=phase;
   if(ReefLodAudit.MeshOf(source)!=d.full)throw new Exception("Original marine mesh swapped at runtime");
   foreach(var r in d.renderLevels.Skip(1)){var b=new MaterialPropertyBlock();r.GetPropertyBlock(b);foreach(string name in new[]{"_TailPhase","_TailAmplitude","_TurnBend","_StrokePhase","_CombTime","_CombPhase"})if(Mathf.Abs(a.GetFloat(name)-b.GetFloat(name))>.0001f)throw new Exception("LOD animation phase diverged: "+name);
    if(source is SkinnedMeshRenderer skin&&r is SkinnedMeshRenderer child)for(int shape=0;shape<skin.sharedMesh.blendShapeCount;shape++)if(Mathf.Abs(skin.GetBlendShapeWeight(shape)-child.GetBlendShapeWeight(shape))>.001f)throw new Exception("Blend shape pose diverged");
   }
  }
  var bounds=ReefStableLod.VisibleBounds(target);var ranges=ReefStableLod.Distances(target);float travel=(samples%40)/39f;if(samples%80>=40)travel=1-travel;float distance=bounds.extents.magnitude+Mathf.Lerp(ranges.x*.65f,ranges.y*1.1f,travel);review.transform.position=bounds.center+Vector3.back*distance;review.transform.LookAt(bounds.center);review.Render();samples++;
  if(EditorApplication.timeSinceStartup-began<22)return;if(phaseChanges<details.Length*3)throw new Exception("No animated marine samples observed");Directory.CreateDirectory("Renders/LodReview");File.WriteAllText("Renders/LodReview/Live.txt",$"PASS {details.Length} marine LOD render sets, {samples} live checks; {phaseChanges} advancing swim phases; original meshes stable; shader phases and blend-shape poses match across levels; reversible approach/retreat camera sweep rendered. Desktop Play mode, not physical stereo verification.\n");Debug.Log("LOD_LIVE_CHECK_PASSED samples="+samples);Finish(0);
 }catch(Exception e){Debug.LogException(e);Finish(1);}}
 static void Finish(int code){exploration?.Dispose();EditorApplication.update-=Check;SessionState.SetBool(Key,false);EditorApplication.Exit(code);}
}
}

