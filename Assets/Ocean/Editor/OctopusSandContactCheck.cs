using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Underwater.Editor {
public static class OctopusSandContactCheck {
 static readonly RaycastHit[] hits=new RaycastHit[32];
 static float Floor(Vector3 p){
  int count=Physics.RaycastNonAlloc(p+Vector3.up*2,Vector3.down,hits,6,ReefSphereBody.SolidMask,QueryTriggerInteraction.Ignore);float floor=float.NegativeInfinity;
  for(int i=0;i<count;i++){var mesh=hits[i].collider as MeshCollider;if(mesh&&mesh.sharedMesh&&mesh.sharedMesh.name.IndexOf("seabed",StringComparison.OrdinalIgnoreCase)>=0)floor=Mathf.Max(floor,hits[i].point.y);}
  if(float.IsInfinity(floor))throw new Exception("No seabed beneath octopus");return floor;
 }
 public static void Run(){
  const string output="Renders/OctopusSandContact/";Directory.CreateDirectory(output);var report=new StringBuilder();
  foreach(float dt in new[]{1f/30,1f/72}){
   EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");Physics.SyncTransforms();
   var actor=UnityEngine.Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None).Single(a=>a.kind=="Octopus");var travel=actor.GetComponent<OctopusTravel>();travel.Initialize();var crawl=actor.GetComponent<OctopusCrawlMotion>();var skin=crawl.player.GetComponentInChildren<SkinnedMeshRenderer>();var ground=actor.GetComponent<OctopusGroundClearance>();var weights=skin.sharedMesh.boneWeights;var bones=skin.bones;
   float worstPenetration=0,worstBody=0,worstArm=0;int checks=0;
   for(int frame=0;frame<26/dt;frame++){
    travel.Step(dt,actor.transform.position+Vector3.right*5,5);if(frame%Mathf.RoundToInt(2f/dt)!=0)continue;
    var points=OctopusRepairValidation.Points(skin);var gaps=Enumerable.Repeat(float.PositiveInfinity,bones.Length).ToArray();
    // Compare every visible vertex against the actual collision triangles;
    // a conservative terrain-cell maximum does not measure a visible air gap.
    for(int v=0;v<points.Length;v++){int bone=weights[v].boneIndex0;float gap=points[v].y-Floor(points[v]);gaps[bone]=Mathf.Min(gaps[bone],gap);}
    var arms=Enumerable.Repeat(float.PositiveInfinity,8).ToArray();float body=float.PositiveInfinity,mantle=float.PositiveInfinity;
    for(int i=0;i<bones.Length;i++){
     if(float.IsInfinity(gaps[i]))continue;float gap=gaps[i];worstPenetration=Mathf.Min(worstPenetration,gap);
     string name=bones[i].name;if(!name.Contains("Leg"))body=Mathf.Min(body,gap);
     if(name=="C_Head2_jnt"||name=="C_Head3_jnt"||name=="C_HeadEnd_jnt")mantle=Mathf.Min(mantle,gap);
     if(name.StartsWith("L_LegA_jnt2.")&&int.TryParse(name.Substring(name.LastIndexOf('.')+1),out int index)&&index>=1&&index<=48)arms[(index-1)/6]=Mathf.Min(arms[(index-1)/6],gap);
    }
    worstBody=Mathf.Max(worstBody,body);int touching=arms.Count(g=>g<=.035f);worstArm=Mathf.Max(worstArm,arms.Max());checks++;
    report.AppendLine("dt="+dt.ToString("F4")+" t="+(frame*dt).ToString("F1")+" bodyGap="+body.ToString("F4")+" mantleGap="+mantle.ToString("F4")+" armGaps="+string.Join(",",arms.Select(g=>g.ToString("F3")))+" touching="+touching+" resting="+travel.Resting);
    if(body>.035f||mantle>.035f||touching<4||worstPenetration<-.015f)throw new Exception("Contact failed: "+report.ToString().Split('\n').Reverse().Skip(1).First()+" worstPenetration="+worstPenetration);
    if(dt>.03f&&(frame==0||Mathf.Abs(frame*dt-8)<dt)){
     var camera=Camera.main;var bounds=skin.bounds;var focus=new Vector3(bounds.center.x,Floor(bounds.center)+.12f,bounds.center.z);camera.transform.position=focus+new Vector3(3,.5f,4);camera.transform.LookAt(focus);camera.fieldOfView=45;var optics=camera.GetComponent<ReefOptics>();if(optics)optics.enabled=false;UnityEngine.Object.FindFirstObjectByType<ReefAtmosphere>()?.Apply(camera);ReefCorrectionAudit.Capture(camera,output+"Side_"+(frame==0?"Start":"Moving")+".png");
    }
   }
   if(travel.Travelled<1)throw new Exception("Contact correction stopped the crawl");
   report.AppendLine("PASS dt="+dt+" travel="+travel.Travelled+" checks="+checks+" maximum body gap="+worstBody+" minimum skin gap="+worstPenetration+" maximum per-arm gap="+worstArm);
  }
  var material=Resources.Load<Material>("TropicalDiveGlove");if(!material||material.GetColor("_BackColor")!=material.GetColor("_PalmColor"))throw new Exception("Glove back is not blue like palm");
  if(ShaderUtil.ShaderHasError(material.shader))throw new Exception("Glove shader compilation failed");
  var stage=new GameObject("Temporary glove material review");stage.transform.position=Vector3.right*900;
  for(int i=0;i<2;i++){var hand=ScubaGlove.Create(stage.transform,i==0);var visual=hand.GetComponentInChildren<SkinnedMeshRenderer>().transform;visual.rotation=Quaternion.Euler(i==0?0:180,0,0);visual.position=stage.transform.position+Vector3.right*(i==0?-.13f:.13f);}
  var gloveCamera=new GameObject("Temporary glove review camera").AddComponent<Camera>();gloveCamera.orthographic=true;gloveCamera.orthographicSize=.25f;gloveCamera.nearClipPlane=.01f;gloveCamera.farClipPlane=3;gloveCamera.transform.position=stage.transform.position+Vector3.up;gloveCamera.transform.LookAt(stage.transform.position,Vector3.forward);gloveCamera.clearFlags=CameraClearFlags.SolidColor;gloveCamera.backgroundColor=new Color(.04f,.06f,.08f);RenderSettings.fog=false;ReefCorrectionAudit.Capture(gloveCamera,output+"BlueGloveBackAndPalm.png");UnityEngine.Object.DestroyImmediate(stage);UnityEngine.Object.DestroyImmediate(gloveCamera.gameObject);
  File.WriteAllText(output+"Validation.txt",report.ToString());Debug.Log("OCTOPUS_SAND_CONTACT_PASS\n"+report);
 }
}
}
