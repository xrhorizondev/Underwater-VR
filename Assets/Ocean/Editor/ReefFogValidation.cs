using System.Linq;
using System;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
public static class ReefFogValidation {
 internal static void CheckGroup(LODGroup g){
  var levels=g.GetLODs();
  Require(levels.Length>0&&g.fadeMode==LODFadeMode.None,"levels/fade "+g.name);
  var s=g.transform.lossyScale;
  float radius=.5f*g.size*Mathf.Max(Mathf.Abs(s.x),Mathf.Max(Mathf.Abs(s.y),Mathf.Abs(s.z)));
  var center=g.transform.TransformPoint(g.localReferencePoint);
  float previous=1;
  foreach(var level in levels){
   float h=level.screenRelativeTransitionHeight;
   Require(h>0&&h<previous&&.5f*radius/h-radius>=79.98f,"visible transition "+g.name);
   previous=h;
   Require(level.renderers.Length>0,"empty level "+g.name);
   foreach(var r in level.renderers){
    Require(r&&r.enabled&&!r.forceRenderingOff,"missing or disabled renderer "+g.name);
    var d=r.bounds.center-center;
    var corner=new Vector3(Mathf.Abs(d.x),Mathf.Abs(d.y),Mathf.Abs(d.z))+r.bounds.extents;
    Require(corner.magnitude<=radius+.001f,"renderer outside bounds "+g.name);
   }
  }
 }
 static void CheckGroups(string stage){
  int count=0,disabled=0;
  var owners=new System.Collections.Generic.Dictionary<Renderer,LODGroup>();
  foreach(var g in UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
   if(!g.enabled){disabled++;continue;}
   CheckGroup(g);count++;
   foreach(var level in g.GetLODs())foreach(var r in level.renderers){
    Require(!owners.TryGetValue(r,out var owner)||owner==g,"shared renderer "+g.name);
    owners[r]=g;
   }
  }
  var corals=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
   .Where(r=>r.enabled&&!r.forceRenderingOff&&QuestCoralDetail.IsColony(r)).ToArray();
  foreach(var batch in corals.GroupBy(r=>(r.gameObject.layer,owned:owners.ContainsKey(r),native:owners.TryGetValue(r,out var g)&&g.TryGetComponent<ReefStableLod>(out var stable)&&stable.questFogLevels)))
   Debug.Log($"CORAL_COVERAGE {stage} {batch.Key} count={batch.Count()} example={batch.First().name}");
  if(stage=="quest")Require(corals.Length>0&&corals.All(r=>r.gameObject.layer==8&&owners.ContainsKey(r)),"coral missing layer or LOD");
  Debug.Log($"FOG_GROUPS {stage} enabled={count} disabled={disabled} renderers={owners.Count}");
 }
 public static void EnvironmentCheck(){
  ReefCoralGrounding.Run();
  Run();
  ReefCollisionValidation.Run();
  Debug.Log("REEF_ENVIRONMENT_VALIDATED");
 }
 public static void Run(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  var camera=Camera.main;var atmosphere=UnityEngine.Object.FindFirstObjectByType<ReefAtmosphere>();
  CheckGroups("authored");
  Check(camera,atmosphere,"authored");QuestReefBuild.OptimizeScene();
  CheckGroups("quest");

  atmosphere.enabled=false;atmosphere.enabled=true;Check(camera,atmosphere,"quest");
  float far=camera.farClipPlane;camera.farClipPlane=20;atmosphere.Apply(camera);Require(RenderSettings.fogEndDistance<=16.001f,"short far plane");camera.farClipPlane=far;
  var layers=camera.layerCullDistances;layers[0]=15;camera.layerCullDistances=layers;atmosphere.Apply(camera);Require(RenderSettings.fogEndDistance<=12.001f,"layer culling");
  foreach(string name in new[]{"Underwater/Blue Water Column","Underwater/Water Surface From Below","Underwater/Quest Reef","Underwater/Blue Ink"}){var shader=Shader.Find(name);if(shader)Require(!UnityEditor.ShaderUtil.ShaderHasError(shader),"shader "+name);}
  foreach(var group in UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)){
   if(!group.enabled||group.lodCount==0)continue;
   var first=group.GetLODs()[0].renderers;
   Require(Array.Exists(first,r=>r),"empty first level "+group.name);
   ReefStableLod.Pin(group);
   if(group.TryGetComponent<ReefStableLod>(out var stable)&&stable.questFogLevels){
    var s=group.transform.lossyScale;
    float radius=group.size*.5f*Mathf.Max(Mathf.Abs(s.x),Mathf.Max(Mathf.Abs(s.y),Mathf.Abs(s.z)));
    float last=1;
    foreach(var level in group.GetLODs()){
     float h=level.screenRelativeTransitionHeight;
     Require(h>0&&h<last&&radius*.6f/h-radius>=79.99f,"unsafe fog level "+group.name);
     last=h;
    }
   }
   Require(group.fadeMode==LODFadeMode.None,"active fade "+group.name);
  }
  camera.farClipPlane=33;camera.useOcclusionCulling=false;
  bool fadePassed=RenderFade(camera,atmosphere);CaptureWorld(camera,atmosphere);
  CheckCull(camera,atmosphere);
  Require(fadePassed,"rendered monotonic fade or full opacity");
  Debug.Log("REEF_FOG_VALIDATED authored/quest/depth/rotation/far/layer limits/rendered fade; no headset FPS claim");
 }
 static void Check(Camera c,ReefAtmosphere a,string label){
  foreach(var position in new[]{new Vector3(0,1,0),new Vector3(0,-20,20),new Vector3(20,-42,0)})foreach(float yaw in new[]{0f,90f,180f,270f}){c.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));a.Apply(c);Require(RenderSettings.fogMode==FogMode.Linear,"mode");Require(RenderSettings.fogStartDistance>0&&RenderSettings.fogStartDistance<RenderSettings.fogEndDistance,"range");Require(RenderSettings.fogEndDistance<=c.farClipPlane*.801f,"safety");Require(RenderSettings.fogEndDistance>5,"near visibility");}
  Debug.Log($"REEF_FOG {label} far={c.farClipPlane} start={RenderSettings.fogStartDistance} end={RenderSettings.fogEndDistance}");
 }
 static void Require(bool pass,string message){if(!pass)throw new Exception("Fog validation: "+message);}
 static bool RenderFade(Camera c,ReefAtmosphere a){
  bool passed=true;
  c.layerCullDistances=new float[32];c.cullingMask=1<<31;c.transform.SetPositionAndRotation(new Vector3(800,0,800),Quaternion.identity);a.Apply(c);c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=RenderSettings.fogColor;
  var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);cube.layer=31;cube.transform.localScale=Vector3.one*2;
  var mat=new Material(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?ReefUrpMaterials.Lit:Shader.Find("Underwater/Quest Reef"));mat.color=Color.black;cube.GetComponent<Renderer>().sharedMaterial=mat;
  var rt=new RenderTexture(64,64,24);var pixels=new Texture2D(64,64,TextureFormat.RGB24,false);c.targetTexture=rt;float end=RenderSettings.fogEndDistance,start=RenderSettings.fogStartDistance;float previous=100;
  foreach(string path in new[]{"Assets/UnderwaterArt/Materials/JellyTissue.mat","Assets/Ocean/Resources/ReefHazardGlow.mat"}){
   var tissue=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
   Require(tissue&&tissue.shader.name=="Underwater/Fogged Transparent Lit","transparent shader "+path);
   cube.GetComponent<Renderer>().sharedMaterial=tissue;
   cube.transform.position=c.transform.position+Vector3.forward*(end*.97f+1);
   cube.SetActive(false);var water=Sample(c,rt,pixels);cube.SetActive(true);var far=Sample(c,rt,pixels);
   Require(!UnityEditor.ShaderUtil.ShaderHasError(tissue.shader)&&(far-water).maxColorComponent<.005f&&(water-far).maxColorComponent<.005f,"transparent fog "+path);
  }
  cube.GetComponent<Renderer>().sharedMaterial=mat;
  // Moving the probe changes the projected caustic pattern even before fog
  // starts. Measure monotonic extinction with constant illumination, then
  // repeat with the authored lighting to check near visibility and opacity.
  var optics=Shader.GetGlobalVector("_ReefDepthOptics");
  float Sweep(bool isolate){
   float last=100;
   for(int i=0;i<=12;i++){
    float distance=Mathf.Lerp(start*.5f,end+2,i/12f);
    cube.transform.position=c.transform.position+Vector3.forward*(distance+1);
    cube.SetActive(false);
    Color background=Sample(c,rt,pixels);
    cube.SetActive(true);
    Color actual=Sample(c,rt,pixels);
    float delta=Mathf.Max(Mathf.Abs(actual.r-background.r),Mathf.Abs(actual.g-background.g),Mathf.Abs(actual.b-background.b));
    if((i==0&&delta<=.05f)||(isolate&&delta>last+.025f)||(distance>=end&&delta>=.015f)||float.IsNaN(delta)){
     passed=false;
     Debug.LogError($"FOG_FADE_FAILED isolated={isolate} sample={i} distance={distance} previous={last} contrast={delta}");
    }
    Debug.Log($"FOG_PROBE isolated={isolate} sample={i} contrast={delta}");
    last=delta;
   }
   return last;
  }
  try{
   var constant=optics;
   constant.w=1;
   Shader.SetGlobalVector("_ReefDepthOptics",constant);
   Sweep(true);
  }finally{Shader.SetGlobalVector("_ReefDepthOptics",optics);}
  previous=Sweep(false);
  Debug.Log($"REEF_FOG_RENDERED samples=26 start={start} end={end} finalContrast={previous} passed={passed}");c.targetTexture=null;RenderTexture.active=null;UnityEngine.Object.DestroyImmediate(cube);UnityEngine.Object.DestroyImmediate(mat);UnityEngine.Object.DestroyImmediate(pixels);rt.Release();UnityEngine.Object.DestroyImmediate(rt);
  return passed;
 }
 static Color Sample(Camera c,RenderTexture rt,Texture2D pixels){c.Render();RenderTexture.active=rt;pixels.ReadPixels(new Rect(0,0,64,64),0,0);pixels.Apply();return pixels.GetPixel(32,32);}
 static void CheckCull(Camera c,ReefAtmosphere a){
  var rt=new RenderTexture(320,180,24);
  var pixels=new Texture2D(320,180,TextureFormat.RGB24,false);
  c.targetTexture=rt;
  Color32[] Read(){
   c.Render();RenderTexture.active=rt;
   pixels.ReadPixels(new Rect(0,0,320,180),0,0);pixels.Apply();
   return pixels.GetPixels32();
  }
  int changed=0,views=0,maxDelta=0,edgePixels=0,edgePeak=0;
  long extraTriangles=0;int extraBoxes=0;
  var groups=UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None);
  var centers=OceanWorld.Centers;
  for(int index=0;index<centers.Length;index++)for(int sample=0;sample<14;sample++){
   var center=centers[index];
   var next=centers[(index+1)%centers.Length];
   var position=sample<8?center:Vector3.Lerp(center,next,(sample-7)/7f);
   var rotation=sample<8?Quaternion.Euler(sample%2==0?5:sample%4==1?-30:30,45*sample,0):Quaternion.LookRotation(next-center);
   c.transform.SetPositionAndRotation(position+Vector3.up*2,rotation);
   a.Apply(c);
   Require(!c.layerCullSpherical&&Array.TrueForAll(c.layerCullDistances,d=>d==0),"restore scenery");
   float depth=ReefAtmosphere.DepthBlend(8-c.transform.position.y);
   a.ApplyVisibility(c,depth,true);
   float end=RenderSettings.fogEndDistance;
   c.layerCullDistances=new float[32];
   foreach(var g in groups)if(g.enabled)g.ForceLOD(0);
   var control=Read();
   var before=Read();

   foreach(var g in groups)ReefStableLod.Pin(g);
   a.ApplyVisibility(c,depth,true);
   a.ApplyVisibility(c,depth,true);
   var limits=c.layerCullDistances;
   Require(!c.layerCullSpherical&&Mathf.Approximately(limits[8],end+3),"scenery cutoff");
   a.CullCorals(c,false);
   var planar=Read();
   a.CullCorals(c);
   var planes=GeometryUtility.CalculateFrustumPlanes(c);
   planes[5]=new Plane(-c.transform.forward,c.transform.position+c.transform.forward*limits[8]);
   foreach(var r in a.questCorals)if(r.forceRenderingOff&&GeometryUtility.TestPlanesAABB(planes,r.bounds)){
    extraBoxes++;
    extraTriangles+=ReefLodAudit.Triangles(ReefLodAudit.MeshOf(r));
   }
   var after=Read();views++;
   a.CullCorals(null);
   Require(Array.TrueForAll(a.questCorals,r=>!r.forceRenderingOff),"restore coral visibility");
   int noise=0,diff=0,peak=0;
   for(int i=0;i<after.Length;i++){
    if(!planar[i].Equals(after[i])){
     edgePixels++;
     var u=planar[i];var v=after[i];
     edgePeak=Math.Max(edgePeak,Math.Max(Math.Abs(u.r-v.r),Math.Max(Math.Abs(u.g-v.g),Math.Abs(u.b-v.b))));
    }
    if(!control[i].Equals(before[i]))noise++;
    if(!before[i].Equals(after[i])){
     diff++;
     var b=before[i];var d=after[i];
     peak=Math.Max(peak,Math.Max(Math.Abs(b.r-d.r),Math.Max(Math.Abs(b.g-d.g),Math.Abs(b.b-d.b))));
    }
   }
   if(diff>0||noise>0)Debug.Log($"CULL_VIEW {views} noise={noise} diff={diff} peak={peak}");
   if(peak>2){
    // Isolate the two cutoffs and native LOD selection without changing acceptance.
    int Peak(Color32[] image){
     int p=0;
     for(int j=0;j<image.Length;j++){
      var x=before[j];var y=image[j];
      p=Math.Max(p,Math.Max(Math.Abs(x.r-y.r),Math.Max(Math.Abs(x.g-y.g),Math.Abs(x.b-y.b))));
     }
     return p;
    }
    int layerAndLod=Peak(Read());
    c.layerCullDistances=new float[32];
    int lodOnly=Peak(Read());
    foreach(var g in groups)if(g.enabled)g.ForceLOD(0);
    c.layerCullDistances=limits;
    int layerOnly=Peak(Read());
    foreach(var g in groups)ReefStableLod.Pin(g);
    Debug.Log($"CULL_DIAGNOSTIC view={views} layerAndLod={layerAndLod} lodOnly={lodOnly} layerOnly={layerOnly}");
   }
   changed+=diff;
   maxDelta=Math.Max(maxDelta,peak);
  }
  a.Apply(c);c.targetTexture=null;RenderTexture.active=null;rt.Release();
  UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(pixels);
  Debug.Log($"CORAL_PLANAR extraBoxes={extraBoxes} candidateTriangles={extraTriangles}");
  Debug.Log($"REEF_CULL views={views} changedPixels={changed} maxDelta={maxDelta}");
  Debug.Log($"CORAL_EDGE views={views} changedPixels={edgePixels} maxDelta={edgePeak}");
  Require(edgePeak<=2 && edgePixels*10000L<views*320*180,"coral edge plane difference exceeds tolerance");
  // Allow at most two 8-bit steps and less than 0.01% of sampled pixels.
  Require(maxDelta<=2 && changed*10000L<views*320*180,"scenery difference exceeds tolerance");
 }
 static void CaptureWorld(Camera c,ReefAtmosphere a){
  c.cullingMask=-1;var rt=new RenderTexture(640,360,24);var image=new Texture2D(640,360,TextureFormat.RGB24,false);c.targetTexture=rt;c.aspect=640f/360;
  System.IO.Directory.CreateDirectory("Renders/Fog");
  var shallow=OceanWorld.Centers[0];
  c.transform.SetPositionAndRotation(new Vector3(shallow.x,0,shallow.z),Quaternion.Euler(-90,0,0));
  a.Apply(c);c.Render();RenderTexture.active=rt;
  image.ReadPixels(new Rect(0,0,640,360),0,0);image.Apply();
  System.IO.File.WriteAllBytes("Renders/Fog/SurfaceUp.png",image.EncodeToPNG());
  for(int i=0;i<OceanWorld.Centers.Length;i++){var center=OceanWorld.Centers[i];c.transform.position=center+new Vector3(0,2,-5);c.transform.LookAt(center+new Vector3(0,1,15));a.Apply(c);c.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,640,360),0,0);image.Apply();System.IO.File.WriteAllBytes($"Renders/Fog/Habitat{i}.png",image.EncodeToPNG());}
  c.targetTexture=null;RenderTexture.active=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);
 }
}
}
