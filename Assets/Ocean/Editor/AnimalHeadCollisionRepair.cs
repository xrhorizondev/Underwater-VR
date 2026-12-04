using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

namespace Underwater.Editor {
public static class AnimalHeadCollisionRepair {
 static bool turtlesOnly;
 public static void ApplyTurtles(){turtlesOnly=true;try{ApplyAll();}finally{turtlesOnly=false;}}
 const string Folder="Assets/UnderwaterArt/HeadCollision";
 public static void ApplyRequested(){ApplyAll();CoralAliasingRepair.Apply();}
 static Vector3[] HullPoints(List<Vector3> cloud){
  var points=new HashSet<Vector3>();
  for(int i=0;i<64;i++){float y=1-2*(i+.5f)/64,r=Mathf.Sqrt(1-y*y),a=i*2.399963f;var direction=new Vector3(Mathf.Cos(a)*r,y,Mathf.Sin(a)*r);float best=float.NegativeInfinity;var selected=cloud[0];foreach(var p in cloud){float d=Vector3.Dot(p,direction);if(d>best){best=d;selected=p;}}points.Add(selected);}
  return points.ToArray();
 }
 static MeshCollider Shape(Transform parent,List<Vector3> cloud,string asset,Vector3 anchor,bool reuse=false){
  // A few millimetres of thickness make thin fins a valid convex solid.
  bool turtle=asset.Contains("TurtleV2");float padding=turtle?.07f:.002f;
  var padded=new List<Vector3>(cloud.Count*6);var x=parent.InverseTransformVector(Vector3.right*padding);var y=parent.InverseTransformVector(Vector3.up*padding);var z=parent.InverseTransformVector(Vector3.forward*padding);
  foreach(var point in cloud){var p=point-anchor;if(turtle){for(int corner=0;corner<8;corner++)padded.Add(p+((corner&1)==0?-x:x)+((corner&2)==0?-y:y)+((corner&4)==0?-z:z));}else{padded.Add(p+x);padded.Add(p-x);padded.Add(p+y);padded.Add(p-y);padded.Add(p+z);padded.Add(p-z);}}
  string path=Folder+"/"+asset+".asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);Mesh mesh=existing;
  if(!reuse||!existing){var points=HullPoints(padded);if(points.Length<4)return null;mesh=new Mesh{name=asset,vertices=points};var triangles=new List<int>();for(int i=1;i<points.Length-1;i++){triangles.Add(0);triangles.Add(i);triangles.Add(i+1);}mesh.triangles=triangles.ToArray();mesh.RecalculateBounds();if(existing){EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);mesh=existing;}else AssetDatabase.CreateAsset(mesh,path);}
  var go=new GameObject("Head collision | "+asset);go.layer=9;go.transform.SetParent(parent,false);go.transform.localPosition=anchor;var collider=go.AddComponent<MeshCollider>();collider.sharedMesh=mesh;collider.convex=true;collider.isTrigger=true;return collider;
 }
 static Transform[] Actors(){
  var roots=new HashSet<Transform>(Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None).Where(l=>l.kind!="Coral"&&l.kind!="Fire coral"&&l.kind!="Ray tail").Select(l=>l.transform));
  foreach(var squid in Object.FindObjectsByType<SquidSwimmer>(FindObjectsSortMode.None))roots.Add(squid.transform);
  return roots.Where(t=>!roots.Any(p=>p!=t&&t.IsChildOf(p))).OrderBy(t=>t.name).ThenBy(t=>t.position.z).ThenBy(t=>t.position.x).ToArray();
 }
 static Dictionary<int,List<Vector3>> BoneClouds(Mesh mesh,SkinnedMeshRenderer skin,bool blended=false){
  var result=new Dictionary<int,List<Vector3>>();var weights=mesh.boneWeights;var world=OctopusRepairValidation.Points(skin);var triangles=mesh.triangles;var scores=new Dictionary<int,float>();
  if(blended){
   for(int v=0;v<world.Length;v++){var w=weights[v];void Add(int bone,float weight){if(weight<.08f||bone>=skin.bones.Length)return;if(!result.TryGetValue(bone,out var points)){points=new List<Vector3>();result[bone]=points;}points.Add(skin.bones[bone].InverseTransformPoint(world[v]));}Add(w.boneIndex0,w.weight0);Add(w.boneIndex1,w.weight1);Add(w.boneIndex2,w.weight2);Add(w.boneIndex3,w.weight3);}
   return result;
  }
  for(int t=0;t<triangles.Length;t+=3){scores.Clear();for(int k=0;k<3;k++){var w=weights[triangles[t+k]];void Add(int id,float amount){if(amount>0)scores[id]=scores.TryGetValue(id,out var sum)?sum+amount:amount;}Add(w.boneIndex0,w.weight0);Add(w.boneIndex1,w.weight1);Add(w.boneIndex2,w.weight2);Add(w.boneIndex3,w.weight3);}if(scores.Count==0)continue;int bone=scores.Aggregate((a,b)=>a.Value>b.Value?a:b).Key;if(!result.TryGetValue(bone,out var cloud)){cloud=new List<Vector3>();result[bone]=cloud;}for(int k=0;k<3;k++)cloud.Add(skin.bones[bone].InverseTransformPoint(world[triangles[t+k]]));}
  return result;
 }
 static string MeshKey(Mesh mesh){var path=AssetDatabase.GetAssetPath(mesh);var guid=AssetDatabase.AssetPathToGUID(path);if(guid.Length<12)guid=Hash128.Compute(mesh.name+mesh.vertexCount+mesh.bounds).ToString();var name=new string(mesh.name.Where(char.IsLetterOrDigit).Take(28).ToArray());return "Animal_v1_"+guid.Substring(0,12)+"_"+name;}
 public static void ApplyAll(){
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
  var cache=new Dictionary<Mesh,Dictionary<int,List<Vector3>>>();var report=new System.Text.StringBuilder();int total=0;
  foreach(var actor in Actors()){
   bool turtle=actor.GetComponent<TurtleSwimmer>();if(turtlesOnly&&!turtle)continue;
   var contact=actor.GetComponent<AnimalHeadCollision>();bool ray=actor.GetComponent<StingraySwimmer>()||actor.GetComponent<MarineSwimmer>()?.isRay==true;
   if(!contact||!ray&&contact.fitVersion<1||turtlesOnly){
    if(contact){foreach(var old in contact.surfaces)if(old){if(!old.name.StartsWith("Head collision |"))throw new Exception("Unexpected owned collision object");Object.DestroyImmediate(old.gameObject);}}else contact=actor.gameObject.AddComponent<AnimalHeadCollision>();var shapes=new List<Collider>();var patches=new List<AnimalHeadCollision.StrokePatch>();
    var lowerLods=new HashSet<Renderer>();foreach(var lod in actor.GetComponentsInChildren<LODGroup>()){var levels=lod.GetLODs();for(int level=1;level<levels.Length;level++)foreach(var r in levels[level].renderers)lowerLods.Add(r);}
    foreach(var renderer in actor.GetComponentsInChildren<Renderer>().Where(r=>r.enabled&&r.gameObject.activeInHierarchy&&!lowerLods.Contains(r)&&(r is MeshRenderer||r is SkinnedMeshRenderer))){
     if(renderer.sharedMaterial&&new[]{"Glow","Halo","Cilia"}.Any(s=>renderer.sharedMaterial.shader.name.IndexOf(s,StringComparison.OrdinalIgnoreCase)>=0))continue;
     var skin=renderer as SkinnedMeshRenderer;var mesh=skin?skin.sharedMesh:renderer.GetComponent<MeshFilter>()?.sharedMesh;if(!mesh||mesh.vertexCount<4)continue;
     if(skin&&skin.bones.Length>0&&mesh.boneWeights.Length==mesh.vertexCount){
      if(!cache.TryGetValue(mesh,out var groups)){groups=BoneClouds(mesh,skin,turtle);cache[mesh]=groups;}
      foreach(var group in groups){if(group.Key>=skin.bones.Length||!skin.bones[group.Key])continue;var shape=Shape(skin.bones[group.Key],group.Value,MeshKey(mesh)+(turtle?"_TurtleV2_Bone":"_Bone")+group.Key,Vector3.zero,!turtle);if(shape)shapes.Add(shape);}
     }else{
      var vertices=mesh.vertices;var triangles=mesh.triangles;bool fish=renderer.sharedMaterial&&renderer.sharedMaterial.shader.name=="Underwater/Living Fish Skin",jelly=renderer.sharedMaterial&&renderer.sharedMaterial.shader.name=="Underwater/Translucent Jelly Tissue";var groups=new Dictionary<int,List<Vector3>>();
      for(int t=0;t<triangles.Length;t+=3){float z=(vertices[triangles[t]].z+vertices[triangles[t+1]].z+vertices[triangles[t+2]].z)/3;int bin=fish?(z<-.22f?0:z>.22f?2:1):0;if(!groups.TryGetValue(bin,out var cloud)){cloud=new List<Vector3>();groups[bin]=cloud;}for(int k=0;k<3;k++)cloud.Add(vertices[triangles[t+k]]);}
      foreach(var group in groups){var b=new Bounds(group.Value[0],Vector3.zero);foreach(var p in group.Value)b.Encapsulate(p);var anchor=fish||jelly?b.center:Vector3.zero;var shape=Shape(renderer.transform,group.Value,MeshKey(mesh)+(fish?"_Fish":jelly?"_Jelly":"_Static")+group.Key,anchor,true);if(!shape)continue;shapes.Add(shape);if(fish||jelly)patches.Add(new AnimalHeadCollision.StrokePatch{shape=shape.transform,anchor=anchor,source=renderer,deformation=fish?AnimalHeadCollision.Deformation.Fish:AnimalHeadCollision.Deformation.Jelly,tissueOffset=jelly?(Vector3)renderer.sharedMaterial.GetVector("_TissueOffset"):Vector3.zero});}
     }
    }
    if(turtle){
     // Keep the shell a filled solid across bone seams; limb volumes still
     // follow their bones rather than enclosing the entire flipper span.
     var shell=new List<Vector3>();foreach(var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>())if(skin.sharedMesh&&skin.sharedMesh.vertexCount>1000)foreach(var world in OctopusRepairValidation.Points(skin)){var p=actor.InverseTransformPoint(world);if(Mathf.Abs(p.x)<.32f&&p.z>-.6f&&p.z<.48f)shell.Add(p);}
     if(shell.Count>4){var solid=Shape(actor,shell,"TurtleV2_SolidShell",Vector3.zero);if(solid)shapes.Add(solid);}
    }
    contact.surfaces=shapes.ToArray();contact.strokePatches=patches.ToArray();contact.fitVersion=1;
   }
   var clearance=actor.GetComponent<ReefAnimalClearance>();bool first=!clearance;var bounds=clearance?clearance.animatedBody:new Bounds();var moray=actor.GetComponent<CurledMorayEncounter>();if(moray)bounds.Encapsulate(moray.travelBounds);
   foreach(var shape in contact.surfaces)if(shape is MeshCollider meshShape&&meshShape.sharedMesh){var local=meshShape.sharedMesh.bounds;for(int k=0;k<8;k++){var point=actor.InverseTransformPoint(shape.transform.TransformPoint(local.center+Vector3.Scale(local.extents,new Vector3((k&1)==0?-1:1,(k&2)==0?-1:1,(k&4)==0?-1:1))));if(first){first=false;bounds=new Bounds(point,Vector3.zero);}else bounds.Encapsulate(point);}}
   bounds.Expand(.2f);contact.queryBounds=bounds;
   if(contact.surfaces.Length==0)throw new Exception("No fitted animal collision: "+actor.name);EditorUtility.SetDirty(contact);total+=contact.surfaces.Length;report.AppendLine(actor.name+" | "+(actor.GetComponent<SeaLife>()?.kind??"Giant squid")+" | colliders="+contact.surfaces.Length+" shader patches="+contact.strokePatches.Length);
  }
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Directory.CreateDirectory("Renders/AnimalCollisionCoral");File.WriteAllText("Renders/AnimalCollisionCoral/CollisionInventory.txt",report.ToString());Debug.Log("ALL_ANIMAL_COLLIDERS_APPLIED actors="+Actors().Length+" volumes="+total+" sharedMeshAssets="+AssetDatabase.FindAssets("t:Mesh",new[]{Folder}).Length);
 }
 static List<Vector3> VisiblePoints(Transform actor){
  var points=new List<Vector3>();var lower=new HashSet<Renderer>();foreach(var group in actor.GetComponentsInChildren<LODGroup>()){var levels=group.GetLODs();for(int i=1;i<levels.Length;i++)foreach(var r in levels[i].renderers)lower.Add(r);}
  foreach(var renderer in actor.GetComponentsInChildren<Renderer>().Where(r=>r.enabled&&!lower.Contains(r)&&(r is MeshRenderer||r is SkinnedMeshRenderer))){
   if(renderer.sharedMaterial&&new[]{"Glow","Halo","Cilia"}.Any(s=>renderer.sharedMaterial.shader.name.IndexOf(s,StringComparison.OrdinalIgnoreCase)>=0))continue;
   if(renderer is SkinnedMeshRenderer skin){if(skin.bones.Length>0)points.AddRange(OctopusRepairValidation.Points(skin));else if(skin.sharedMesh)points.AddRange(skin.sharedMesh.vertices.Select(p=>skin.transform.TransformPoint(p)));}
   else{var mesh=renderer.GetComponent<MeshFilter>()?.sharedMesh;if(mesh)points.AddRange(mesh.vertices.Select(p=>renderer.transform.TransformPoint(p)));}
  }
  return points;
 }
 public static void ValidateAll(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");var actors=Actors();var report=new System.Text.StringBuilder();int volumes=0,approaches=0;
  foreach(var actor in actors){var contact=actor.GetComponent<AnimalHeadCollision>();if(!contact||contact.surfaces.Length==0)throw new Exception("Missing fitted collider: "+actor.name);if(contact.surfaces.Any(c=>!c||c.gameObject.layer!=9||!c.isTrigger||!(c is MeshCollider mesh)||!mesh.convex))throw new Exception("Invalid fitted collider: "+actor.name);volumes+=contact.surfaces.Length;contact.Prepare(new Vector3(2000,3,0),Vector3.zero);if(contact.surfaces.Any(c=>c.enabled))throw new Exception("Distant animal colliders still active: "+actor.name);}
  foreach(var actor in actors){
   var position=actor.position;actor.position=new Vector3(900,3,0);var contact=actor.GetComponent<AnimalHeadCollision>();contact.SetQueryActive(true);contact.UpdateStroke();Physics.SyncTransforms();var points=VisiblePoints(actor);if(points.Count==0)throw new Exception("Missing visible geometry: "+actor.name);
   float worstError=0;
   foreach(var direction in new[]{Vector3.up,Vector3.down,Vector3.left,Vector3.right,Vector3.forward,Vector3.back}){
    var edge=points.Aggregate((a,b)=>Vector3.Dot(a,direction)>Vector3.Dot(b,direction)?a:b);var start=edge+direction*.6f;var permitted=contact.LimitTravel(start,-direction*1.2f).magnitude;
    float error=Mathf.Abs(permitted-.5f);worstError=Mathf.Max(worstError,error);
    if(permitted<.27f||permitted>.67f)throw new Exception("Animal collider too broad or misses skin: "+actor.name+" direction="+direction+" permitted="+permitted);
    if(!contact.Clear(edge+direction*.35f))throw new Exception("Cannot approach animal skin: "+actor.name);approaches++;
   }
   actor.position=position;contact.SetQueryActive(false);Physics.SyncTransforms();report.AppendLine(actor.name+" | "+(actor.GetComponent<SeaLife>()?.kind??"Giant squid")+" | volumes="+contact.surfaces.Length+" six approaches passed; max approximation error="+worstError.ToString("F3")+"m");
  }
  var rig=new GameObject("All-animal head coordinator test");rig.transform.position=new Vector3(900,3,0);var guard=rig.AddComponent<ReefHeadClearance>();guard.Initialize();guard.Refresh(.02f);if(guard.Opacity!=0||guard.AnimalCount!=actors.Length)throw new Exception("Head coordinator coverage/fade regression");Object.DestroyImmediate(rig);
  Directory.CreateDirectory("Renders/AnimalCollisionCoral");File.WriteAllText("Renders/AnimalCollisionCoral/CollisionValidation.txt",report.ToString());Debug.Log("ALL_ANIMAL_COLLISION_VALIDATED actors="+actors.Length+" volumes="+volumes+" approaches="+approaches+" distantCollidersDisabled=true proximityFade=false");
 }
 public static void ExportManifest(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  var paths=Object.FindObjectsByType<AnimalHeadCollision>(FindObjectsSortMode.None).SelectMany(c=>c.surfaces).OfType<MeshCollider>().Select(c=>AssetDatabase.GetAssetPath(c.sharedMesh)).Distinct().OrderBy(p=>p);
  Directory.CreateDirectory("Renders/AnimalCollisionCoral");File.WriteAllLines("Renders/AnimalCollisionCoral/ColliderAssetManifest.txt",paths);
 }
 public static void ValidateAnimated(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");var seen=new HashSet<Mesh>();int cases=0;
  foreach(var actor in Actors()){
   var skin=actor.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault(s=>s.enabled&&s.sharedMesh&&s.bones.Length>0);if(!skin||!seen.Add(skin.sharedMesh))continue;
   var animation=skin.GetComponentInParent<Animation>();if(!animation||!animation.clip||actor.GetComponent<OctopusCrawlMotion>())continue;
   var transforms=actor.GetComponentsInChildren<Transform>();var positions=transforms.Select(t=>t.localPosition).ToArray();var rotations=transforms.Select(t=>t.localRotation).ToArray();var scales=transforms.Select(t=>t.localScale).ToArray();var contact=actor.GetComponent<AnimalHeadCollision>();actor.position=new Vector3(900,3,0);contact.SetQueryActive(true);
   for(int phase=0;phase<8;phase++){
    animation.clip.SampleAnimation(animation.gameObject,animation.clip.length*phase/8);Physics.SyncTransforms();var points=VisiblePoints(actor);
    foreach(var direction in new[]{Vector3.up,Vector3.down,Vector3.left,Vector3.right}){var edge=points.Aggregate((a,b)=>Vector3.Dot(a,direction)>Vector3.Dot(b,direction)?a:b);float permitted=contact.LimitTravel(edge+direction*.6f,-direction*1.2f).magnitude;if(permitted<.27f||permitted>.67f)throw new Exception("Animated fitted collision mismatch: "+actor.name+" phase="+phase+" direction="+direction+" travel="+permitted);cases++;}
   }
   for(int i=0;i<transforms.Length;i++){transforms[i].localPosition=positions[i];transforms[i].localRotation=rotations[i];transforms[i].localScale=scales[i];}contact.SetQueryActive(false);Physics.SyncTransforms();
  }
  Directory.CreateDirectory("Renders/AnimalCollisionCoral");File.WriteAllText("Renders/AnimalCollisionCoral/AnimatedCollision.txt","PASS: "+cases+" directional approaches over eight phases of each unique active legacy swim mesh. Procedural actors covered by live Play mode checks.\n");Debug.Log("ANIMATED_ANIMAL_COLLISION_PASSED cases="+cases);
 }
 public static void ValidateRequested(){ValidateAll();CoralAliasingRepair.Validate();ReefCollisionValidation.Run();ExportManifest();}
 public static void Apply(){
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
  var actors=Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None).Where(l=>l.GetComponent<StingraySwimmer>()||l.GetComponent<MarineSwimmer>()?.isRay==true).OrderBy(l=>l.name).ThenBy(l=>l.transform.position.z).ThenBy(l=>l.transform.position.x).ToArray();int index=0,total=0;
  foreach(var actor in actors){
   var old=actor.GetComponent<AnimalHeadCollision>();if(old){foreach(var c in old.surfaces)if(c)Object.DestroyImmediate(c.gameObject);Object.DestroyImmediate(old);}
   var contact=actor.gameObject.AddComponent<AnimalHeadCollision>();var shapes=new List<Collider>();var patches=new List<AnimalHeadCollision.StrokePatch>();int shapeIndex=0;
   foreach(var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s=>s.enabled)){
    var mesh=skin.sharedMesh;var weights=mesh.boneWeights;var world=OctopusRepairValidation.Points(skin);var groups=new Dictionary<int,List<Vector3>>();var triangles=mesh.triangles;
    for(int t=0;t<triangles.Length;t+=3){
     var scores=new Dictionary<int,float>();for(int k=0;k<3;k++){var w=weights[triangles[t+k]];var ids=new[]{w.boneIndex0,w.boneIndex1,w.boneIndex2,w.boneIndex3};var amounts=new[]{w.weight0,w.weight1,w.weight2,w.weight3};for(int j=0;j<4;j++)if(amounts[j]>0)scores[ids[j]]=scores.TryGetValue(ids[j],out var sum)?sum+amounts[j]:amounts[j];}
     int bone=scores.OrderByDescending(p=>p.Value).First().Key;if(!groups.TryGetValue(bone,out var cloud)){cloud=new List<Vector3>();groups[bone]=cloud;}
     for(int k=0;k<3;k++)cloud.Add(skin.bones[bone].InverseTransformPoint(world[triangles[t+k]]));
    }
    foreach(var group in groups){var collider=Shape(skin.bones[group.Key],group.Value,$"Ray{index}_Bone{shapeIndex++}",Vector3.zero);if(collider)shapes.Add(collider);}
   }
   if(shapes.Count==0){
    var filter=actor.GetComponent<MeshFilter>();if(!filter||!filter.sharedMesh)throw new Exception("Ray has no visible mesh");var mesh=filter.sharedMesh;var vertices=mesh.vertices;var bounds=mesh.bounds;var cells=new Dictionary<int,List<Vector3>>();var triangles=mesh.triangles;
    for(int t=0;t<triangles.Length;t+=3){var center=(vertices[triangles[t]]+vertices[triangles[t+1]]+vertices[triangles[t+2]])/3;int x=Mathf.Clamp((int)((center.x-bounds.min.x)/bounds.size.x*6),0,5),z=Mathf.Clamp((int)((center.z-bounds.min.z)/bounds.size.z*4),0,3),key=x+z*6;if(!cells.TryGetValue(key,out var cloud)){cloud=new List<Vector3>();cells[key]=cloud;}for(int k=0;k<3;k++)cloud.Add(vertices[triangles[t+k]]);}
    foreach(var cell in cells){var b=new Bounds(cell.Value[0],Vector3.zero);foreach(var p in cell.Value)b.Encapsulate(p);var collider=Shape(actor.transform,cell.Value,$"Ray{index}_Fin{shapeIndex++}",b.center);if(collider){shapes.Add(collider);patches.Add(new AnimalHeadCollision.StrokePatch{shape=collider.transform,anchor=b.center});}}
   }
   contact.surfaces=shapes.ToArray();contact.strokePatches=patches.ToArray();EditorUtility.SetDirty(contact);total+=shapes.Count;Debug.Log("RAY_COLLISION_FITTED "+actor.name+" convexVolumes="+shapes.Count+" animatedPatches="+patches.Count);index++;
  }
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Debug.Log("RAY_COLLISION_REPAIR_PASSED actors="+actors.Length+" volumes="+total);
 }
 public static void Validate(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");var report=new System.Text.StringBuilder();var rays=Object.FindObjectsByType<AnimalHeadCollision>(FindObjectsSortMode.None).Where(a=>a.GetComponent<StingraySwimmer>()||a.GetComponent<MarineSwimmer>()?.isRay==true).ToArray();if(rays.Length!=4)throw new Exception("Expected four fitted rays");
  foreach(var ray in rays){
   var source=ray.transform.position;ray.transform.position=new Vector3(900,3,0);ray.UpdateStroke();Physics.SyncTransforms();
   var points=new List<Vector3>();foreach(var skin in ray.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s=>s.enabled))points.AddRange(OctopusRepairValidation.Points(skin));
   if(points.Count==0){var filter=ray.GetComponent<MeshFilter>();foreach(var p in filter.sharedMesh.vertices)points.Add(ray.transform.TransformPoint(AnimalHeadCollision.Deform(p,0,0)));}
   foreach(var direction in new[]{Vector3.up,Vector3.down,Vector3.left,Vector3.right}){
    var point=points.OrderByDescending(p=>Vector3.Dot(p,direction)).First();var eye=point+direction*.6f;var movement=ray.LimitTravel(eye,-direction*1.2f);
    if(movement.magnitude<.40f||movement.magnitude>.57f)throw new Exception("Ray collision too large or missed skin: "+ray.name+" direction="+direction+" permitted="+movement.magnitude);
    if(!ray.Clear(point+direction*.3f)||ray.Clear(point+direction*.03f))throw new Exception("Ray stand-off does not match visible surface: "+ray.name+" direction="+direction);
   }
   var movingSkin=ray.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault(s=>s.enabled);
   if(movingSkin){
    var player=movingSkin.GetComponentInParent<Animation>();
    for(int phase=0;phase<8;phase++){player.clip.SampleAnimation(player.gameObject,player.clip.length*phase/8);Physics.SyncTransforms();var live=OctopusRepairValidation.Points(movingSkin);foreach(var direction in new[]{Vector3.up,Vector3.down}){var edge=live.OrderByDescending(p=>Vector3.Dot(p,direction)).First();var permitted=ray.LimitTravel(edge+direction*.6f,-direction*1.2f).magnitude;if(permitted<.34f||permitted>.58f)throw new Exception("Animated manta collider mismatch phase="+phase+" gap="+permitted);}}
    player.clip.SampleAnimation(player.gameObject,0);Physics.SyncTransforms();
   }else{
    var renderer=ray.GetComponent<Renderer>();var filter=ray.GetComponent<MeshFilter>();var properties=new MaterialPropertyBlock();
    for(int phase=0;phase<8;phase++){float time=phase*Mathf.PI/4;properties.SetFloat("_StrokePhase",time);properties.SetFloat("_StrokeStrength",1.1f);renderer.SetPropertyBlock(properties);ray.UpdateStroke();Physics.SyncTransforms();var live=filter.sharedMesh.vertices.Select(p=>ray.transform.TransformPoint(AnimalHeadCollision.Deform(p,time,1.1f))).ToArray();foreach(var direction in new[]{Vector3.up,Vector3.down}){var edge=live.OrderByDescending(p=>Vector3.Dot(p,direction)).First();var permitted=ray.LimitTravel(edge+direction*.6f,-direction*1.2f).magnitude;if(permitted<.32f||permitted>.59f)throw new Exception("Animated stingray collider mismatch phase="+phase+" travel="+permitted);}}
    renderer.SetPropertyBlock(null);ray.UpdateStroke();Physics.SyncTransforms();
   }
   var top=points.OrderByDescending(p=>p.y).First();var rig=new GameObject("Ray tracked-head regression");rig.transform.position=top+Vector3.up*.6f-Vector3.up*1.6f;var head=new GameObject("Head").transform;head.SetParent(rig.transform,false);head.localPosition=Vector3.up*1.6f;var motor=rig.AddComponent<DiverCollisionMotor>();motor.Initialize();
   head.localPosition-=Vector3.up*.9f;motor.TrackHead();float gap=head.position.y-top.y;
   if(gap<.07f||gap>.17f)throw new Exception("Tracked head ray collision failed: "+gap);
   var guard=head.GetComponent<ReefHeadClearance>();guard.Refresh(.02f);if(guard.Opacity>.001f)throw new Exception("Ray proximity still blackens view");
   if(guard.CanOccupy(top)||!guard.CanOccupy(top+Vector3.up*.3f))throw new Exception("Ray teleport clearance is too broad");
   // Simulate an animated surface entering a stationary head. The animal yields;
   // the camera must never be pushed or hidden for this contact.
   var ground=ray.GetComponent<ReefAnimalClearance>();if(ground)Object.DestroyImmediate(ground);
   var probeObject=new GameObject("Moving ray head probe");probeObject.layer=2;var probe=probeObject.AddComponent<SphereCollider>();probe.radius=AnimalHeadCollision.HeadRadius;probe.isTrigger=true;var fixedHead=top+Vector3.up*.05f;probeObject.transform.position=fixedHead;Physics.SyncTransforms();
   var beforeContact=ray.transform.position;ray.ResolveHeadContact(probe,fixedHead);Physics.SyncTransforms();if(!ray.Clear(fixedHead,.098f))throw new Exception("Moving ray failed to yield to stationary head: "+ray.name+" moved="+(ray.transform.position-beforeContact)+" reefClear="+ray.GetComponent<ReefSphereBody>().Clear(ray.transform.position)+" minimumSurfaceGap="+ray.surfaces.Min(c=>Vector3.Distance(fixedHead,c.ClosestPoint(fixedHead))));Object.DestroyImmediate(probeObject);
   report.AppendLine(ray.name+" colliders="+ray.surfaces.Length+" close approach from four sides passed; tracked head gap="+gap.ToString("F3")+"m; no black fade; precise teleport check passed.");
   Object.DestroyImmediate(rig);ray.transform.position=source;Physics.SyncTransforms();
  }
  if(QuestReefPerformance.Samples!=4)throw new Exception("Quest MSAA not raised to 4x");
  Directory.CreateDirectory("Renders/VrProjectReview");File.WriteAllText("Renders/VrProjectReview/RayColliderValidation.txt",report.ToString());Debug.Log("RAY_PRECISE_COLLISION_PASSED\n"+report);
 }
}
}

