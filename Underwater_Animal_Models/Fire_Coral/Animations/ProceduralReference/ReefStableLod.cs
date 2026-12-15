using UnityEngine;
namespace Underwater {
// Unity owns reversible spatial fades; never force a single level at a boundary.
[DisallowMultipleComponent,RequireComponent(typeof(LODGroup))]
public sealed class ReefStableLod:MonoBehaviour {
 public const float Hysteresis=.12f,CoralNearDistance=12,CoralMiddleDistance=28,CoralFarDistance=85;
 [HideInInspector] public bool distanceDriven;public bool boundedScenery;public Vector3 detailDistances;
 public static bool CrossFadeEnabled=>true;public static void RefreshFadePreference(){}
 LODGroup group;LOD[] levels;float projection,next;int current=-2;
 static Camera sharedCamera;static int viewFrame=-1;static float viewProjection;
 static readonly System.Collections.Generic.List<ReefStableLod> monitors=new();static ReefLodTicker ticker;static int cursor;
 public float DetailDistance{get;private set;}public int SelectedDistanceLod{get;private set;}=-1;public bool InFadeBand{get;private set;}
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
 public static Vector3 Distances(LODGroup g){var s=g.GetComponent<ReefStableLod>();return s&&s.detailDistances.x>0?s.detailDistances:RecommendedDistances(g);}
 public static void ExtendViewingRange(LODGroup g)=>ConfigureCoral(g);
 public static void ConfigureCoral(LODGroup g){
  var lods=g.GetLODs();if(lods.Length==0)return;var b=VisibleBounds(g);float radius=b.extents.magnitude;var ranges=Distances(g);float factor=CoralProjectionFactor(Camera.main);
  // Large colonies need surface-distance allowance. Cap selection scale only,
  // preserving renderer bounds, transforms, meshes and collider geometry.
  float size=Mathf.Max(.01f,Mathf.Max(b.size.x,Mathf.Max(b.size.y,b.size.z)));float selection=Mathf.Min(size,1.6f*(ranges.x+radius)/factor);
  for(int i=0;i<lods.Length;i++){float boundary=Boundary(ranges,i,lods.Length),end=boundary+radius,start=boundary*.8f+radius;float lower=Mathf.Clamp(selection*factor/(2*end),.000001f,.94f),upper=i==0?1:lods[i-1].screenRelativeTransitionHeight;float startHeight=Mathf.Min(upper,selection*factor/(2*start));lods[i].screenRelativeTransitionHeight=Mathf.Min(lower,upper*.98f);lods[i].fadeTransitionWidth=Mathf.Clamp01((startHeight-lods[i].screenRelativeTransitionHeight)/Mathf.Max(.000001f,upper-lods[i].screenRelativeTransitionHeight));}
  g.SetLODs(lods);g.localReferencePoint=g.transform.InverseTransformPoint(b.center);var s=g.transform.lossyScale;g.size=selection/Mathf.Max(.00001f,Mathf.Max(Mathf.Abs(s.x),Mathf.Max(Mathf.Abs(s.y),Mathf.Abs(s.z))));g.fadeMode=LODFadeMode.CrossFade;g.animateCrossFading=false;g.ForceLOD(-1);
 }
 static float Boundary(Vector3 r,int i,int count){if(i==count-1)return r.z;if(i==0)return r.x;return Mathf.Lerp(r.y,r.z,(float)(i-1)/Mathf.Max(1,count-2));}
 void Start(){group=GetComponent<LODGroup>();if(!sharedCamera)sharedCamera=Camera.main;ConfigureCoral(group);levels=group.GetLODs();projection=CoralProjectionFactor(sharedCamera);next=Time.unscaledTime+Mathf.Abs(GetInstanceID()%50)*.001f;Register();}
 void OnEnable(){if(levels!=null)Register();}
 void OnDisable(){int index=monitors.IndexOf(this);if(index<0)return;monitors.RemoveAt(index);if(index<cursor)cursor--;}
 void Register(){if(!monitors.Contains(this))monitors.Add(this);if(!ticker)ticker=new GameObject("Reef LOD monitor").AddComponent<ReefLodTicker>();}
 // Native LODGroup rendering runs independently of these diagnostic estimates.
 // One dispatcher replaces thousands of mostly idle Unity Update callbacks.
 internal static void TickMonitors(){using var metric=ReefWorkMetrics.Measure(ReefWorkMetrics.Work.LOD);
  if(!sharedCamera||monitors.Count==0)return;
  int budget=Mathf.Max(1,(monitors.Count+6)/7);
  for(int i=0;i<budget&&monitors.Count>0;i++){if(cursor>=monitors.Count)cursor=0;var monitor=monitors[cursor++];if(monitor&&monitor.isActiveAndEnabled)monitor.Tick();}
 }
 void Tick(){if(!sharedCamera||!group||Time.unscaledTime<next)return;next=Time.unscaledTime+.1f;if(viewFrame!=Time.frameCount){viewFrame=Time.frameCount;viewProjection=CoralProjectionFactor(sharedCamera);}if(Mathf.Abs(viewProjection-projection)>projection*.01f){ConfigureCoral(group);levels=group.GetLODs();projection=viewProjection;}Vector3 centre=group.transform.TransformPoint(group.localReferencePoint);DetailDistance=Vector3.Distance(centre,sharedCamera.transform.position);var s=group.transform.lossyScale;float size=group.size*Mathf.Max(Mathf.Abs(s.x),Mathf.Max(Mathf.Abs(s.y),Mathf.Abs(s.z))),height=size*projection/(2*Mathf.Max(.001f,DetailDistance));SelectedDistanceLod=levels.Length;for(int i=0;i<levels.Length;i++)if(height>=levels[i].screenRelativeTransitionHeight){SelectedDistanceLod=i;break;}InFadeBand=NeedsCoralFade(levels,height);}
 public static bool NeedsCoralFade(LOD[] lods,float height){for(int i=0;i<lods.Length;i++){float lower=lods[i].screenRelativeTransitionHeight,upper=i==0?1:lods[i-1].screenRelativeTransitionHeight;if(height>=lower&&height<=lower+(upper-lower)*lods[i].fadeTransitionWidth)return true;}return false;}
 // Discrete preview utility; runtime rendering uses continuous native weights.
 public int Choose(float height){if(levels==null)levels=GetComponent<LODGroup>().GetLODs();int wanted=-1;for(int i=0;i<levels.Length;i++)if(height>=levels[i].screenRelativeTransitionHeight){wanted=i;break;}if(current==-2)return current=wanted;int previous=current<0?levels.Length:current,rank=wanted<0?levels.Length:wanted;if(rank>previous&&height>=levels[previous].screenRelativeTransitionHeight*(1-Hysteresis))return current;if(rank<previous&&height<levels[rank].screenRelativeTransitionHeight*(1+Hysteresis))return current;return current=wanted;}
}
sealed class ReefLodTicker:MonoBehaviour {void Update(){ReefStableLod.TickMonitors();}}
}
