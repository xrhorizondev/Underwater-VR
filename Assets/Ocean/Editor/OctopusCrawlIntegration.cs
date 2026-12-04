using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
public static class OctopusCrawlIntegration {
 const string Scene="Assets/Scenes/Underwater_Realistic.unity",Model="Assets/UnderwaterArt/OctopusCrawl/OctopusCrawl.fbx",Output="Renders/OctopusCrawlUnity/";
 static SeaLife Actor()=>UnityEngine.Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None).Single(a=>a.kind=="Octopus");
 public static void Inspect(){
  EditorSceneManager.OpenScene(Scene);var actor=Actor();var crawl=actor.GetComponent<OctopusCrawlMotion>();var skin=actor.transform.Find("Prepared animated model").GetComponentInChildren<SkinnedMeshRenderer>();var log=new System.Text.StringBuilder();
  void Dump(string stage){var points=OctopusRepairValidation.Points(skin);var b=new Bounds(points[0],Vector3.zero);foreach(var p in points)b.Encapsulate(p);log.AppendLine(stage+" actor="+actor.transform.position+" bounds="+b+" renderer="+skin.bounds);foreach(var t in skin.GetComponentsInParent<Transform>())log.AppendLine(t.name+" pos="+t.position+" localScale="+t.localScale+" lossy="+t.lossyScale);foreach(var t in skin.bones.Take(20))log.AppendLine(t.name+" pos="+t.position+" scale="+t.lossyScale);}
  Dump("BEFORE");crawl.Initialize();Dump("AFTER");Directory.CreateDirectory(Output);File.WriteAllText(Output+"Inspection.txt",log.ToString());Debug.Log(log);
 }
 public static void Apply(){
  Directory.CreateDirectory(Output);AssetDatabase.Refresh();var importer=(ModelImporter)AssetImporter.GetAtPath(Model);importer.animationType=ModelImporterAnimationType.Legacy;importer.useFileScale=true;importer.isReadable=true;importer.animationCompression=ModelImporterAnimationCompression.Off;importer.importBlendShapes=false;importer.importCameras=false;importer.importLights=false;importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.SaveAndReimport();
  var scene=EditorSceneManager.OpenScene(Scene);var actor=Actor();var old=actor.transform.Find("Prepared animated model");var oldPlayer=old.GetComponentInChildren<Animation>();var oldModel=oldPlayer.transform;
  var pos=oldModel.localPosition;var scale=oldModel.localScale;var rot=oldModel.localRotation;
  UnityEngine.Object.DestroyImmediate(old.gameObject);
  var wrapper=new GameObject("Prepared animated model");wrapper.transform.SetParent(actor.transform,false);
  var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model));model.transform.SetParent(wrapper.transform,false);model.transform.localPosition=pos;model.transform.localScale=scale;model.transform.localRotation=rot;
  var player=model.GetComponent<Animation>();if(!player)player=model.AddComponent<Animation>();var clip=AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__"));player.AddClip(clip,clip.name);player.clip=clip;player.playAutomatically=false;player.enabled=false;clip.SampleAnimation(model,0);
  var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/UnderwaterArt/PreparedMarine/Octopus/Octopus_Skin.mat");foreach(var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>()){skin.sharedMaterial=material;skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;skin.receiveShadows=false;skin.updateWhenOffscreen=false;}
  actor.GetComponent<ReefEncounter>().skin=model.GetComponentsInChildren<Renderer>();
  var crawl=actor.GetComponent<OctopusCrawlMotion>();if(!crawl)crawl=actor.gameObject.AddComponent<OctopusCrawlMotion>();crawl.player=player;
  var travel=actor.GetComponent<OctopusTravel>();if(!travel)travel=actor.gameObject.AddComponent<OctopusTravel>();
  FitClearance(actor,crawl);Calibrate(actor);crawl=actor.GetComponent<OctopusCrawlMotion>();travel=actor.GetComponent<OctopusTravel>();crawl.Initialize();FitContact(actor);var info=actor.GetComponent<ReefCreatureInfo>();if(info){var b=model.GetComponentInChildren<SkinnedMeshRenderer>().bounds;info.localFocus=actor.transform.InverseTransformPoint(b.center);}
  // Existing terrain field remains the source of seabed heights. Add a complete
  // sampled skin envelope for culling, including procedural planted-arm travel.
  var start=actor.transform.position;var skin0=model.GetComponentInChildren<SkinnedMeshRenderer>();bool first=true;Bounds local=default;
  for(int i=0;i<100;i++){
   var delta=Vector3.forward*.0065f;actor.transform.position+=delta;crawl.Step(delta);
   foreach(var p in OctopusRepairValidation.Points(skin0)){var q=skin0.rootBone.InverseTransformPoint(p);if(first){local=new Bounds(q,Vector3.zero);first=false;}else local.Encapsulate(q);}
  }
  actor.transform.position=start;local.Expand(.75f);skin0.localBounds=local;
  EditorUtility.SetDirty(crawl);EditorUtility.SetDirty(travel);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
  Debug.Log("OCTOPUS_CRAWL_INTEGRATED clip="+clip.name+" bones="+skin0.bones.Length+" triangles="+skin0.sharedMesh.triangles.Length/3);
  Validate();Capture();
 }
 static void FitClearance(SeaLife actor,OctopusCrawlMotion crawl){
  var skin=crawl.player.GetComponentInChildren<SkinnedMeshRenderer>();var points=OctopusRepairValidation.Points(skin);var weights=skin.sharedMesh.boneWeights;var ground=actor.GetComponent<OctopusGroundClearance>();int[] starts={1,7,13,19,25,31,37,43};var indices=new Dictionary<int,int>();crawl.jointClearance=Enumerable.Repeat(.045f,48).ToArray();
  for(int a=0;a<8;a++)for(int j=0;j<6;j++){string n="L_LegA_jnt2."+(starts[a]+j).ToString("000");indices[Array.FindIndex(skin.bones,b=>b.name==n)]=a*6+j;}
  float bodyLift=0;
  for(int i=0;i<points.Length;i++){
   int bone=weights[i].boneIndex0;
   if(indices.TryGetValue(bone,out int slot))crawl.jointClearance[slot]=Mathf.Max(crawl.jointClearance[slot],skin.bones[bone].position.y-points[i].y+.045f);
   else bodyLift=Mathf.Max(bodyLift,ground.SandUpperHeight(points[i])-points[i].y+.035f);
  }
  crawl.player.transform.localPosition+=Vector3.up*bodyLift;Debug.Log("OCTOPUS_BODY_CLEARANCE lift="+bodyLift+" armOffsets="+string.Join(",",crawl.jointClearance));
  var bodyPoints=Enumerable.Range(0,points.Length).Where(i=>!skin.bones[weights[i].boneIndex0].name.Contains("Leg")).Select(i=>points[i]+Vector3.up*bodyLift).ToArray();
  var mantle=new Bounds(bodyPoints[0],Vector3.zero);foreach(var p in bodyPoints)mantle.Encapsulate(p);var body=actor.GetComponent<ReefSphereBody>();body.centerOffset=actor.transform.InverseTransformPoint(mantle.center);body.radius=Mathf.Min(mantle.extents.x,mantle.extents.z)*1.02f;
  float floor=ground.SandUpperHeight(mantle.center);for(int i=0;i<16;i++){float angle=i*Mathf.PI/8;var p=mantle.center+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*body.radius;floor=Mathf.Max(floor,ground.SandUpperHeight(p));}body.centerOffset+=Vector3.up*Mathf.Max(0,floor+body.radius+.06f-body.WorldCenter.y);
  crawl.mantleRadius=body.radius;crawl.mantleStart=body.centerOffset-Vector3.forward*Mathf.Max(0,mantle.extents.z-body.radius);crawl.mantleEnd=body.centerOffset+Vector3.forward*Mathf.Max(0,mantle.extents.z-body.radius);
 }
 static void Calibrate(SeaLife actor){
  var origin=actor.transform.position;var ground=actor.GetComponent<OctopusGroundClearance>();int[] starts={1,7,13,19,25,31,37,43};
  for(int pass=0;pass<4;pass++){
   var crawl=actor.GetComponent<OctopusCrawlMotion>();var travel=actor.GetComponent<OctopusTravel>();var player=crawl.player;var skin=player.GetComponentInChildren<SkinnedMeshRenderer>();var weights=skin.sharedMesh.boneWeights;var slots=new Dictionary<int,int>();
   for(int a=0;a<8;a++)for(int j=0;j<6;j++)slots[Array.FindIndex(skin.bones,b=>b.name=="L_LegA_jnt2."+(starts[a]+j).ToString("000"))]=a*6+j;
   var deficits=new float[48];float bodyDeficit=0,minGap=100;travel.Initialize();
   for(int frame=0;frame<900;frame++){
    travel.Step(.05f,actor.transform.position+Vector3.left*5,5);if(frame%30!=0)continue;
    var points=OctopusRepairValidation.Points(skin);
    for(int v=0;v<points.Length;v++){
     float gap=points[v].y-ground.SandUpperHeight(points[v]);minGap=Mathf.Min(minGap,gap);if(gap>=.015f)continue;
     if(slots.TryGetValue(weights[v].boneIndex0,out int slot))deficits[slot]=Mathf.Max(deficits[slot],.025f-gap);else bodyDeficit=Mathf.Max(bodyDeficit,.025f-gap);
    }
   }
   var offsets=(float[])crawl.jointClearance.Clone();for(int i=0;i<48;i++)offsets[i]+=deficits[i];var basePosition=player.transform.localPosition;var mantleStart=crawl.mantleStart;var mantleEnd=crawl.mantleEnd;float mantleRadius=crawl.mantleRadius;
   // Recreate transient gait state after the authoring simulation, retaining only
   // fitted clearance values and the asset reference in the delivered scene.
   UnityEngine.Object.DestroyImmediate(travel);UnityEngine.Object.DestroyImmediate(crawl);actor.transform.position=origin;player.clip.SampleAnimation(player.gameObject,0);player.transform.localPosition=basePosition+Vector3.up*bodyDeficit;
   crawl=actor.gameObject.AddComponent<OctopusCrawlMotion>();crawl.player=player;crawl.jointClearance=offsets;crawl.mantleStart=mantleStart;crawl.mantleEnd=mantleEnd;crawl.mantleRadius=mantleRadius;actor.gameObject.AddComponent<OctopusTravel>();
   Debug.Log("OCTOPUS_CLEARANCE_PASS "+pass+" minGap="+minGap+" bodyCorrection="+bodyDeficit);
   if(minGap>=.005f)break;
  }
  var fitted=actor.GetComponent<OctopusCrawlMotion>();for(int i=0;i<48;i++)fitted.jointClearance[i]+=.06f;
 }
 static void FitContact(SeaLife actor){
  var surfaces=new List<Collider>();foreach(var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s=>s.enabled)){
   var points=OctopusRepairValidation.Points(skin);var weights=skin.sharedMesh.boneWeights;
   for(int i=0;i<skin.bones.Length;i++){
    var chosen=Enumerable.Range(0,points.Length).Where(v=>weights[v].boneIndex0==i&&weights[v].weight0>.35f).Select(v=>skin.bones[i].InverseTransformPoint(points[v])).ToArray();if(chosen.Length<8)continue;
    var b=new Bounds(chosen[0],Vector3.zero);foreach(var p in chosen)b.Encapsulate(p);
    var go=new GameObject("Fitted octopus contact");go.layer=9;go.transform.SetParent(skin.bones[i],false);var c=go.AddComponent<CapsuleCollider>();int axis=b.size.x>b.size.y?(b.size.x>b.size.z?0:2):(b.size.y>b.size.z?1:2);c.direction=axis;c.center=b.center;float small=axis==0?Mathf.Min(b.size.y,b.size.z):axis==1?Mathf.Min(b.size.x,b.size.z):Mathf.Min(b.size.x,b.size.y);c.radius=Mathf.Max(.001f,small*.42f);c.height=Mathf.Max(c.radius*2,b.size[axis]*.92f);surfaces.Add(c);
   }
  }
  actor.GetComponent<CreatureContactSurface>().surfaces=surfaces.ToArray();
 }
 static readonly RaycastHit[] skinFloorHits=new RaycastHit[32];
 static readonly System.Collections.Generic.Dictionary<Vector2Int,(Vector3 point,Vector3 normal)> skinFloors=new System.Collections.Generic.Dictionary<Vector2Int,(Vector3,Vector3)>();
 static float VisibleFloor(Vector3 p){
  var key=new Vector2Int(Mathf.FloorToInt(p.x*100),Mathf.FloorToInt(p.z*100));
  if(!skinFloors.TryGetValue(key,out var plane)){
   var origin=new Vector3((key.x+.5f)*.01f,p.y+2,(key.y+.5f)*.01f);int count=Physics.RaycastNonAlloc(origin,Vector3.down,skinFloorHits,6,ReefSphereBody.SolidMask,QueryTriggerInteraction.Ignore);float highest=float.NegativeInfinity;plane=(Vector3.zero,Vector3.up);
   for(int i=0;i<count;i++){var hit=skinFloorHits[i];var mesh=hit.collider as MeshCollider;if(mesh&&(hit.collider.name.StartsWith("Continuous seabed")||hit.collider.name=="Octopus resting sand support"||mesh.sharedMesh.name.ToLowerInvariant().Contains("seabed"))&&hit.point.y>highest){highest=hit.point.y;plane=(hit.point,hit.normal);}}
   if(float.IsInfinity(highest))throw new Exception("Missing actual sand below crawling skin");skinFloors[key]=plane;
  }
  return plane.point.y-(plane.normal.x*(p.x-plane.point.x)+plane.normal.z*(p.z-plane.point.z))/Mathf.Max(.05f,plane.normal.y);
 }
 public static void Validate(){
  skinFloors.Clear();Directory.CreateDirectory(Output);var report=new System.Text.StringBuilder();
  foreach(float dt in new[]{1f/30,1f/72}){
   EditorSceneManager.OpenScene(Scene);Physics.SyncTransforms();var actor=Actor();var travel=actor.GetComponent<OctopusTravel>();travel.Initialize();var crawl=actor.GetComponent<OctopusCrawlMotion>();var body=actor.GetComponent<ReefSphereBody>();var ground=actor.GetComponent<OctopusGroundClearance>();var start=actor.transform.position;float minGap=100;string lowest="";int minPlanted=8,maxPlanted=0;
   for(int i=0;i<60/dt;i++){
    travel.Step(dt,actor.transform.position+Vector3.left*5,5);if(!travel.Resting){minPlanted=Mathf.Min(minPlanted,crawl.PlantedArms);maxPlanted=Mathf.Max(maxPlanted,crawl.PlantedArms);}
    if(!body.Clear(actor.transform.position)||actor.transform.position.y<ground.RequiredHeight(actor.transform.position)-.0001f)throw new Exception("Crawl lost body clearance time="+(i*dt)+" position="+actor.transform.position+" sphere="+body.WorldCenter+" radius="+body.radius);
    if(i%30==0)foreach(var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s=>s.enabled)){var points=OctopusRepairValidation.Points(skin);var weights=skin.sharedMesh.boneWeights;for(int v=0;v<points.Length;v++){var p=points[v];float gap=p.y-VisibleFloor(p);if(gap<minGap){minGap=gap;lowest=skin.bones[weights[v].boneIndex0].name+" point="+p;}}}
   }
   if(travel.Travelled<.3f){Capture();throw new Exception("Octopus cannot travel: "+travel.Travelled+" blocked="+travel.BlockedBy);}
   if(crawl.MaxPlantSlip>.002f||minPlanted<4||maxPlanted==8)throw new Exception("Arms do not alternate/hold contacts");
   if(minGap<-.002f){Capture();throw new Exception("Crawling skin penetrates sand: "+minGap+" "+lowest);}
   float phase=crawl.Phase;crawl.Step(Vector3.zero);if(crawl.Phase!=phase)throw new Exception("Stopped octopus cycles unnecessarily");
   report.AppendLine("dt="+dt+" actual travel="+travel.Travelled+" planted arms="+minPlanted+".."+maxPlanted+" max planted tip slip="+crawl.MaxPlantSlip+" minimum skin/sand gap="+minGap);
  }
  File.WriteAllText(Output+"Validation.txt",report.ToString());Debug.Log("OCTOPUS_CRAWL_VALIDATED\n"+report);
 }
 public static void Capture(){
  EditorSceneManager.OpenScene(Scene);Physics.SyncTransforms();var actor=Actor();var travel=actor.GetComponent<OctopusTravel>();travel.Initialize();var camera=Camera.main;var optics=camera.GetComponent<ReefOptics>();if(optics)optics.enabled=false;var skin=actor.transform.Find("Prepared animated model").GetComponentInChildren<SkinnedMeshRenderer>();var points=OctopusRepairValidation.Points(skin);var box=new Bounds(points[0],Vector3.zero);foreach(var p in points)box.Encapsulate(p);camera.fieldOfView=44;camera.transform.position=box.center+new Vector3(4,3.5f,4);camera.transform.LookAt(box.center);
  for(int f=0;f<90;f++){
   travel.Step(1f/15,actor.transform.position+Vector3.left*5,5);
   if(f%15==0)ReefCorrectionAudit.Capture(camera,Output+"Frame_"+f.ToString("000")+".png");
  }
 }
}
}
