using UnityEngine;
using UnityEngine.Rendering;
namespace Underwater {
 [ExecuteAlways]
 public class ReefAtmosphere:MonoBehaviour {
  Camera cachedCamera;float nextLightingUpdate;public Material waterBackground;public Texture2D caustics;public Light sunlight;public float previewTime=12;
  public Color shallowWater=new Color(.03f,.72f,.85f);public Color deepWater=new Color(.006f,.06f,.24f);
  public Color middleWater=new Color(.02f,.40f,.76f);
  [Tooltip("Water colour in the deepest range. Depth transitions blend smoothly without visible layer boundaries.")]
  public Color abyssWater=new Color(.001f,.004f,.012f);
  // Metres below the existing Y=8 surface. Smoothstep at each anchor keeps
  // both colour and its rate of change continuous as the swimmer descends.
  public static float DepthBlend(float surfaceDepth){
   float d=Mathf.Max(0,surfaceDepth);
   if(d<12)return Mathf.Lerp(0,.18f,Mathf.SmoothStep(0,1,d/12));
   if(d<30)return Mathf.Lerp(.18f,.48f,Mathf.SmoothStep(0,1,(d-12)/18));
   if(d<55)return Mathf.Lerp(.48f,.8f,Mathf.SmoothStep(0,1,(d-30)/25));
   return Mathf.Lerp(.8f,1,Mathf.SmoothStep(0,1,(d-55)/30));
  }
  public Color WaterAtDepth(float surfaceDepth){
   float d=Mathf.Max(0,surfaceDepth);
   if(d<=30)return Color.Lerp(shallowWater,middleWater,Mathf.SmoothStep(0,1,d/30));
   if(d<=55)return Color.Lerp(middleWater,deepWater,Mathf.SmoothStep(0,1,(d-30)/25));
   return Color.Lerp(deepWater,abyssWater,Mathf.SmoothStep(0,1,(d-55)/30));
  }
  [Tooltip("Preview automatic atmosphere in Edit Mode. Leave off to edit Unity Lighting settings freely.")]
  public bool previewInEditor=false;
  [Tooltip("Override the scene's ambient lighting, sunlight and skybox with depth-based lighting. Leave off to use your authored Lighting and Light settings in Play Mode and builds.")]
  public bool automaticLighting=false;
  [Tooltip("Fraction of the safe visibility range that remains clear before water haze begins.")]
  [Range(.1f,.7f)] public float fogClearFraction=.45f;
  public bool clearWater;
  [Header("Depth lighting (metres below water)")]
  public bool depthLighting;
  [Min(0)] public float startDepth=10, fullDepth=56;
  [Tooltip("Additional linear scatter at mid depth. Fades towards blue below.")]
  [Range(0,.01f)] public float greenHaze=.004f;
  [Range(0,.03f)] public float blueHaze=.009f;
  [Tooltip("Additional red attenuation per metre of underwater travel.")]
  [Range(0,.05f)] public float redLightAbsorption=.012f;
  [Header("Deep multipliers of authored values")]
  [Range(.5f,1)] public float sunlightScale=.68f, ambientScale=.79f, shadowStrengthScale=.56f;
  [Range(0,1)] public float causticsScale=.32f, lightRaysScale=.45f;
  public AnimationCurve colourTransition=AnimationCurve.EaseInOut(0,0,1,1);
  public AnimationCurve lightingTransition=AnimationCurve.EaseInOut(0,0,1,1);

