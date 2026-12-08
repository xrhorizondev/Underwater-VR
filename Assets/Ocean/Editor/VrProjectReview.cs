using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Underwater.Editor {
// Read-only scene/asset audit plus focused regressions. Run in an isolated copy.
public static class VrProjectReview {
 const string Scene="Assets/Scenes/Underwater_Realistic.unity",Output="Renders/VrProjectReview/";
 static readonly StringBuilder report=new StringBuilder();
 static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
 static void Note(string line){report.AppendLine(line);Debug.Log("VR_REVIEW "+line);}
 public static void Inventory(){
  Directory.CreateDirectory(Output);report.Clear();
  foreach(var type in new[]{"Scene","Prefab","Model","Material","AnimationClip"}){
   var paths=AssetDatabase.FindAssets("t:"+type,new[]{"Assets"}).Select(AssetDatabase.GUIDToAssetPath).Distinct().ToArray();
   Note(type+" assets="+paths.Length);
   if(type=="Scene")foreach(var path in paths){Note("SCENE "+path+" dependencies="+AssetDatabase.GetDependencies(path).Length);var scene=EditorSceneManager.OpenScene(path);foreach(var root in scene.GetRootGameObjects())foreach(var t in root.GetComponentsInChildren<Transform>(true))if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0)Note("ISSUE missing scene script "+path+" / "+t.name);}
   if(type=="Prefab")foreach(var path in paths){var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(prefab)foreach(var t in prefab.GetComponentsInChildren<Transform>(true))if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0)Note("ISSUE missing prefab script "+path+" / "+t.name);}
  }
  EditorSceneManager.OpenScene(Scene);Physics.SyncTransforms();
  var all=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None);
  foreach(var t in all)if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0)Note("ISSUE missing scene script "+t.name);
  var life=Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None);
  foreach(var group in life.GroupBy(l=>l.kind).OrderBy(g=>g.Key)){
   var l=group.First();Note("SPECIES "+group.Key+" count="+group.Count()+" components="+string.Join(",",l.GetComponents<MonoBehaviour>().Where(c=>c&&c.enabled).Select(c=>c.GetType().Name)));
   foreach(var a in l.GetComponentsInChildren<ReefImportedAnimation>().Where(a=>a.enabled))Note("CLIP "+group.Key+" active="+a.gameObject.activeInHierarchy+" distance="+a.distanceClock+" exact="+a.exactTravelSync+" stride="+a.metresPerCycle+" reference="+a.referenceTravelSpeed+" speed="+a.speed+" clip="+(a.GetComponent<Animation>()?.clip?.name));
   if(group.Key=="Dolphin")Note("DOLPHIN_BONES "+string.Join(",",l.GetComponentsInChildren<Transform>().Select(t=>t.name).Where(n=>n.Contains("spine")||n.Contains("head"))));
   if(group.Key=="Moray")foreach(var m in l.GetComponentsInChildren<MorayReferenceMotion>(true))Note("MORAY reference enabled="+m.enabled+" active="+m.gameObject.activeInHierarchy+" externallyDriven="+m.externallyDriven+" resting="+m.resting+" paused="+m.paused);
  }
  Note("Main scene transforms="+all.Length+" renderers="+Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length+" colliders="+Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Length);
  File.WriteAllText(Output+"Inventory.txt",report.ToString());
 }
 public static void Validate(){
  Inventory();Gloves();HeadClearance();ImportedClocks();MorayIdle();ReefCollisionValidation.Run();CaptureGloves();
  File.WriteAllText(Output+"Validation.txt",report.ToString());Debug.Log("VR_PROJECT_REVIEW_PASSED");
 }
 public static void ValidateWorld(){
  Directory.CreateDirectory(Output);report.Clear();HeadClearance();ImportedClocks();MorayIdle();ReefCollisionValidation.Run();
  File.WriteAllText(Output+"WorldValidation.txt",report.ToString());Debug.Log("VR_WORLD_REVIEW_PASSED");
 }
 public static void Regressions(){
  Directory.CreateDirectory(Output);report.Clear();
  ContactFitValidation.ValidateHands();Note("PASS full two-hand fish contact, relative grip, release and habitat travel regressions");
  MoraySandTravelCheck.Run();Note("PASS moray idle/touch/escape/settle and sand contact regressions");
  Movement();File.WriteAllText(Output+"MotionAndInteraction.txt",report.ToString());
  Debug.Log("VR_MOTION_INTERACTION_PASSED");
 }
 public static void RepairStartClearance(){
  var scene=EditorSceneManager.OpenScene(Scene);Physics.SyncTransforms();Directory.CreateDirectory(Output);var changes=new StringBuilder();int count=0;
  foreach(var fish in Object.FindObjectsByType<FishAgent>(FindObjectsSortMode.None)){
   var body=fish.GetComponent<ReefSphereBody>();if(!body||body.Clear(fish.transform.position))continue;
   var before=fish.transform.position;var hits=Physics.OverlapSphere(body.WorldCenter,body.radius,ReefSphereBody.SolidMask,QueryTriggerInteraction.Ignore);
   string obstacle=string.Join(",",hits.Select(h=>h.name));
   Require(body.PlaceNear(before)&&Vector3.Distance(before,fish.transform.position)<=.76f,"No nearby safe saved fish placement: "+fish.name+" obstacles="+obstacle);
   EditorUtility.SetDirty(fish.transform);count++;changes.AppendLine(fish.name+" | "+before.ToString("F4")+" -> "+fish.transform.position.ToString("F4")+" | overlap="+obstacle);
  }
  if(count>0){EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);}
  File.WriteAllText(Output+"StartClearanceRepairs.txt",changes.ToString());Debug.Log("VR_START_CLEARANCE_REPAIRED count="+count+"\n"+changes);
 }
 public static void Movement(){
  EditorSceneManager.OpenScene(Scene);Physics.SyncTransforms();
  var schools=Object.FindObjectsByType<FishSchool>(FindObjectsSortMode.None);foreach(var school in schools)school.Initialize();
  var agents=Object.FindObjectsByType<FishAgent>(FindObjectsSortMode.None);var previous=agents.Select(a=>a.transform.position).ToArray();var distance=new float[agents.Length];float maxTurn=0;
  const float dt=1f/30;
  for(int f=0;f<900;f++){
   var forwards=agents.Select(a=>a.transform.forward).ToArray();foreach(var school in schools)school.Simulate(dt);
   for(int i=0;i<agents.Length;i++){var a=agents[i];float step=Vector3.Distance(previous[i],a.transform.position);distance[i]+=step;Require(step<.09f&&a.GetComponent<ReefSphereBody>().Clear(a.transform.position),"School jump/reef collision "+a.name+" frame="+f+" before="+previous[i]+" after="+a.transform.position+" step="+step+" clear="+a.GetComponent<ReefSphereBody>().Clear(a.transform.position));maxTurn=Mathf.Max(maxTurn,Vector3.Angle(forwards[i],a.transform.forward)/dt);previous[i]=a.transform.position;}
  }
  Require(distance.All(d=>d>.05f)&&maxTurn<75,"School stalled or snapped");Note("PASS schooling: actors="+agents.Length+" seconds=30 minimum travel="+distance.Min().ToString("F2")+"m max turn="+maxTurn.ToString("F2")+"deg/s");
  var life=Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None).Where(l=>!l.GetComponent<FishAgent>()&&l.GetComponent<ReefSphereBody>()&&l.kind!="Coral"&&l.kind!="Fire coral").ToArray();
  foreach(var actor in life){
   var body=actor.GetComponent<ReefSphereBody>();var ground=actor.GetComponent<ReefAnimalClearance>();
   var moray=actor.GetComponent<CurledMorayEncounter>();var wreck=actor.GetComponent<WreckCreature>();var shark=actor.GetComponent<OpenWaterShark>();var marine=actor.GetComponent<MarineSwimmer>();var ray=actor.GetComponent<StingraySwimmer>();var turtle=actor.GetComponent<TurtleSwimmer>();var cruiser=actor.GetComponent<ReefCruiser>();var jelly=actor.GetComponent<JellyDrift>();var follower=actor.GetComponent<ReefFishFollower>();var encounter=actor.GetComponent<ReefEncounter>();
   var clips=actor.GetComponentsInChildren<ReefImportedAnimation>().Where(a=>a.enabled&&a.distanceClock).ToArray();var fish=actor.GetComponent<FishBodyMotion>();var grouper=actor.GetComponent<GrouperStroke>();var grouperController=actor.GetComponent<GrouperSwimController>();var lion=actor.GetComponent<LionfishTravelAnimation>();float travel=0,turn=0;
   for(int frame=0;frame<900;frame++){
    var before=actor.transform.position;var forward=actor.transform.forward;
    if(moray&&moray.enabled)moray.Step(dt);else if(wreck&&wreck.enabled)wreck.Step(dt);else if(grouperController&&grouperController.enabled)grouperController.Step(dt);else if(shark&&shark.enabled)shark.Step(dt,OceanWorld.Centers[6],Vector3.zero,false);else if(marine&&marine.enabled)marine.Step(dt);else if(ray&&ray.enabled)ray.Step(dt);else if(turtle&&turtle.enabled)turtle.Step(dt);else if(cruiser&&cruiser.enabled)cruiser.Step(dt);else if(jelly&&jelly.enabled)jelly.Step(dt);else if(follower&&follower.enabled)follower.Step(dt,OceanWorld.Centers[3]+Vector3.up*1.6f,Vector3.forward);else if(encounter&&encounter.enabled)encounter.Step(dt,before+Vector3.right*5,5);
    if(ground)ground.Enforce();foreach(var clip in clips)clip.StepPlayback(dt);if(fish&&fish.enabled)fish.Step(dt);if(grouper&&grouper.enabled)grouper.Step(dt);if(lion&&lion.enabled)lion.StepVisual(dt);Physics.SyncTransforms();
    float step=Vector3.Distance(before,actor.transform.position);travel+=step;turn=Mathf.Max(turn,Vector3.Angle(forward,actor.transform.forward)/dt);
    Require(float.IsFinite(step)&&step<.15f,"Animal jump: "+actor.name+" step="+step);Require(body.Clear(actor.transform.position),"Animal reef penetration: "+actor.name);
   }
   Require(travel>.02f||actor.kind=="Moray","Stationary swimmer: "+actor.name);
   Note("PASS "+actor.kind+" | "+actor.name+" seconds=30 travel="+travel.ToString("F2")+"m max turn="+turn.ToString("F2")+"deg/s");
  }
  foreach(var squid in Object.FindObjectsByType<SquidSwimmer>(FindObjectsSortMode.None)){
   float travel=0;for(int frame=0;frame<900;frame++){var before=squid.transform.position;squid.Step(dt);Require(squid.ClearPose(squid.transform.position,squid.transform.rotation),"Squid reef penetration");float step=Vector3.Distance(before,squid.transform.position);Require(step<.15f,"Squid jumped");travel+=step;}Require(travel>.05f,"Squid frozen");Note("PASS squid seconds=30 travel="+travel.ToString("F2")+"m");
  }
 }
 static void ImportedClocks(){
  EditorSceneManager.OpenScene(Scene);int count=0;
  foreach(var life in Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None).Where(l=>new[]{"Dolphin","Manta","Turtle","Reef shark"}.Contains(l.kind))){
   var driver=life.GetComponentsInChildren<ReefImportedAnimation>().Single(d=>d.enabled);var dolphin=life.GetComponent<DolphinSwimController>();if(dolphin)dolphin.Initialize();driver.InitializePlayback();
   Require(driver.exactTravelSync&&driver.metresPerCycle>0,"Missing distance clock: "+life.kind);
   var player=driver.GetComponent<Animation>();float maxFlex=0;
   foreach(float speed in new[]{0f,.1f,.5f,1f,0f}){
    float before=driver.CycleTime;var start=life.transform.position;
    for(int frame=0;frame<72;frame++){life.transform.position+=Vector3.forward*speed/72;driver.StepPlayback(1f/72);maxFlex=Mathf.Max(maxFlex,Mathf.Abs(driver.BodyFlexAngle));}
    float travelled=Vector3.Distance(start,life.transform.position);float expected=travelled/driver.metresPerCycle*player.clip.length;
    Require(Mathf.Abs(driver.CycleTime-before-expected)<.002f,"Animation distance mismatch: "+life.kind);
   }
   if(dolphin)Require(maxFlex>.5f&&maxFlex<=dolphin.bodyFlexDegrees+.001f,"Dolphin body flex missing/excessive");
   float clock=driver.CycleTime;life.transform.position+=Vector3.forward*20;driver.StepPlayback(1f/72);Require(Mathf.Abs(clock-driver.CycleTime)<.0001f,"Teleport advanced swim animation");
   Note("PASS distance-driven "+life.kind+" stride="+driver.metresPerCycle.ToString("F3")+"m, zero/slow/cruise/stop/teleport; bodyFlex="+maxFlex.ToString("F2")+"deg");count++;
  }
  Require(count==7,"Unexpected featured swimmer coverage: "+count);
 }
 public static void CaptureGloves(){
  EditorSceneManager.OpenScene(Scene);Directory.CreateDirectory(Output);var camera=Camera.main;camera.cullingMask=1<<31;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.035f,.055f,.07f);camera.nearClipPlane=.01f;camera.farClipPlane=20;camera.fieldOfView=38;
  var optics=camera.GetComponent<ReefOptics>();if(optics)optics.enabled=false;RenderSettings.fog=false;RenderSettings.ambientLight=new Color(.48f,.5f,.54f);RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
  var light=new GameObject("Glove review key").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1;light.transform.rotation=Quaternion.Euler(30,-30,0);
  var rig=new GameObject("Glove review");rig.transform.position=new Vector3(900,2,0);
  foreach(bool left in new[]{true,false}){
   var glove=ScubaGlove.Create(rig.transform,left);foreach(var t in glove.GetComponentsInChildren<Transform>())t.gameObject.layer=31;
   foreach(bool palm in new[]{false,true})foreach(float pose in new[]{0f,.65f}){
    glove.Animate(pose,pose,1);var skin=glove.GetComponentInChildren<SkinnedMeshRenderer>();var baked=new Mesh();skin.BakeMesh(baked);var b=baked.bounds;var center=skin.transform.TransformPoint(b.center);
    var proxy=new GameObject("Baked pose review");proxy.layer=31;proxy.transform.SetParent(skin.transform,false);proxy.AddComponent<MeshFilter>().sharedMesh=baked;proxy.AddComponent<MeshRenderer>().sharedMaterial=skin.sharedMaterial;skin.enabled=false;
    var up=(glove.FingertipPosition-glove.Wrist.position).normalized;camera.transform.position=center+glove.GripAnchor.up*(palm?.52f:-.52f)+up*.04f;camera.transform.LookAt(center,up);
    ReefCorrectionAudit.Capture(camera,Output+(left?"Left":"Right")+(palm?"Palm":"Back")+(pose==0?"Open":"Curled")+".png");
    skin.enabled=true;Object.DestroyImmediate(proxy);Object.DestroyImmediate(baked);
   }
   Object.DestroyImmediate(glove.gameObject);
  }
  Object.DestroyImmediate(rig);Object.DestroyImmediate(light.gameObject);
  Require(!ShaderUtil.ShaderHasError(Resources.Load<Shader>("TropicalDiveGlove")),"Glove shader compile failed");
  Note("PASS glove shader compilation and eight back/palm/open/curled review frames");
 }
 static void Gloves(){
  var rig=new GameObject("Glove regression");rig.transform.position=new Vector3(900,2,0);
  try{foreach(bool left in new[]{true,false}){
   var glove=ScubaGlove.Create(rig.transform,left);var skin=glove.GetComponentInChildren<SkinnedMeshRenderer>();var mesh=skin.sharedMesh;
   Require(mesh.vertexCount>0&&mesh.blendShapeCount==3,"Glove geometry/poses missing");
   var normals=new Vector3[mesh.vertexCount];var delta=new Vector3[mesh.vertexCount];var tangents=new Vector3[mesh.vertexCount];mesh.GetBlendShapeFrameVertices(0,0,delta,normals,tangents);
   Require(delta.Max(v=>v.magnitude)>.06f,"Trigger pose has no actual finger movement");mesh.GetBlendShapeFrameVertices(1,0,delta,normals,tangents);Require(delta.Max(v=>v.magnitude)>.06f,"Grip pose has no actual finger movement");
   Require(normals.Any(n=>n.sqrMagnitude>.001f),"Finger normals frozen");
   Require(mesh.colors.Count(c=>c.g>.9f)>=320,"Thick cuff missing");
   Require(Vector3.Distance(glove.transform.position,glove.GripAnchor.position)<.04f,"Palm pivot offset exceeds controller grip");
   var wrist=glove.Wrist.localPosition;var pose=new Mesh();Vector3[] openPose=null;float fingerMotion=0;
   foreach(float amount in new[]{0f,.25f,.5f,.75f,1f}){glove.Animate(amount,amount,1);skin.BakeMesh(pose);var points=pose.vertices;if(openPose==null)openPose=points;else for(int i=0;i<points.Length;i++)fingerMotion=Mathf.Max(fingerMotion,Vector3.Distance(points[i],openPose[i]));Require(points.All(v=>float.IsFinite(v.sqrMagnitude)),"Invalid glove pose");Require(glove.Wrist.localPosition==wrist,"Finger pose moved wrist");}
   Require(fingerMotion>.06f,"Rendered fingers do not deform");
   Object.DestroyImmediate(pose);Object.DestroyImmediate(glove.gameObject);
  }}finally{Object.DestroyImmediate(rig);}
  Note("PASS gloves: thick cuff, normal morphs, finite open/partial/closed poses, grip alignment");
 }
 static void HeadClearance(){
  var animal=GameObject.CreatePrimitive(PrimitiveType.Cube);animal.layer=9;animal.name="Moving head guard test animal";animal.transform.position=new Vector3(900,3,0);animal.AddComponent<SeaLife>().kind="Head test";var fitted=animal.AddComponent<AnimalHeadCollision>();fitted.surfaces=new[]{animal.GetComponent<Collider>()};fitted.queryBounds=new Bounds(Vector3.zero,Vector3.one);
  var eye=new GameObject("Head guard regression");eye.transform.position=new Vector3(900,3,-2);var guard=eye.AddComponent<ReefHeadClearance>();guard.Initialize();
  try{
   var travel=guard.LimitTravel(eye.transform.position,Vector3.forward*4);Require(travel.z>1.3f&&travel.z<1.41f,"Fast animal sweep tunnels");
   Require(!guard.CanOccupy(animal.transform.position),"Teleport into animal accepted");
   animal.transform.position=eye.transform.position;guard.Refresh(.02f);Require(guard.Opacity==0,"Animal contact blackens the view");
   var tracked=eye.transform.position;guard.Refresh(.02f);Require(eye.transform.position==tracked,"Comfort fade moved tracked camera");
   Require(guard.LimitTravel(tracked,Vector3.back).z<-.9f,"Player trapped inside moving animal");
   animal.transform.position+=Vector3.right*5;guard.Refresh(.3f);Require(guard.Opacity==0,"Comfort fade did not restore view");
  }finally{Object.DestroyImmediate(eye);Object.DestroyImmediate(animal);}
  Note("PASS head protection: fitted swept travel, blocked teleport, no proximity fade, camera unchanged, escape allowed");
 }
 static void MorayIdle(){
  EditorSceneManager.OpenScene(Scene);Physics.SyncTransforms();var eel=Object.FindFirstObjectByType<CurledMorayEncounter>();Require(eel&&eel.referenceMotion,"Moray reference driver missing");eel.Initialize();
  var root=eel.transform.position;var bones=eel.skin.bones;var before=bones.Select(b=>b.localRotation).ToArray();var positions=bones.Select(b=>b.localPosition).ToArray();var scales=bones.Select(b=>b.localScale).ToArray();float head=0,jaw=0,body=0,rootDrift=0;
  for(int frame=0;frame<360;frame++){
   eel.Step(1f/72);rootDrift=Mathf.Max(rootDrift,Vector3.Distance(root,eel.transform.position));
   for(int i=0;i<bones.Length;i++){float angle=Quaternion.Angle(before[i],bones[i].localRotation);if(bones[i].name=="Head")head=Mathf.Max(head,angle);if(bones[i].name=="Jaw")jaw=Mathf.Max(jaw,angle);if(bones[i].name.StartsWith("Spine"))body=Mathf.Max(body,angle);Require(Vector3.Distance(positions[i],bones[i].localPosition)<.00001f&&Vector3.Distance(scales[i],bones[i].localScale)<.00001f,"Idle moray stretches skeleton");}
  }
  Require(head>.3f&&jaw>1&&body>.2f,"Moray idle is frozen");Require(rootDrift<.025f,"Idle moray moves from its location");
  eel.referenceMotion.Sample(0,0);var first=bones.Select(b=>b.localRotation).ToArray();eel.referenceMotion.Sample(4,0);Require(bones.Select((b,i)=>Quaternion.Angle(first[i],b.localRotation)).Max()<.1f,"Moray idle loop seam");
  Note($"PASS moray: head={head:F2}deg jaw={jaw:F2}deg body={body:F2}deg root drift={rootDrift:F5}m seamless 4s loop; bone lengths/scales preserved");
 }
}
}
