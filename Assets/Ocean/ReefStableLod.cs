using UnityEngine;
namespace Underwater {
// Keep authored levels for previews. Both eyes share the same mesh during play.
[DisallowMultipleComponent,RequireComponent(typeof(LODGroup))]
public sealed class ReefStableLod:MonoBehaviour {
 public const float Hysteresis=.12f,CoralNearDistance=12,CoralMiddleDistance=28,CoralFarDistance=85;
 [HideInInspector] public bool distanceDriven;public bool boundedScenery;public Vector3 detailDistances;
 public static bool CrossFadeEnabled=>false;public static void RefreshFadePreference(){}
 LOD[] levels;int current=-2;
 [HideInInspector] public bool questFogLevels;
 public int SelectedDistanceLod=>0;public bool InFadeBand=>false;
 static readonly System.Collections.Generic.List<UnityEngine.XR.XRDisplaySubsystem> displays=new();static int stereoFrame=-1;static float stereoProjection;static UnityEngine.XR.XRDisplaySubsystem display;
 public static float CoralProjectionFactor(Camera c){
  float factor=c?1/Mathf.Tan(c.fieldOfView*Mathf.Deg2Rad*.5f):1;
  if(c&&c.stereoEnabled){
   if(stereoFrame!=Time.frameCount){stereoFrame=Time.frameCount;
    if(display==null||!display.running){SubsystemManager.GetSubsystems(displays);display=null;foreach(var candidate in displays)if(candidate.running){display=candidate;break;}}
    // Render-pass matrices are available only after XR has prepared a frame.
    // Keep the last valid projection through tracking loss and headset sleep.
    if(display!=null&&display.running&&display.GetRenderPassCount()>0){display.GetRenderPass(0,out var pass);if(pass.GetRenderParameterCount()>0){pass.GetRenderParameter(c,0,out var parameter);float f=Mathf.Abs(parameter.projection.m11);if(f>.01f&&!float.IsInfinity(f)&&!float.IsNaN(f))stereoProjection=f;}}
   }
   if(stereoProjection>.01f)factor=stereoProjection;
  }
  return Mathf.Max(.0001f,QualitySettings.lodBias*factor);
 } public static bool IsCoral(LODGroup g){for(var t=g.transform;t;t=t.parent){string n=t.name.ToLowerInvariant();if(n.Contains("coral")||n.StartsWith("scanned "))return true;}return false;}
 public static bool IsGrass(LODGroup g){for(var t=g.transform;t;t=t.parent){string n=t.name.ToLowerInvariant();if(n.Contains("seagrass")||n.StartsWith("plants_"))return true;}return false;}
 public static bool IsVegetation(LODGroup g){for(var t=g.transform;t;t=t.parent)if(t.name.ToLowerInvariant().Contains("kelp"))return true;return IsGrass(g)||IsCoral(g);}
 public static bool UsesSmoothLod(LODGroup g)=>true;
 public static Bounds VisibleBounds(LODGroup g){bool first=true;var b=new Bounds(g.transform.position,Vector3.zero);var lods=g.GetLODs();if(lods.Length>0)foreach(var r in lods[0].renderers)if(r&&r.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly){if(first){b=r.bounds;first=false;}else b.Encapsulate(r.bounds);}return b;}
 public static Vector3 RecommendedDistances(LODGroup g){var b=VisibleBounds(g);float size=Mathf.Max(b.size.x,Mathf.Max(b.size.y,b.size.z));if(IsGrass(g))return new Vector3(10,24,70);if(IsCoral(g))return new Vector3(Mathf.Clamp(8+size*1.5f,9,16),Mathf.Clamp(20+size*2,22,36),Mathf.Clamp(75+size,76,90));return new Vector3(Mathf.Clamp(12+size*.7f,12,28),Mathf.Clamp(28+size,28,52),Mathf.Clamp(85+size,85,100));}
 public static Vector3 Distances(LODGroup g){var s=g.GetComponent<ReefStableLod>();var ranges=s&&s.detailDistances.x>0?s.detailDistances:RecommendedDistances(g);
  // Scale authored distances once per lookup, keeping the largest increase for distant scenery.
  return Vector3.Scale(ranges,new Vector3(1.1f,1.15f,1.25f));
 }
 public static void ExtendViewingRange(LODGroup g)=>ConfigureCoral(g);
 public static void ConfigureCoral(LODGroup g){

  if(!g||!g.enabled)return;
  if(Application.isPlaying){Pin(g);return;}
  var levels=g.GetLODs();
  if(levels.Length==0)return;
  Bounds b=default;
  bool first=true;
  foreach(var level in levels){
   if(level.renderers.Length==0)throw new System.InvalidOperationException("Empty LOD: "+g.name);
   foreach(var r in level.renderers){
    if(!r)throw new System.InvalidOperationException("Missing LOD renderer: "+g.name);
    if(first)b=r.bounds;else b.Encapsulate(r.bounds);
    first=false;
   }
  }
  var scale=g.transform.lossyScale;
  float largest=Mathf.Max(Mathf.Abs(scale.x),Mathf.Max(Mathf.Abs(scale.y),Mathf.Abs(scale.z)));
  float radius=b.extents.magnitude;
  if(!(largest>0&&radius>0)||float.IsInfinity(radius/largest))
   throw new System.InvalidOperationException("Invalid LOD bounds: "+g.name);
  // At 120 degrees per axis a corner ray reaches 69 m at 26 m view depth.
  // Reserve 80 m to the nearest surface, independent of the authoring camera.
  for(int i=0;i<levels.Length;i++){
   levels[i].screenRelativeTransitionHeight=.5f*radius/(80f+radius+12f*i);
   levels[i].fadeTransitionWidth=0;
  }
  g.SetLODs(levels);
  g.localReferencePoint=g.transform.InverseTransformPoint(b.center);
  g.size=2*radius/largest;
  g.fadeMode=LODFadeMode.None;
  g.animateCrossFading=false;
  g.ForceLOD(-1);
 }
 public static void Pin(LODGroup g){
  if(!g||!g.enabled||g.lodCount==0)return;
  g.fadeMode=LODFadeMode.None;
  // Only build-validated scenery has thresholds beyond both eye frusta.
  g.ForceLOD(g.TryGetComponent<ReefStableLod>(out var stable)&&stable.questFogLevels?-1:0);
 }
 void OnEnable(){if(Application.isPlaying)Pin(GetComponent<LODGroup>());}
 public static bool NeedsCoralFade(LOD[] lods,float height){for(int i=0;i<lods.Length;i++){float lower=lods[i].screenRelativeTransitionHeight,upper=i==0?1:lods[i-1].screenRelativeTransitionHeight;if(height>=lower&&height<=lower+(upper-lower)*lods[i].fadeTransitionWidth)return true;}return false;}
 // Discrete preview utility; runtime rendering is pinned.
 public int Choose(float height){if(levels==null)levels=GetComponent<LODGroup>().GetLODs();int wanted=-1;for(int i=0;i<levels.Length;i++)if(height>=levels[i].screenRelativeTransitionHeight){wanted=i;break;}if(current==-2)return current=wanted;int previous=current<0?levels.Length:current,rank=wanted<0?levels.Length:wanted;if(rank>previous&&height>=levels[previous].screenRelativeTransitionHeight*(1-Hysteresis))return current;if(rank<previous&&height<levels[rank].screenRelativeTransitionHeight*(1+Hysteresis))return current;return current=wanted;}
}
}
