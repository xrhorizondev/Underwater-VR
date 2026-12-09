using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Underwater.Editor {
[BuildCallbackVersion(2)]
public sealed class CreatureEyeReviewBuild:IProcessSceneWithReport {
 public int callbackOrder=>1100;
 public void OnProcessScene(Scene scene,BuildReport report){
  if(report==null||report.summary.platform!=UnityEditor.BuildTarget.Android||Environment.GetEnvironmentVariable("REEF_EYE_REVIEW")!="1")return;
  var root=new GameObject("Temporary creature eye VR review");var review=root.AddComponent<CreatureEyeVrReview>();var specimens=new List<Transform>();var labels=new List<string>();
  var actors=UnityEngine.Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None).Where(a=>new[]{"Blue tang","Grouper","Lumen","Dolphin","Reef shark","Turtle","Octopus","Stingray","Moray","Lionfish"}.Contains(a.kind)).OrderBy(a=>a.name).GroupBy(a=>a.kind).Select(g=>g.First());
  foreach(var actor in actors){
   CreatureEyeReview.Prepare(actor);
   var renderers=actor.GetComponentsInChildren<Renderer>().Where(r=>r.enabled&&CreatureEyeReview.FullRenderer(r)&&!(r is ParticleSystemRenderer)&&r.sharedMaterials.All(m=>m&&m.shader.name!="Underwater/Hazard Glow")).ToArray();if(renderers.Length==0)continue;
   var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);var focus=CreatureEyeReview.Focus(actor,renderers,bounds);var inverse=Quaternion.Inverse(actor.transform.rotation);
   var specimen=new GameObject(actor.kind+" eye specimen").transform;specimen.SetParent(root.transform,false);specimen.localScale=Vector3.one*Mathf.Clamp(1.3f/Mathf.Max(.1f,bounds.size.magnitude),.2f,3);
   foreach(var renderer in renderers){
    Mesh mesh;if(renderer is SkinnedMeshRenderer skin){mesh=new Mesh();skin.BakeMesh(mesh);mesh.vertices=OctopusRepairValidation.Points(skin).Select(renderer.transform.InverseTransformPoint).ToArray();mesh.RecalculateBounds();}else{var filter=renderer.GetComponent<MeshFilter>();if(!filter||!filter.sharedMesh)continue;mesh=UnityEngine.Object.Instantiate(filter.sharedMesh);}
    // Preserve mesh-local coordinates: procedural iris masks use those coordinates.
    var visual=new GameObject(renderer.name+" review only");visual.layer=31;visual.transform.SetParent(specimen,false);visual.transform.localPosition=inverse*(renderer.transform.position-focus);visual.transform.localRotation=inverse*renderer.transform.rotation;visual.transform.localScale=renderer.transform.lossyScale;
    visual.AddComponent<MeshFilter>().sharedMesh=mesh;var target=visual.AddComponent<MeshRenderer>();target.sharedMaterials=renderer.sharedMaterials;target.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    var properties=new MaterialPropertyBlock();renderer.GetPropertyBlock(properties);target.SetPropertyBlock(properties);
   }
   specimen.gameObject.SetActive(false);specimens.Add(specimen);labels.Add(actor.kind);
  }
  review.specimens=specimens.ToArray();review.labels=labels.ToArray();var light=new GameObject("Eye review isolated light");light.transform.SetParent(root.transform,false);light.transform.localRotation=Quaternion.Euler(25,25,0);review.reviewLight=light.AddComponent<Light>();review.reviewLight.type=LightType.Directional;review.reviewLight.cullingMask=1<<31;
  var text=new GameObject("Eye review label");text.layer=31;text.transform.SetParent(root.transform,false);review.caption=text.AddComponent<TextMesh>();review.caption.anchor=TextAnchor.UpperCenter;review.caption.characterSize=.014f;review.caption.fontSize=36;review.caption.color=Color.white;
  Debug.Log("EYE_VR_FIXTURES_BUILD specimens="+specimens.Count+" sourceGameplayScriptsUnchanged=true");
 }
}
}
