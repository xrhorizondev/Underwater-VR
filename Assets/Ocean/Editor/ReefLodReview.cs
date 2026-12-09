using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
public static class ReefLodReview {
 public static bool SupportsFade(Shader s)=>s&&(s.name=="Standard"||s.name=="Underwater/Marine Eyes"||s.name=="Underwater/Marine Eyes Transparent"||s.name=="Underwater/Reef Surface"||s.name=="Underwater/Quest Reef"||s.name=="Underwater/Seagrass"||s.name=="Underwater/Living Fish Skin"||s.name=="Underwater/Imported Marine Skin"||s.name=="Underwater/Octopus Skin"||s.name=="Underwater/Rigged Ray Skin"||s.name=="Underwater/Reference Comb Tissue"||s.name=="Underwater/Tripo Moray PBR"||s.name=="Underwater/Moray Mouth Lining");
 public static void ApplyGroups(){
  FeaturedCreatureFullDetail.Apply();
  int removed=0,retained=0;foreach(var group in UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)){
   var levels=group.GetLODs();if(levels.Length==0)continue;
   long full=levels[0].renderers.Where(r=>r&&r.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly).Sum(r=>ReefLodAudit.Triangles(ReefLodAudit.MeshOf(r)));
   long far=levels[levels.Length-1].renderers.Where(r=>r&&r.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly).Sum(r=>ReefLodAudit.Triangles(ReefLodAudit.MeshOf(r)));
   bool marine=group.GetComponent<ReefFishDetail>();bool worthwhile=marine||ReefStableLod.IsGrass(group)||full>=1200&&far<full*.8f&&full-far>=500;
   if(!worthwhile){var originals=new System.Collections.Generic.HashSet<Renderer>(levels[0].renderers);group.ForceLOD(-1);foreach(var r in levels.SelectMany(l=>l.renderers).Where(r=>r))if(!originals.Contains(r))r.enabled=false;var stable=group.GetComponent<ReefStableLod>();if(stable)UnityEngine.Object.DestroyImmediate(stable);UnityEngine.Object.DestroyImmediate(group);removed++;continue;}
   var control=group.GetComponent<ReefStableLod>();if(!control)control=group.gameObject.AddComponent<ReefStableLod>();control.distanceDriven=false;
   if(!marine)control.detailDistances=ReefStableLod.RecommendedDistances(group);
   ReefStableLod.ConfigureCoral(group);retained++;
  }
  Debug.Log($"LOD_SELECTIVE_GROUPS retained={retained} removedNegligibleSavings={removed}");
 }
 public static void Validate(){
  var report=new StringBuilder();int count=0;foreach(var group in UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)){
   var levels=group.GetLODs();if(group.fadeMode!=LODFadeMode.CrossFade||group.animateCrossFading)throw new Exception("Hard LOD switch: "+group.name);
   for(int i=0;i<levels.Length;i++){if(levels[i].fadeTransitionWidth<=0||i>0&&levels[i].screenRelativeTransitionHeight>=levels[i-1].screenRelativeTransitionHeight)throw new Exception("Invalid fade/order: "+group.name);foreach(var r in levels[i].renderers.Where(r=>r&&r.enabled))foreach(var m in r.sharedMaterials)if(!m||!SupportsFade(m.shader))throw new Exception("Unsupported LOD shader: "+group.name+" "+(m?m.shader.name:"missing"));}
   var d=ReefStableLod.Distances(group);report.AppendLine(group.name+" levels="+levels.Length+" surfaceDistances="+d+" spatialFade=20%");count++;
  }
  foreach(var detail in UnityEngine.Object.FindObjectsByType<ReefFishDetail>(FindObjectsSortMode.None)){
   var source=detail.GetComponent<Renderer>();var levels=detail.GetComponent<LODGroup>().GetLODs();foreach(var r in levels.SelectMany(l=>l.renderers)){
    if(r.transform!=source.transform&&(r.transform.localPosition!=Vector3.zero||r.transform.localRotation!=Quaternion.identity||r.transform.localScale!=Vector3.one))throw new Exception("Marine LOD transform mismatch");
    if(!r.sharedMaterials.SequenceEqual(source.sharedMaterials))throw new Exception("Marine LOD material mismatch");
    var mesh=ReefLodAudit.MeshOf(r);if(mesh.subMeshCount!=detail.full.subMeshCount)throw new Exception("Material slots lost in simplification");
    if(source is SkinnedMeshRenderer skin&&r is SkinnedMeshRenderer target){if(!target.bones.SequenceEqual(skin.bones)||target.rootBone!=skin.rootBone||mesh.blendShapeCount!=detail.full.blendShapeCount)throw new Exception("Marine skeleton/shape mismatch");}
   }
  }
  foreach(string name in new[]{"Underwater/Quest Reef","Underwater/Seagrass","Underwater/Living Fish Skin","Underwater/Reference Comb Tissue","Underwater/Imported Marine Skin","Underwater/Octopus Skin","Underwater/Rigged Ray Skin","Underwater/Tropical Dive Glove"}){var shader=Shader.Find(name);if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Shader compile error: "+name);}
  Directory.CreateDirectory("Renders/LodReview");File.WriteAllText("Renders/LodReview/Groups.txt",report.ToString());Debug.Log("LOD_REVIEW_VALIDATED groups="+count+" transformsMaterialsSkeletonsPreserved=true");
 }
 public static void Prepare(){PlayerSettings.meshDeformation=MeshDeformation.GPUBatched;ApplyAuthored();RenderCheck();}
 public static void ApplyAuthored(){
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");ApplyGroups();FishDistanceMesh.Install();ApplyGroups();Validate();
  const string folder="Assets/UnderwaterArt/SelectiveLod";if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/UnderwaterArt","SelectiveLod");
  int index=0;foreach(var detail in UnityEngine.Object.FindObjectsByType<ReefFishDetail>(FindObjectsSortMode.None))foreach(var mesh in new[]{detail.medium,detail.distant})if(mesh&&!EditorUtility.IsPersistent(mesh))AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(folder+"/Marine_"+(index++)+".asset"));
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);ReefLodAudit.Inventory("AuthoredAfter");Debug.Log("LOD_AUTHORED_APPLIED generatedMeshes="+index);
 }
 public static void RenderCheck(){
  Directory.CreateDirectory("Renders/LodReview");Directory.CreateDirectory("Renders/DolphinLodFollowup");
  typeof(ReefFeedbackValidation).GetMethod("Coverage",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,null);
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");QuestReefBuild.OptimizeScene();Validate();
  var camera=Camera.main;camera.fieldOfView=80;camera.aspect=1.5f;foreach(var g in UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None))ReefStableLod.ConfigureCoral(g);
  var target=UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(g=>ReefStableLod.IsCoral(g)&&g.lodCount>=3).OrderBy(g=>(g.transform.position-camera.transform.position).sqrMagnitude).First();
  var b=ReefStableLod.VisibleBounds(target);var ranges=ReefStableLod.Distances(target);foreach(float fraction in new[]{.75f,.85f,.95f,1.05f}){camera.transform.position=b.center+new Vector3(0,.15f,-1).normalized*(b.extents.magnitude+ranges.x*fraction);camera.transform.LookAt(b.center);ReefCorrectionAudit.Capture(camera,"Renders/LodReview/Coral_"+fraction.ToString("F2")+".png");}
  EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);var root=new GameObject("Glove review");var left=ScubaGlove.Create(root.transform,true);var right=ScubaGlove.Create(root.transform,false);left.transform.position=new Vector3(-.09f,0,0);right.transform.position=new Vector3(.09f,0,0);left.transform.rotation=Quaternion.Euler(0,90,0);right.transform.rotation=Quaternion.Euler(0,-90,0);
  camera=new GameObject("Review camera").AddComponent<Camera>();camera.transform.position=new Vector3(0,-.06f,.45f);camera.transform.LookAt(new Vector3(0,-.06f,0));camera.nearClipPlane=.01f;camera.fieldOfView=55;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.035f,.075f,.10f);RenderSettings.ambientLight=Color.gray;var light=new GameObject("Review light").AddComponent<Light>();light.type=LightType.Directional;light.transform.rotation=Quaternion.Euler(40,-30,0);ReefCorrectionAudit.Capture(camera,"Renders/LodReview/Gloves.png");Debug.Log("LOD_RENDER_CHECK_PASSED");
 } public static void ViewBudget(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");QuestReefBuild.OptimizeScene();Validate();
  var camera=new GameObject("LOD view audit").AddComponent<Camera>();camera.CopyFrom(Camera.main);camera.enabled=false;var groups=UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None);var levels=groups.Select(g=>g.GetLODs()).ToArray();var members=new System.Collections.Generic.HashSet<Renderer>(levels.SelectMany(a=>a).SelectMany(l=>l.renderers).Where(r=>r));var other=UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r=>r.enabled&&!members.Contains(r)&&r.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly&&ReefLodAudit.MeshOf(r)).ToArray();
  var costs=new System.Collections.Generic.Dictionary<Renderer,long>();foreach(var r in members.Concat(other).Distinct())costs[r]=r.enabled&&r.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly?ReefLodAudit.Triangles(ReefLodAudit.MeshOf(r)):0;
  var text=new StringBuilder("habitat,yaw,fullDetailTriangles,selectedTrianglesIncludingFades\n");long totalFull=0,totalSelected=0;int views=0;
  for(int zone=0;zone<OceanWorld.Centers.Length;zone++)for(int yaw=0;yaw<360;yaw+=45){camera.transform.SetPositionAndRotation(OceanWorld.Centers[zone]+Vector3.up*1.6f,Quaternion.Euler(0,yaw,0));var planes=GeometryUtility.CalculateFrustumPlanes(camera);long full=0,selected=0;foreach(var r in other)if(GeometryUtility.TestPlanesAABB(planes,r.bounds))full+=costs[r];selected=full;
   for(int i=0;i<groups.Length;i++){var g=groups[i];var scale=g.transform.lossyScale;float size=g.size*Mathf.Max(Mathf.Abs(scale.x),Mathf.Max(Mathf.Abs(scale.y),Mathf.Abs(scale.z))),distance=Vector3.Distance(camera.transform.position,g.transform.TransformPoint(g.localReferencePoint));float height=size*ReefStableLod.CoralProjectionFactor(camera)/(2*Mathf.Max(.001f,distance));
    foreach(var r in levels[i][0].renderers.Where(r=>r&&GeometryUtility.TestPlanesAABB(planes,r.bounds)))full+=costs[r];
    for(int j=0;j<levels[i].Length;j++)if(height>=levels[i][j].screenRelativeTransitionHeight){foreach(var r in levels[i][j].renderers.Where(r=>r&&GeometryUtility.TestPlanesAABB(planes,r.bounds)))selected+=costs[r];float upper=j==0?1:levels[i][j-1].screenRelativeTransitionHeight,start=levels[i][j].screenRelativeTransitionHeight+(upper-levels[i][j].screenRelativeTransitionHeight)*levels[i][j].fadeTransitionWidth;if(j+1<levels[i].Length&&height<=start)foreach(var r in levels[i][j+1].renderers.Where(r=>r&&GeometryUtility.TestPlanesAABB(planes,r.bounds)))selected+=costs[r];break;}
   }text.AppendLine($"{zone},{yaw},{full},{selected}");totalFull+=full;totalSelected+=selected;views++;
  }
  Directory.CreateDirectory("Renders/LodReview");File.WriteAllText("Renders/LodReview/ViewBudget.csv",text.ToString());File.WriteAllText("Renders/LodReview/ViewBudget.txt",$"{views} habitat views, single-camera frustum triangle estimate including both meshes in fade bands; shadows and occlusion excluded. Full={totalFull}, selected={totalSelected}, reduction={1-(double)totalSelected/totalFull:P1}. This is not measured headset GPU time.\n");Debug.Log("LOD_VIEW_BUDGET_COMPLETE views="+views);
 } public static void Appearance(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");QuestReefBuild.OptimizeScene();var text=new StringBuilder("group,level,centreShiftRatio,sizeChangeRatio,materialMismatch\n");int issues=0;
  foreach(var g in UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)){
   var levels=g.GetLODs();var original=ReefStableLod.VisibleBounds(g);var materials=levels[0].renderers.Where(r=>r&&r.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly).SelectMany(r=>r.sharedMaterials).Distinct().ToArray();
   for(int i=1;i<levels.Length;i++){bool first=true;Bounds b=default;foreach(var r in levels[i].renderers.Where(r=>r&&r.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly)){if(first){b=r.bounds;first=false;}else b.Encapsulate(r.bounds);}if(first)continue;float shift=Vector3.Distance(b.center,original.center)/Mathf.Max(.001f,original.size.magnitude),size=(b.size-original.size).magnitude/Mathf.Max(.001f,original.size.magnitude);bool mismatch=levels[i].renderers.Where(r=>r&&r.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly).SelectMany(r=>r.sharedMaterials).Any(m=>!materials.Contains(m));text.AppendLine($"\"{g.name}\",{i},{shift:F5},{size:F5},{mismatch}");if(shift>.05f||size>.2f||mismatch)issues++;}
  }
  Directory.CreateDirectory("Renders/LodReview");File.WriteAllText("Renders/LodReview/Appearance.csv",text.ToString());Debug.Log("LOD_APPEARANCE flagged="+issues);
 } public static void CheckBuildScene(){EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");QuestReefBuild.OptimizeScene();Validate();ReefLodAudit.Inventory("After");}
}
}
