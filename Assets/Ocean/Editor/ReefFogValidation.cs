using System;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
public static class ReefFogValidation {
 public static void EnvironmentCheck(){
  ReefCoralGrounding.Run();
  Run();
  ReefCollisionValidation.Run();
  Debug.Log("REEF_ENVIRONMENT_VALIDATED");
 }
 public static void Run(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  var camera=Camera.main;var atmosphere=UnityEngine.Object.FindFirstObjectByType<ReefAtmosphere>();
  Check(camera,atmosphere,"authored");QuestReefBuild.OptimizeScene();
  foreach(var g in UnityEngine.Object.FindObjectsByType<ReefStableLod>(FindObjectsSortMode.None))ReefStableLod.ConfigureCoral(g.GetComponent<LODGroup>());
  atmosphere.enabled=false;atmosphere.enabled=true;Check(camera,atmosphere,"quest");
  float far=camera.farClipPlane;camera.farClipPlane=20;atmosphere.Apply(camera);Require(RenderSettings.fogEndDistance<=16.001f,"short far plane");camera.farClipPlane=far;
  var layers=camera.layerCullDistances;layers[0]=15;camera.layerCullDistances=layers;atmosphere.Apply(camera);Require(RenderSettings.fogEndDistance<=12.001f,"layer culling");
  foreach(string name in new[]{"Underwater/Blue Water Column","Underwater/Water Surface From Below","Underwater/Quest Reef","Underwater/Blue Ink"}){var shader=Shader.Find(name);if(shader)Require(!UnityEditor.ShaderUtil.ShaderHasError(shader),"shader "+name);}
  foreach(var group in UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)){
   if(!group.enabled||group.lodCount==0)continue;
   var first=group.GetLODs()[0].renderers;
   Require(Array.Exists(first,r=>r),"empty first level "+group.name);
   ReefStableLod.Pin(group);
   Require(group.fadeMode==LODFadeMode.None,"active fade "+group.name);
  }
  camera.farClipPlane=33;camera.useOcclusionCulling=false;
  RenderFade(camera,atmosphere);CaptureWorld(camera,atmosphere);
  CheckCull(camera,atmosphere);
  Debug.Log("REEF_FOG_VALIDATED authored/quest/depth/rotation/far/layer limits/rendered fade; no headset FPS claim");
 }
 static void Check(Camera c,ReefAtmosphere a,string label){
  foreach(var position in new[]{new Vector3(0,1,0),new Vector3(0,-20,20),new Vector3(20,-42,0)})foreach(float yaw in new[]{0f,90f,180f,270f}){c.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));a.Apply(c);Require(RenderSettings.fogMode==FogMode.Linear,"mode");Require(RenderSettings.fogStartDistance>0&&RenderSettings.fogStartDistance<RenderSettings.fogEndDistance,"range");Require(RenderSettings.fogEndDistance<=c.farClipPlane*.801f,"safety");Require(RenderSettings.fogEndDistance>5,"near visibility");}
  Debug.Log($"REEF_FOG {label} far={c.farClipPlane} start={RenderSettings.fogStartDistance} end={RenderSettings.fogEndDistance}");
 }
 static void Require(bool pass,string message){if(!pass)throw new Exception("Fog validation: "+message);}
 static void RenderFade(Camera c,ReefAtmosphere a){
  c.layerCullDistances=new float[32];c.cullingMask=1<<31;c.transform.SetPositionAndRotation(new Vector3(800,0,800),Quaternion.identity);a.Apply(c);c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=RenderSettings.fogColor;
  var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);cube.layer=31;cube.transform.localScale=Vector3.one*2;
  var mat=new Material(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?ReefUrpMaterials.Lit:Shader.Find("Underwater/Quest Reef"));mat.color=Color.black;cube.GetComponent<Renderer>().sharedMaterial=mat;
  var rt=new RenderTexture(64,64,24);var pixels=new Texture2D(64,64,TextureFormat.RGB24,false);c.targetTexture=rt;float end=RenderSettings.fogEndDistance,start=RenderSettings.fogStartDistance;float previous=100;
  // Distance sweep: central rendered contrast must vanish before culling.
  for(int i=0;i<=12;i++){float distance=Mathf.Lerp(start*.5f,end+2,i/12f);cube.transform.position=c.transform.position+Vector3.forward*(distance+1);cube.SetActive(false);Color background=Sample(c,rt,pixels);cube.SetActive(true);Color actual=Sample(c,rt,pixels);float delta=Mathf.Max(Mathf.Abs(actual.r-background.r),Mathf.Abs(actual.g-background.g),Mathf.Abs(actual.b-background.b));if(i==0)Require(delta>.05f,"near object is visible");Require(delta<=previous+.025f,"rendered monotonic fade");if(distance>=end)Require(delta<.015f,"rendered full opacity");previous=delta;}
  Debug.Log($"REEF_FOG_RENDERED samples=13 start={start} end={end} finalContrast={previous}");c.targetTexture=null;RenderTexture.active=null;UnityEngine.Object.DestroyImmediate(cube);UnityEngine.Object.DestroyImmediate(mat);UnityEngine.Object.DestroyImmediate(pixels);rt.Release();UnityEngine.Object.DestroyImmediate(rt);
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
  int changed=0,views=0,maxDelta=0;
  foreach(var center in OceanWorld.Centers)for(int yaw=0;yaw<360;yaw+=90){
   c.transform.SetPositionAndRotation(center+Vector3.up*2,Quaternion.Euler(5,yaw,0));
   a.Apply(c);
   Require(c.layerCullDistances[8]==0,"restore scenery");
   float depth=ReefAtmosphere.DepthBlend(8-c.transform.position.y);
   a.ApplyVisibility(c,depth,true);
   float end=RenderSettings.fogEndDistance;
   c.layerCullDistances=new float[32];
   var control=Read();
   var before=Read();

   a.ApplyVisibility(c,depth,true);
   a.ApplyVisibility(c,depth,true);
   Require(Mathf.Approximately(c.layerCullDistances[8],end+3),"scenery cutoff");
   var after=Read();views++;
   int noise=0,diff=0,peak=0;
   for(int i=0;i<after.Length;i++){
    if(!control[i].Equals(before[i]))noise++;
    if(!before[i].Equals(after[i])){
     diff++;
     var b=before[i];var d=after[i];
     peak=Math.Max(peak,Math.Max(Math.Abs(b.r-d.r),Math.Max(Math.Abs(b.g-d.g),Math.Abs(b.b-d.b))));
    }
   }
   if(diff>0||noise>0)Debug.Log($"CULL_VIEW {views} noise={noise} diff={diff} peak={peak}");
   changed+=diff;
   maxDelta=Math.Max(maxDelta,peak);
  }
  a.Apply(c);c.targetTexture=null;RenderTexture.active=null;rt.Release();
  UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(pixels);
  Debug.Log($"REEF_CULL views={views} changedPixels={changed} maxDelta={maxDelta}");
  // Allow at most two 8-bit steps and less than 0.01% of sampled pixels.
  Require(maxDelta<=2 && changed*10000L<views*320*180,"scenery difference exceeds tolerance");
 }
 static void CaptureWorld(Camera c,ReefAtmosphere a){
  c.cullingMask=-1;var rt=new RenderTexture(640,360,24);var image=new Texture2D(640,360,TextureFormat.RGB24,false);c.targetTexture=rt;c.aspect=640f/360;
  System.IO.Directory.CreateDirectory("Renders/Fog");
  for(int i=0;i<3;i++){var center=OceanWorld.Centers[i];c.transform.position=center+new Vector3(0,2,-5);c.transform.LookAt(center+new Vector3(0,1,15));a.Apply(c);c.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,640,360),0,0);image.Apply();System.IO.File.WriteAllBytes($"Renders/Fog/Habitat{i}.png",image.EncodeToPNG());}
  c.targetTexture=null;RenderTexture.active=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);
 }
}
}
