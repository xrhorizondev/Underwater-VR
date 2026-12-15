using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Underwater {
// Animate stock material properties; no custom shader or render feature.
public sealed class ReefUrpWater:MonoBehaviour {
 ReefAtmosphere atmosphere;Material originalSky,sky,surface;Camera view;
 readonly List<(Renderer renderer,Material[] materials)> originals=new();
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Install(){if(!GraphicsSettings.currentRenderPipeline)return;var atmosphere=FindFirstObjectByType<ReefAtmosphere>();if(atmosphere&&!atmosphere.GetComponent<ReefUrpWater>())atmosphere.gameObject.AddComponent<ReefUrpWater>();}
 void Start(){Initialize();}
 public void Initialize(){
  if(sky)return;atmosphere=GetComponent<ReefAtmosphere>();view=Camera.main;
  if(!atmosphere||!atmosphere.waterBackground||atmosphere.waterBackground.shader.name!="Skybox/Panoramic")return;
  originalSky=atmosphere.waterBackground;sky=new Material(originalSky);atmosphere.waterBackground=sky;RenderSettings.skybox=sky;
  if(view)view.clearFlags=CameraClearFlags.Skybox;
  foreach(var renderer in FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None)) {
   var before=renderer.sharedMaterials;var after=(Material[])before.Clone();bool changed=false;
   for(int i=0;i<after.Length;i++)if(after[i]&&after[i].name=="17 Surface refraction") {
    if(!surface)surface=new Material(after[i]);after[i]=surface;changed=true;
   }
   if(changed){originals.Add((renderer,before));renderer.sharedMaterials=after;}
  }
 }
 public void Apply(float time){
  if(!sky)return;
  var water=RenderSettings.fogColor;var shallow=atmosphere.shallowWater;
  sky.SetColor("_Tint",BackgroundTint(water,shallow));
  sky.SetFloat("_Rotation",Mathf.Repeat(time*.12f,360));
  if(surface){surface.color=water;surface.mainTextureOffset=new Vector2(time*.008f,-time*.005f);}
 }
 public static Color BackgroundTint(Color water,Color source){
  // Stock skybox multiplies by unity_ColorSpaceDouble. Do colour ratios in
  // the shader's working space so fog and panorama agree at every depth.
  bool linear=QualitySettings.activeColorSpace==ColorSpace.Linear;
  if(linear){water=water.linear;source=source.linear;}
  float scale=linear?1/4.5947938f:.5f;
  var tint=new Color(scale*water.r/Mathf.Max(.000001f,source.r),scale*water.g/Mathf.Max(.000001f,source.g),scale*water.b/Mathf.Max(.000001f,source.b),1);
  return linear?tint.gamma:tint;
 }
 void LateUpdate(){Apply(Time.time);}
 void OnDestroy(){
  foreach(var entry in originals)if(entry.renderer)entry.renderer.sharedMaterials=entry.materials;
  if(atmosphere&&atmosphere.waterBackground==sky)atmosphere.waterBackground=originalSky;
  if(RenderSettings.skybox==sky)RenderSettings.skybox=originalSky;
  if(sky){if(Application.isPlaying)Destroy(sky);else DestroyImmediate(sky);}
  if(surface){if(Application.isPlaying)Destroy(surface);else DestroyImmediate(surface);}
 }
}
}
