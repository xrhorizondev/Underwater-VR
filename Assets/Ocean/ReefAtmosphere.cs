using UnityEngine;
using UnityEngine.Rendering;
namespace Underwater {
 [ExecuteAlways]
 public class ReefAtmosphere:MonoBehaviour {
  Camera cachedCamera;float nextLightingUpdate;public Material waterBackground;public Texture2D caustics;public Light sunlight;public float previewTime=12;
  public Color shallowWater=new Color(.018f,.36f,.56f);public Color deepWater=new Color(.003f,.025f,.095f);
  LODGroup[] fogGroups;float nextFogScan,lodLimit=float.PositiveInfinity,lodProjection;
  void OnEnable(){fogGroups=null;}
  // Native fog uses view depth. Convert spherical LOD/layer limits to the
  // nearest depth at a frustum corner, then reserve 20% for bounds and motion.
  public void ApplyVisibility(Camera camera,float deep){
   if(!camera)return;
   float projection=ReefStableLod.CoralProjectionFactor(camera);
   bool scan=fogGroups==null||Time.realtimeSinceStartup>=nextFogScan||Mathf.Abs(projection-lodProjection)>.001f;
   float x=1/Mathf.Abs(camera.projectionMatrix.m00),y=1/Mathf.Abs(camera.projectionMatrix.m11);
   if(camera.stereoEnabled)for(int eye=0;eye<2;eye++){var p=camera.GetStereoProjectionMatrix((Camera.StereoscopicEye)eye);x=Mathf.Max(x,(1+Mathf.Abs(p.m02))/Mathf.Abs(p.m00));y=Mathf.Max(y,(1+Mathf.Abs(p.m12))/Mathf.Abs(p.m11));}
   float corner=Mathf.Sqrt(1+x*x+y*y),limit=camera.farClipPlane;
   var layers=camera.layerCullDistances;
   for(int i=0;i<layers.Length;i++)if((camera.cullingMask&(1<<i))!=0&&layers[i]>0)limit=Mathf.Min(limit,layers[i]/(camera.layerCullSpherical?corner:1));
   if(scan){fogGroups=FindObjectsByType<LODGroup>(FindObjectsSortMode.None);nextFogScan=Time.realtimeSinceStartup+5;lodProjection=projection;lodLimit=float.PositiveInfinity;
   foreach(var g in fogGroups){if(!g||!g.enabled||!g.gameObject.activeInHierarchy)continue;var lods=g.GetLODs();if(lods.Length==0)continue;float height=lods[lods.Length-1].screenRelativeTransitionHeight;if(height<=0)continue;
    var scale=g.transform.lossyScale;float size=g.size*Mathf.Max(Mathf.Abs(scale.x),Mathf.Max(Mathf.Abs(scale.y),Mathf.Abs(scale.z)));
    float radius=0;bool visible=false;Vector3 centre=g.transform.TransformPoint(g.localReferencePoint);
    foreach(var lod in lods)foreach(var r in lod.renderers)if(r&&(camera.cullingMask&(1<<r.gameObject.layer))!=0){visible=true;radius=Mathf.Max(radius,Vector3.Distance(centre,r.bounds.center)+r.bounds.extents.magnitude);}
    if(visible)lodLimit=Mathf.Min(lodLimit,Mathf.Max(.1f,size*projection/(2*height)-radius-.1f));
   }}
   limit=Mathf.Min(limit,lodLimit/corner);
   float end=Mathf.Min(limit*.8f,Mathf.Lerp(60,24,deep));
   RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=end*.18f;RenderSettings.fogEndDistance=end;
   Shader.SetGlobalVector("_ReefVisibility",new Vector4(RenderSettings.fogStartDistance,end,1,0));
  }
  public void Apply(Camera camera){
   float y=camera?camera.transform.position.y:1;float deep=Mathf.SmoothStep(0,1,Mathf.Clamp01((-y-8)/38));
   float light=Mathf.Lerp(1,.025f,deep);Shader.SetGlobalFloat("_ReefLight",light);Shader.SetGlobalFloat("_ReefTime",Application.isPlaying?Time.time:previewTime);Shader.SetGlobalTexture("_ReefCaustics",caustics);
   RenderSettings.skybox=waterBackground;RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=Color.Lerp(shallowWater,deepWater,deep);RenderSettings.fogDensity=Mathf.Lerp(Application.platform==RuntimePlatform.Android?.02f:.015f,.045f,deep);
   ApplyVisibility(camera?camera:Camera.main,deep);
   Shader.SetGlobalColor("_ReefWaterColor",QualitySettings.activeColorSpace==ColorSpace.Linear?RenderSettings.fogColor.linear:RenderSettings.fogColor);
   RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=Color.Lerp(new Color(.19f,.34f,.51f),new Color(.025f,.055f,.08f),deep);RenderSettings.ambientEquatorColor=Color.Lerp(new Color(.065f,.12f,.21f),new Color(.01f,.02f,.045f),deep);RenderSettings.ambientGroundColor=Color.Lerp(new Color(.035f,.065f,.085f),new Color(.01f,.02f,.035f),deep);RenderSettings.ambientIntensity=1;
   if(sunlight){sunlight.intensity=Mathf.Lerp(1.65f,.025f,deep);sunlight.color=Color.Lerp(new Color(.78f,.93f,1f),new Color(.28f,.52f,.8f),deep);sunlight.shadowStrength=.65f;}
   if(camera){camera.backgroundColor=RenderSettings.fogColor;camera.clearFlags=waterBackground?CameraClearFlags.Skybox:CameraClearFlags.SolidColor;}
  }
  void Update(){if(!Application.isPlaying){Apply(null);return;}Shader.SetGlobalFloat("_ReefTime",Time.time);if(Time.unscaledTime<nextLightingUpdate)return;nextLightingUpdate=Time.unscaledTime+.1f;if(!cachedCamera)cachedCamera=Camera.main;Apply(cachedCamera);}
 }
}