  static readonly int Optics=Shader.PropertyToID("_ReefDepthOptics");
  static readonly int RayLoss=Shader.PropertyToID("_ReefRayLoss");
  Light authoredSun;
  float intensity, shadows;
  Color sky,equator,ground;
  bool applied;
  void RestoreDepth(){
   if(!applied)return;
   Shader.SetGlobalVector(Optics,Vector4.zero);
   Shader.SetGlobalFloat(RayLoss,0);
   if(authoredSun){authoredSun.intensity=intensity;authoredSun.shadowStrength=shadows;}
   RenderSettings.ambientSkyColor=sky;
   RenderSettings.ambientEquatorColor=equator;
   RenderSettings.ambientGroundColor=ground;
   applied=false;
  }
  void ApplyDepth(Camera camera){
   if(!depthLighting||automaticLighting||!camera){RestoreDepth();return;}
   float t=Mathf.InverseLerp(startDepth,Mathf.Max(startDepth+.1f,fullDepth),8f-camera.transform.position.y);
   if(t<=0){RestoreDepth();return;}
   if(!applied){
    authoredSun=sunlight;
    if(authoredSun){intensity=authoredSun.intensity;shadows=authoredSun.shadowStrength;}
    sky=RenderSettings.ambientSkyColor;
    equator=RenderSettings.ambientEquatorColor;
    ground=RenderSettings.ambientGroundColor;
    applied=true;
   }
   float c=Mathf.Clamp01(colourTransition.Evaluate(t));
   float l=Mathf.Clamp01(lightingTransition.Evaluate(t));
   Shader.SetGlobalVector(Optics,new Vector4(redLightAbsorption*c,greenHaze*c*(4-3.4f*c),blueHaze*c,(1-causticsScale)*l));
   Shader.SetGlobalFloat(RayLoss,(1-lightRaysScale)*l);
   if(authoredSun){
    authoredSun.intensity=intensity*Mathf.Lerp(1,sunlightScale,l);
    authoredSun.shadowStrength=shadows*Mathf.Lerp(1,shadowStrengthScale,l);
   }
   // Trilight uses the three colours directly. Keep the original alpha.
   float a=Mathf.Lerp(1,ambientScale,l);
   Color gain=new Color(a,a,a,1);
   RenderSettings.ambientSkyColor=sky*gain;
   RenderSettings.ambientEquatorColor=equator*gain;
   RenderSettings.ambientGroundColor=ground*gain;
  }
  void LateUpdate(){
   if(Application.isPlaying&&(depthLighting||applied))ApplyDepth(cachedCamera);
  }
  [Tooltip("Strength of depth darkening on nearby surfaces. Lower values preserve more reef detail.")]
  [Range(0,1)] public float depthShadingStrength=.65f;
  readonly System.Collections.Generic.List<UnityEngine.XR.XRDisplaySubsystem> displays=new();
  LODGroup[] fogGroups;float nextFogScan,lodLimit=float.PositiveInfinity,lodProjection;
  [HideInInspector] public MeshRenderer[] questCorals;
  Bounds[] coralBounds;
  bool[] hidden;
  void OnEnable(){
   fogGroups=null;
   if(Application.isPlaying&&questCorals!=null&&questCorals.Length>0)
    RenderPipelineManager.beginCameraRendering+=BeforeCamera;
  }
  void BeforeCamera(ScriptableRenderContext context,Camera camera){
   CullCorals(camera==limitedCamera&&RenderSettings.fog&&RenderSettings.fogMode==FogMode.Linear?camera:null);
  }
  // Only fixed, non-shadow-casting reef meshes are registered by the Quest build.
  // Project the entire box onto each eye's forward axis, including a tracking margin.
  static Vector3 AxisWeights(Vector4 row)=>new Vector3(Mathf.Abs(row.x),Mathf.Abs(row.y),Mathf.Abs(row.z));
  static float NearestDepth(Vector4 row,Vector3 weights,in Bounds box){
   var p=box.center;var e=box.extents;
   return -(row.x*p.x+row.y*p.y+row.z*p.z+row.w)
    -weights.x*e.x-weights.y*e.y-weights.z*e.z;
  }
  // The nearest point on the fixed world box gives the tightest separating
  // plane for open water. Never apply this to the camera's layer cutoff.
  static bool BeyondWater(in Bounds bounds,Vector3 eye,float radiusSquared){
   return bounds.SqrDistance(eye)>radiusSquared;
  }
  public void CullCorals(Camera camera,bool edgePlanes=true){
   if(questCorals==null||questCorals.Length==0)return;
   if(coralBounds==null){
    if(!camera)return;
    coralBounds=new Bounds[questCorals.Length];
    hidden=new bool[questCorals.Length];
    for(int i=0;i<questCorals.Length;i++)if(questCorals[i])coralBounds[i]=questCorals[i].bounds;
   }
   bool active=camera!=null,stereo=active&&camera.stereoEnabled;
   var view=stereo?camera.GetStereoViewMatrix(Camera.StereoscopicEye.Left):
    active?camera.worldToCameraMatrix:Matrix4x4.identity;
   var other=stereo?camera.GetStereoViewMatrix(Camera.StereoscopicEye.Right):view;
   Vector4 left=view.GetRow(2),right=other.GetRow(2);
   float limit=RenderSettings.fogEndDistance+1f;
   bool water=active&&edgePlanes&&!camera.orthographic&&RenderSettings.fog&&
    Mathf.Approximately(Shader.GetGlobalVector("_ReefVisibility").y,RenderSettings.fogEndDistance);
   Vector3 eye=water?view.inverse.MultiplyPoint3x4(Vector3.zero):default;
   // Depth Zones returns only open water from 96% onward. Keep the full
   // metre of tracking margin and the stereo separation allowance.
   float radius=RenderSettings.fogEndDistance*.96f+1f;
   float halfSeparation=0;
   if(water&&stereo){
    var delta=other.inverse.MultiplyPoint3x4(Vector3.zero)-eye;
    // Inflate every plane by half the eye separation, including canted displays.
    halfSeparation=delta.magnitude*.5f;
    eye+=delta*.5f;radius+=halfSeparation;
   }
   // A point in the padded water sphere is at most radius + halfSeparation
   // from either eye. If this fits, the two depth tests cannot reject more.
   bool radialOnly=water&&radius+halfSeparation<=limit;
   float radiusSquared=radius*radius;
   var leftWeights=AxisWeights(left);
   var rightWeights=AxisWeights(right);
   bool distinct=stereo&&!left.Equals(right);
   for(int i=0;i<hidden.Length;i++){
    bool skip=active&&!radialOnly&&NearestDepth(left,leftWeights,coralBounds[i])>limit&&(!distinct||NearestDepth(right,rightWeights,coralBounds[i])>limit);
    if(water&&!skip)skip=BeyondWater(coralBounds[i],eye,radiusSquared);
    if(skip==hidden[i])continue;
    var r=questCorals[i];
    if(!r||skip&&r.forceRenderingOff)continue;
    r.forceRenderingOff=hidden[i]=skip;
   }
  }
  const int Scenery=8;
  Camera limitedCamera;
  float originalLimit, appliedLimit;
  void OnDisable(){
   RestoreDepth();
   RenderPipelineManager.beginCameraRendering-=BeforeCamera;
   CullCorals(null);
   coralBounds=null;
   RestoreCull();
   if(clearWater&&!Application.isPlaying){
    var visibility=Shader.GetGlobalVector("_ReefVisibility");
    visibility.w=0;
    Shader.SetGlobalVector("_ReefVisibility",visibility);
   }
  }
  void RestoreCull(){
   if(limitedCamera){
    var layers=limitedCamera.layerCullDistances;
    if(layers[Scenery]==appliedLimit){
     layers[Scenery]=originalLimit;
     limitedCamera.layerCullDistances=layers;
    }
   }
   limitedCamera=null;
  }
  void CullHiddenScenery(Camera camera,float end,float[] layers,float previous){
   float cutoff=end+3f;
   if(!camera.layerCullSpherical&&cutoff<camera.farClipPlane&&(layers[Scenery]<=0||layers[Scenery]>cutoff)){
    limitedCamera=camera;
    originalLimit=layers[Scenery];
    layers[Scenery]=appliedLimit=cutoff;
   }
   if(previous!=layers[Scenery])camera.layerCullDistances=layers;
  }
  // Native fog uses view depth. Convert spherical LOD/layer limits to the
  // nearest depth at a frustum corner, then reserve 20% for bounds and motion.
  public void ApplyVisibility(Camera camera,float deep)=>ApplyVisibility(camera,deep,Application.isPlaying);
  public void ApplyVisibility(Camera camera,float deep,bool runtime){
   // Exclude our previous cutoff from the visibility calculation to avoid feedback.
   if(!runtime||limitedCamera!=camera)RestoreCull();
   if(!camera)return;
   var layers=camera.layerCullDistances;
   float previous=layers[Scenery];
   if(limitedCamera==camera&&previous==appliedLimit)layers[Scenery]=originalLimit;
   limitedCamera=null;
   float projection=runtime?1f:ReefStableLod.CoralProjectionFactor(camera);
   bool scan=!runtime&&(fogGroups==null||Time.realtimeSinceStartup>=nextFogScan||Mathf.Abs(projection-lodProjection)>.001f);
   float corner=1f,limit=camera.farClipPlane;
   bool spherical=camera.layerCullSpherical;
   if(!runtime||spherical){
   float x=1/Mathf.Abs(camera.projectionMatrix.m00),y=1/Mathf.Abs(camera.projectionMatrix.m11);
   // XR render-pass matrices remain safe while the headset sleeps or resumes.
   if(camera.stereoEnabled){SubsystemManager.GetSubsystems(displays);foreach(var display in displays)if(display.running)for(int passIndex=0;passIndex<display.GetRenderPassCount();passIndex++){display.GetRenderPass(passIndex,out var pass);for(int eye=0;eye<pass.GetRenderParameterCount();eye++){pass.GetRenderParameter(camera,eye,out var parameter);var p=parameter.projection;if(Mathf.Abs(p.m00)<.001f||Mathf.Abs(p.m11)<.001f)continue;x=Mathf.Max(x,(1+Mathf.Abs(p.m02))/Mathf.Abs(p.m00));y=Mathf.Max(y,(1+Mathf.Abs(p.m12))/Mathf.Abs(p.m11));}}}
   corner=Mathf.Sqrt(1+x*x+y*y);
   }
   int mask=camera.cullingMask;
   for(int i=0;i<layers.Length;i++)if((mask&(1<<i))!=0&&layers[i]>0)limit=Mathf.Min(limit,layers[i]/(spherical?corner:1));
   if(scan){fogGroups=FindObjectsByType<LODGroup>(FindObjectsSortMode.None);nextFogScan=Time.realtimeSinceStartup+5;lodProjection=projection;lodLimit=float.PositiveInfinity;
   foreach(var g in fogGroups){if(!g||!g.enabled||!g.gameObject.activeInHierarchy)continue;var lods=g.GetLODs();if(lods.Length==0)continue;float height=lods[lods.Length-1].screenRelativeTransitionHeight;if(height<=0)continue;
    var scale=g.transform.lossyScale;float size=g.size*Mathf.Max(Mathf.Abs(scale.x),Mathf.Max(Mathf.Abs(scale.y),Mathf.Abs(scale.z)));
    float radius=0;bool visible=false;Vector3 centre=g.transform.TransformPoint(g.localReferencePoint);
    foreach(var lod in lods)foreach(var r in lod.renderers)if(r&&(camera.cullingMask&(1<<r.gameObject.layer))!=0){visible=true;radius=Mathf.Max(radius,Vector3.Distance(centre,r.bounds.center)+r.bounds.extents.magnitude);}
    if(visible)lodLimit=Mathf.Min(lodLimit,Mathf.Max(.1f,size*projection/(2*height)-radius-.1f));
   }}
   if(!runtime)limit=Mathf.Min(limit,lodLimit/corner);
   float end=Mathf.Min(limit*.8f,Mathf.Lerp(26f,21f,deep)-4f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,1,deep)));
   if(runtime)CullHiddenScenery(camera,end,layers,previous);
   RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=end*Mathf.Clamp(fogClearFraction,.1f,.7f);RenderSettings.fogEndDistance=end;
   Shader.SetGlobalVector("_ReefVisibility",new Vector4(RenderSettings.fogStartDistance,end,1,clearWater?1f:0f));
  }
  public void Apply(Camera camera){
   if(!Application.isPlaying)ApplyDepth(camera);
   float y=camera?camera.transform.position.y:1;float depth=8-y;float deep=DepthBlend(depth);
   float light=Mathf.Lerp(1,.025f,deep);Shader.SetGlobalFloat("_ReefLight",light);Shader.SetGlobalFloat("_ReefTime",Application.isPlaying?Time.time:previewTime);Shader.SetGlobalTexture("_ReefCaustics",caustics);
   RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=WaterAtDepth(depth);RenderSettings.fogDensity=Mathf.Lerp(Application.platform==RuntimePlatform.Android?.02f:.015f,.045f,deep);
   ApplyVisibility(camera?camera:Camera.main,deep);
   Shader.SetGlobalFloat("_ReefDepthShading",Mathf.Clamp01(depthShadingStrength));
   Shader.SetGlobalColor("_ReefWaterColor",QualitySettings.activeColorSpace==ColorSpace.Linear?RenderSettings.fogColor.linear:RenderSettings.fogColor);
   Shader.SetGlobalVector("_ReefShallowWater",shallowWater);Shader.SetGlobalVector("_ReefMiddleWater",middleWater);
   Shader.SetGlobalVector("_ReefDeepWater",deepWater);Shader.SetGlobalVector("_ReefAbyssWater",abyssWater);
   var sunRay=sunlight?sunlight.transform.forward:new Vector3(.25f,-1,.15f);if(sunRay.y>-.15f)sunRay=new Vector3(.25f,-1,.15f);Shader.SetGlobalVector("_ReefSunRay",sunRay.normalized);
   if(automaticLighting){
   RenderSettings.skybox=waterBackground;
   RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=Color.Lerp(new Color(.19f,.34f,.51f),new Color(.025f,.055f,.08f),deep);RenderSettings.ambientEquatorColor=Color.Lerp(new Color(.065f,.12f,.21f),new Color(.01f,.02f,.045f),deep);RenderSettings.ambientGroundColor=Color.Lerp(new Color(.035f,.065f,.085f),new Color(.01f,.02f,.035f),deep);RenderSettings.ambientIntensity=1;
   if(sunlight){sunlight.intensity=Mathf.Lerp(1.65f,.025f,deep);sunlight.color=Color.Lerp(new Color(.78f,.93f,1f),new Color(.28f,.52f,.8f),deep);sunlight.shadowStrength=.65f;}
   }
   if(camera){camera.backgroundColor=RenderSettings.fogColor;if(automaticLighting)camera.clearFlags=!Application.isPlaying&&waterBackground?CameraClearFlags.Skybox:CameraClearFlags.SolidColor;}
  }
  void Update(){if(!Application.isPlaying){if(previewInEditor||clearWater)Apply(null);return;}Shader.SetGlobalFloat("_ReefTime",Time.time);if(Time.unscaledTime<nextLightingUpdate)return;nextLightingUpdate=Time.unscaledTime+.04f;if(!cachedCamera)cachedCamera=Camera.main;Apply(cachedCamera);}
 }
}
