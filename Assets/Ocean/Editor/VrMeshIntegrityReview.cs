using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
namespace Underwater.Editor {
public static class VrMeshIntegrityReview {
 const string Output="Renders/HandFishOctopus/";
 public static void Baseline(){Run("Before");}
 public static void Verify(){Run("After");}
 static float Stretch(Vector3[] rest,Vector3[] posed,int[] triangles){float worst=1;for(int i=0;i<triangles.Length;i+=3)for(int j=0;j<3;j++){int a=triangles[i+j],b=triangles[i+(j+1)%3];float original=Vector3.Distance(rest[a],rest[b]),now=Vector3.Distance(posed[a],posed[b]);if(original>.0001f&&now>.01f)worst=Mathf.Max(worst,now/original);}return worst;}
 static void Run(string label){
  Directory.CreateDirectory(Output);EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");var report=new System.Text.StringBuilder();
  var fishSource=Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None).First(f=>f.grabbable&&f.kind=="Blue tang");var rig=new GameObject("Glove shape review");rig.transform.position=new Vector3(900,2,0);var glove=ScubaGlove.Create(rig.transform,false);var skin=glove.GetComponentInChildren<SkinnedMeshRenderer>();var rest=skin.sharedMesh.vertices;var fish=Object.Instantiate(fishSource.gameObject,glove.GripAnchor.position,Quaternion.identity).GetComponent<SeaLife>();var ground=fish.GetComponent<ReefAnimalClearance>();if(ground)Object.DestroyImmediate(ground);var touch=fish.GetComponent<FishTouchBody>();glove.transform.rotation=Quaternion.FromToRotation(glove.GripAnchor.up,fish.transform.up)*glove.transform.rotation;glove.transform.position+=touch.PalmSupport(fish.transform.up)-glove.GripAnchor.position;fish.Grab(glove.GripAnchor);
  for(int i=0;i<40;i++){fish.StepHeld(1f/72,Time.time+i/72f);glove.Animate(0,1,1f/72,fish);glove.ResolveContact();}
  var mesh=new Mesh();skin.BakeMesh(mesh);float handStretch=Stretch(rest,mesh.vertices,mesh.triangles);report.AppendLine("Held glove max edge stretch="+handStretch+" vertices="+mesh.vertexCount);Capture(glove.GripAnchor.position,glove.GripAnchor.forward*.28f+glove.GripAnchor.up*.22f+glove.GripAnchor.right*.18f,label+"Glove");Object.DestroyImmediate(mesh);Object.DestroyImmediate(fish.gameObject);Object.DestroyImmediate(rig);
  var actor=Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None).Single(l=>l.kind=="Octopus");var crawl=actor.GetComponent<OctopusCrawlMotion>();var player=actor.GetComponentInChildren<Animation>();var octopus=player.GetComponentInChildren<SkinnedMeshRenderer>();player.clip.SampleAnimation(player.gameObject,0);var initial=OctopusRepairValidation.Points(octopus);crawl.Initialize();float worst=0;
  for(int phase=0;phase<8;phase++){
   var delta=actor.transform.forward*.08f;actor.transform.position+=delta;crawl.Step(delta);var points=OctopusRepairValidation.Points(octopus);float stretch=Stretch(initial,points,octopus.sharedMesh.triangles);worst=Mathf.Max(worst,stretch);report.AppendLine("Octopus phase="+phase+" max edge stretch="+stretch);
   if(phase%2==0){var bounds=new Bounds(points[0],Vector3.zero);foreach(var p in points)bounds.Encapsulate(p);Capture(bounds.center,new Vector3(3.4f,2.5f,3.4f),label+"Octopus"+phase);}
   if(phase==2){float ratio=0;int first=0,last=0;var triangles=octopus.sharedMesh.triangles;for(int k=0;k<triangles.Length;k+=3)for(int j=0;j<3;j++){int a=triangles[k+j],b=triangles[k+(j+1)%3];float length=Vector3.Distance(initial[a],initial[b]),now=Vector3.Distance(points[a],points[b]);if(length>.0001f&&now>.01f&&now/length>ratio){ratio=now/length;first=a;last=b;}}var weights=octopus.sharedMesh.boneWeights;foreach(int vertex in new[]{first,last}){var w=weights[vertex];report.AppendLine("Stretched vertex="+vertex+" world="+points[vertex]+" bones="+octopus.bones[w.boneIndex0].name+":"+w.weight0+","+octopus.bones[w.boneIndex1].name+":"+w.weight1+","+octopus.bones[w.boneIndex2].name+":"+w.weight2+","+octopus.bones[w.boneIndex3].name+":"+w.weight3);}}
  }
  report.AppendLine("Octopus maximum="+worst);File.WriteAllText(Output+label+"Integrity.txt",report.ToString());Debug.Log("VR_MESH_INTEGRITY "+label+"\n"+report);
 }
 public static void Inventory(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");typeof(QuestReefBuild).GetMethod("OptimizeScene",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,null);QualitySettings.lodBias=1.15f;var camera=Camera.main;var rt=new RenderTexture(1280,720,24){antiAliasing=4};camera.targetTexture=rt;camera.Render();var report=new System.Text.StringBuilder();
  camera.fieldOfView=90;foreach(var group in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None))if(ReefStableLod.UsesSmoothLod(group))ReefStableLod.ConfigureCoral(group);
  foreach(var detail in Object.FindObjectsByType<ReefFishDetail>(FindObjectsSortMode.None))detail.Select(camera.transform.position);camera.Render();
  var totals=new System.Collections.Generic.Dictionary<string,long>();foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r=>r.isVisible&&r.enabled)){
   var mesh=r is SkinnedMeshRenderer s?s.sharedMesh:r.GetComponent<MeshFilter>()?.sharedMesh;if(!mesh)continue;string category=r.GetComponentInParent<SeaLife>()?.kind??(r.name.StartsWith("Coral_")?"Batched coral":r.name.Contains("seagrass")||r.name.Contains("Grass")?"Grass":r.name.Contains("seabed")?"Seabed":r.GetComponentInParent<LODGroup>()?"LOD scenery":"Other scenery");if(r.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly)category="Shadow proxies";long count=0;for(int i=0;i<mesh.subMeshCount;i++)count+=(long)mesh.GetIndexCount(i)/3;totals[category]=totals.TryGetValue(category,out long previous)?previous+count:count;
  }foreach(var pair in totals.OrderByDescending(p=>p.Value))report.AppendLine("CATEGORY "+pair.Key+" triangles="+pair.Value);
  foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r=>r.isVisible&&r.enabled).Select(r=>(r,mesh:r is SkinnedMeshRenderer s?s.sharedMesh:r.GetComponent<MeshFilter>()?.sharedMesh)).Where(p=>p.mesh).OrderByDescending(p=>p.mesh.triangles.Length).Take(40))report.AppendLine(r.mesh.triangles.Length/3+" | "+r.r.name+" | "+r.mesh.name+" | distance="+Vector3.Distance(camera.transform.position,r.r.bounds.center));
  Directory.CreateDirectory(Output);File.WriteAllText(Output+"RenderInventory.txt",report.ToString());Debug.Log("REEF_RENDER_INVENTORY\n"+report);rt.Release();
 }
 static void Capture(Vector3 focus,Vector3 offset,string name){var camera=Camera.main;camera.transform.position=focus+offset;camera.transform.LookAt(focus);camera.fieldOfView=48;camera.nearClipPlane=.01f;var optics=camera.GetComponent<ReefOptics>();if(optics)optics.enabled=false;Object.FindFirstObjectByType<ReefAtmosphere>()?.Apply(camera);ReefCorrectionAudit.Capture(camera,Output+name+".png");}
}
}
