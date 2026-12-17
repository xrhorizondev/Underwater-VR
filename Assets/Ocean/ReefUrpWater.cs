using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Underwater {
// Fixed world-space sea surface with GPU-driven flowing and deforming ripples.
public sealed class ReefUrpWater:MonoBehaviour {
 ReefAtmosphere atmosphere;Material originalSky,sky,surface;Camera view;
 GameObject surfacePlane;Mesh surfaceMesh;
 readonly List<(Renderer renderer,bool enabled)> hiddenSurfaces=new();
 readonly List<(Renderer renderer,Material[] materials)> originals=new();
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Install(){if(!GraphicsSettings.currentRenderPipeline)return;var atmosphere=FindFirstObjectByType<ReefAtmosphere>();if(atmosphere&&!atmosphere.GetComponent<ReefUrpWater>())atmosphere.gameObject.AddComponent<ReefUrpWater>();}
 void Start(){Initialize();}
 public void Initialize(){
  if(sky)return;atmosphere=GetComponent<ReefAtmosphere>();view=Camera.main;
  if(!atmosphere||!atmosphere.waterBackground||atmosphere.waterBackground.shader.name!="Skybox/Panoramic")return;
  originalSky=atmosphere.waterBackground;sky=new Material(originalSky);atmosphere.waterBackground=sky;RenderSettings.skybox=sky;
  // A panorama behind fully fogged geometry reveals its silhouette at the far clip.
  if(view)view.clearFlags=CameraClearFlags.SolidColor;
  foreach(var renderer in FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None)) {
   var before=renderer.sharedMaterials;var after=(Material[])before.Clone();bool changed=false;
   for(int i=0;i<after.Length;i++)if(after[i]&&after[i].name=="17 Surface refraction") {
    if(!surface){surface=new Material(after[i]);surface.mainTextureOffset=Vector2.zero;}after[i]=surface;changed=true;
   }
   if(changed){originals.Add((renderer,before));renderer.sharedMaterials=after;
    if(System.Array.TrueForAll(before,m=>m&&m.name=="17 Surface refraction")){hiddenSurfaces.Add((renderer,renderer.enabled));renderer.enabled=false;}
   }
  }
  if(surface){
   surfaceMesh=new Mesh{name="World sea surface quad"};
   surfaceMesh.vertices=new[]{new Vector3(-160,0,-100),new Vector3(-160,0,500),new Vector3(160,0,500),new Vector3(160,0,-100)};
   surfaceMesh.uv=new[]{new Vector2(-160/256f,-100/256f),new Vector2(-160/256f,500/256f),new Vector2(160/256f,500/256f),new Vector2(160/256f,-100/256f)};
   surfaceMesh.triangles=new[]{0,1,2,0,2,3};surfaceMesh.RecalculateNormals();surfaceMesh.RecalculateBounds();
   surfacePlane=new GameObject("Sea surface plane | fixed Y=8");surfacePlane.transform.position=new Vector3(0,8,0);
   surfacePlane.transform.SetParent(transform,true);surfacePlane.AddComponent<MeshFilter>().sharedMesh=surfaceMesh;
   var renderer=surfacePlane.AddComponent<MeshRenderer>();renderer.sharedMaterial=surface;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
   Shader.SetGlobalTexture("_ReefSurfaceRipples",surface.mainTexture);
  }
 }
 public void Apply(float time){
  if(!sky)return;
  var water=RenderSettings.fogColor;var shallow=atmosphere.shallowWater;
  sky.SetColor("_Tint",BackgroundTint(water,shallow));
  sky.SetFloat("_Rotation",0);
  // The nearby underside must remain visibly lighter than the water column.
  // Native fog still merges the distant surface into the matching background.
  float depth=view?8-view.transform.position.y:0;
  Shader.SetGlobalFloat("_ReefTime",time);
  if(surface)surface.color=SurfaceColor(water,depth);
 }
 public static Color SurfaceColor(Color water,float depth){
  return Color.Lerp(water,new Color(.28f,.86f,.96f),.7f*(1-ReefAtmosphere.DepthBlend(depth)));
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
  foreach(var entry in hiddenSurfaces)if(entry.renderer)entry.renderer.enabled=entry.enabled;
  foreach(var entry in originals)if(entry.renderer)entry.renderer.sharedMaterials=entry.materials;
  if(atmosphere&&atmosphere.waterBackground==sky)atmosphere.waterBackground=originalSky;
  if(RenderSettings.skybox==sky)RenderSettings.skybox=originalSky;
  if(sky){if(Application.isPlaying)Destroy(sky);else DestroyImmediate(sky);}
  if(surface){if(Application.isPlaying)Destroy(surface);else DestroyImmediate(surface);}
  if(surfacePlane){if(Application.isPlaying)Destroy(surfacePlane);else DestroyImmediate(surfacePlane);}
  if(surfaceMesh){if(Application.isPlaying)Destroy(surfaceMesh);else DestroyImmediate(surfaceMesh);}
 }
}
}
