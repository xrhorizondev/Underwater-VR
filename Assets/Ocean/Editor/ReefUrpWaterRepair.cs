using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Underwater.Editor {
public static class ReefUrpWaterRepair {
 const string Folder="Assets/UnderwaterArt/UrpWater",Output="Renders/URPWater/";
 [MenuItem("Underwater/Restore stock URP water")]
 public static void Run(){
  ReefDepthZonesSetup.Install();
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  var atmosphere=UnityEngine.Object.FindFirstObjectByType<ReefAtmosphere>();if(!atmosphere||!atmosphere.caustics)throw new Exception("Missing water atmosphere/caustics");
  ValidateDepthColors(atmosphere);
  Directory.CreateDirectory(Folder);Directory.CreateDirectory(Output);
  var target=RenderTexture.GetTemporary(512,512,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);Graphics.Blit(atmosphere.caustics,target);
  var previous=RenderTexture.active;RenderTexture.active=target;var caustics=new Texture2D(512,512,TextureFormat.RGB24,false,true);caustics.ReadPixels(new Rect(0,0,512,512),0,0);caustics.Apply();RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);
  // Mirror the source into a periodic tile so scrolling never exposes a hard border.
  var seamless=new Texture2D(512,512,TextureFormat.RGB24,false,true);
  for(int y=0;y<512;y++)for(int x=0;x<512;x++)seamless.SetPixel(x,y,caustics.GetPixel(x<256?x*2:(511-x)*2,y<256?y*2:(511-y)*2));
  UnityEngine.Object.DestroyImmediate(caustics);caustics=seamless;
  var panorama=new Texture2D(1024,512,TextureFormat.RGB24,false);var waves=new Texture2D(512,512,TextureFormat.RGB24,false);
  Color water=atmosphere.shallowWater;var sun=new Vector3(.3f,.92f,.15f).normalized;
  for(int y=0;y<512;y++)for(int x=0;x<1024;x++){
   float latitude=((y+.5f)/512-.5f)*Mathf.PI,longitude=(x+.5f)/1024*Mathf.PI*2;
   var direction=new Vector3(Mathf.Cos(latitude)*Mathf.Cos(longitude),Mathf.Sin(latitude),Mathf.Cos(latitude)*Mathf.Sin(longitude));
   float upper=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.05f,.95f,direction.y));
   float ripple=caustics.GetPixelBilinear(Mathf.Repeat(direction.x/Mathf.Max(.2f,direction.y)*2.4f,1),Mathf.Repeat(direction.z/Mathf.Max(.2f,direction.y)*2.4f,1)).r;
   // The far-clipped surface converges to fog. Keep the background at that
   // exact colour near the horizon so its edge cannot form a second layer.
   Color color=water;
   color+=new Color(.025f,.13f,.16f)*ripple*upper;
   color+=new Color(.07f,.2f,.22f)*Mathf.Pow(Mathf.Max(0,Vector3.Dot(direction,sun)),28)*upper;
   color.a=1;panorama.SetPixel(x,y,color);
  }
  for(int y=0;y<512;y++)for(int x=0;x<512;x++){float v=.72f+.28f*caustics.GetPixel(x,y).r;waves.SetPixel(x,y,new Color(v,v,v,1));}
  File.WriteAllBytes(Folder+"/WaterColumn.png",panorama.EncodeToPNG());File.WriteAllBytes(Folder+"/SurfaceRipples.png",waves.EncodeToPNG());
  UnityEngine.Object.DestroyImmediate(panorama);UnityEngine.Object.DestroyImmediate(waves);UnityEngine.Object.DestroyImmediate(caustics);
  AssetDatabase.Refresh();
  foreach(var name in new[]{"WaterColumn","SurfaceRipples"}){var importer=(TextureImporter)AssetImporter.GetAtPath(Folder+"/"+name+".png");importer.wrapMode=TextureWrapMode.Repeat;importer.mipmapEnabled=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();}
  var background=atmosphere.waterBackground;background.shader=Shader.Find("Skybox/Panoramic");background.shaderKeywords=Array.Empty<string>();background.SetTexture("_MainTex",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/WaterColumn.png"));background.SetColor("_Tint",new Color(.5f,.5f,.5f));background.SetFloat("_Exposure",1);background.SetFloat("_Mapping",1);background.SetFloat("_ImageType",0);EditorUtility.SetDirty(background);
  background.SetColor("_Tint",ReefUrpWater.BackgroundTint(water,water));
  var surface=AssetDatabase.LoadAssetAtPath<Material>("Assets/UnderwaterArt/Materials/17 Surface refraction.mat");surface.shader=Shader.Find("Underwater/Animated Sea Surface");surface.shaderKeywords=Array.Empty<string>();ReefUrpMaterials.Surface(surface,false,false);surface.SetFloat("_Cull",0);surface.color=water;surface.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/SurfaceRipples.png");surface.mainTextureScale=Vector2.one*64;surface.SetShaderPassEnabled("ShadowCaster",false);EditorUtility.SetDirty(surface);AssetDatabase.SaveAssets();
  if(ShaderUtil.ShaderHasError(surface.shader)||ShaderUtil.ShaderHasError(background.shader))throw new Exception("Stock water shader compilation failed");
  var controller=atmosphere.gameObject.AddComponent<ReefUrpWater>();controller.Initialize();
  var camera=Camera.main;ValidateVisibleSurface(atmosphere,controller,camera);ValidateSpatialZones(atmosphere,controller,camera);
  atmosphere.Apply(camera);controller.Apply(12);Capture(camera,"Forward");
  camera.transform.rotation=Quaternion.Euler(-65,camera.transform.eulerAngles.y,0);Capture(camera,"Up");
  // Skybox remains visible beyond the scene's short far plane, at every depth.
  camera.cullingMask=0;camera.transform.rotation=Quaternion.Euler(-65,0,0);Capture(camera,"Background");
  camera.transform.position=new Vector3(camera.transform.position.x,-45,camera.transform.position.z);atmosphere.Apply(camera);controller.Apply(12);Capture(camera,"DeepBackground");
  camera.transform.position=new Vector3(camera.transform.position.x,8-30,camera.transform.position.z);atmosphere.Apply(camera);controller.Apply(12);Capture(camera,"MediumBackground");
  foreach(float depth in new[]{0f,-45f}){
   camera.transform.SetPositionAndRotation(new Vector3(0,depth,0),Quaternion.identity);camera.cullingMask=1<<31;
   atmosphere.Apply(camera);controller.Apply(12);Color horizon=Capture(camera,"SeamSky"+depth);
   var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);quad.layer=31;quad.transform.position=camera.transform.position+Vector3.forward*(RenderSettings.fogEndDistance+1);quad.transform.localScale=Vector3.one*10;
   var material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));material.SetColor("_BaseColor",Color.red);material.SetFloat("_Cull",0);quad.GetComponent<Renderer>().sharedMaterial=material;
   Color fog=Capture(camera,"SeamFog"+depth);UnityEngine.Object.DestroyImmediate(quad);UnityEngine.Object.DestroyImmediate(material);
   float error=Mathf.Max(Mathf.Abs(horizon.r-fog.r),Mathf.Abs(horizon.g-fog.g),Mathf.Abs(horizon.b-fog.b));
   if(error>2/255f)throw new Exception("Water/fog seam mismatch at depth "+depth+": "+error);
   Debug.Log("URP_WATER_SEAM depth="+depth+" maxChannelError="+error);
  }
  File.WriteAllText(Output+"Validation.json","{\"passed\":true,\"customShaders\":2,\"captures\":15,\"depthSamples\":850,\"spatialZones\":true}");
  Debug.Log("URP_WATER_VALIDATED depth-zone colour pass, panoramic background and double-sided animated Unlit surface; 15 nonblack, nonmagenta captures");
 }
 static void ValidateSpatialZones(ReefAtmosphere atmosphere,ReefUrpWater controller,Camera camera){
  Vector3 position=camera.transform.position;Quaternion rotation=camera.transform.rotation;int mask=camera.cullingMask;
  camera.cullingMask=0;camera.transform.position=new Vector3(0,-7,0);
  atmosphere.Apply(camera);controller.Apply(12);
  camera.transform.rotation=Quaternion.Euler(-65,0,0);Color up=Capture(camera,"ZonesUp");
  camera.transform.rotation=Quaternion.Euler(65,0,0);Color down=Capture(camera,"ZonesDown");
  camera.transform.rotation=Quaternion.identity;Capture(camera,"ZonesForward");
  if(up.grayscale<down.grayscale+.015f)throw new Exception("Water above must be lighter than water below from one position: "+up+" / "+down);
  camera.transform.SetPositionAndRotation(position,rotation);camera.cullingMask=mask;
  Debug.Log("WATER_SPATIAL_ZONES PASSED: upward="+up+" downward="+down+" visibilityEnd="+RenderSettings.fogEndDistance);
 }
 static void ValidateVisibleSurface(ReefAtmosphere atmosphere,ReefUrpWater controller,Camera camera){
  Vector3 position=camera.transform.position;Quaternion rotation=camera.transform.rotation;
  camera.transform.SetPositionAndRotation(new Vector3(0,1,0),Quaternion.Euler(-75,0,0));
  atmosphere.Apply(camera);controller.Apply(12);
  var materials=UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
   .SelectMany(r=>r.sharedMaterials).Where(m=>m&&m.name.StartsWith("17 Surface refraction",StringComparison.Ordinal)).Distinct().ToArray();
  if(materials.Length==0)throw new Exception("Missing visible water surface materials");
  foreach(var material in materials)material.color=RenderSettings.fogColor;
  Color before=Capture(camera,"SurfaceBefore");controller.Apply(12);Color after=Capture(camera,"SurfaceAfter");
  float gain=after.grayscale-before.grayscale;
  if(gain<.02f||after.b<=after.r||after.g<=after.r)throw new Exception("Overhead light-blue surface not visible: luminance gain="+gain);
  camera.transform.rotation=Quaternion.identity;Capture(camera,"SurfaceForward");
  camera.transform.SetPositionAndRotation(position,rotation);
  Debug.Log("WATER_SURFACE_VISIBLE PASSED: rendered overhead luminance gain="+gain);
 }
 static void ValidateDepthColors(ReefAtmosphere atmosphere){
  Color previous=atmosphere.WaterAtDepth(0);
  for(int i=1;i<=850;i++){
   Color current=atmosphere.WaterAtDepth(i*.1f);
   if(current.r>previous.r+.000001f||current.g>previous.g+.000001f||current.b>previous.b+.000001f)
    throw new Exception("Water must darken continuously with depth at "+i*.1f);
   if(Mathf.Max(Mathf.Abs(current.r-previous.r),Mathf.Abs(current.g-previous.g),Mathf.Abs(current.b-previous.b))>.01f)
    throw new Exception("Visible depth colour step at "+i*.1f);
   previous=current;
  }
  Color light=atmosphere.WaterAtDepth(1.5f),medium=atmosphere.WaterAtDepth(30),dark=atmosphere.WaterAtDepth(55);
  if(light.grayscale<medium.grayscale*1.3f||medium.grayscale<dark.grayscale*1.3f)
   throw new Exception("Light, medium and dark water ranges are insufficiently distinct");
  Debug.Log("WATER_DEPTH_COLORS PASSED: 850 descent samples; distinct light/medium/dark, continuous ascent/descent");
 }
 static Color Capture(Camera camera,string name){
  var target=new RenderTexture(960,540,24);RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});var before=RenderTexture.active;RenderTexture.active=target;
  var image=new Texture2D(960,540,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,960,540),0,0);image.Apply();var pixels=image.GetPixels32();
  File.WriteAllBytes(Output+name+".png",image.EncodeToPNG());
  if(pixels.Count(c=>c.r>240&&c.b>240&&c.g<15)>pixels.Length/100||pixels.Average(c=>(int)c.b)<4)throw new Exception("Water capture failed: "+name);
  Color centre=image.GetPixel(image.width/2,image.height/2);
  RenderTexture.active=before;UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(target);return centre;
 }
}
}
