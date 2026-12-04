using UnityEngine;
namespace Underwater {
// Native per-camera blending with metre budgets and opaque shading outside fades.
[DisallowMultipleComponent,RequireComponent(typeof(LODGroup))]
public sealed class ReefStableLod:MonoBehaviour {
 public const float Hysteresis=.12f;
 public const float CoralNearDistance=20,CoralMiddleDistance=40,CoralFarDistance=100;
 public bool boundedScenery;public Vector3 detailDistances;
 public static bool CrossFadeEnabled {get;private set;}
 static bool readFadePreference;
 public static void RefreshFadePreference(){CrossFadeEnabled=!System.IO.File.Exists(System.IO.Path.Combine(Application.persistentDataPath,"reef-opaque-lod"));readFadePreference=true;}
 LODGroup group;LOD[] levels;int current=-2,grassLevel=-2;bool smooth,manualGrass;float next,projection,size;Vector3 center;
 static Camera sharedCamera;static int viewFrame=-1;static float viewProjection;static Vector3 viewPosition,lastViewPosition;static bool travelled;
 // Cancel quality/FOV scaling when converting metre ranges to Unity screen heights.
 // Otherwise Android's low quality tier brings every transition right up to the diver.
 public static float CoralProjectionFactor(Camera camera){
  float projection=camera?(camera.stereoEnabled?Mathf.Abs(camera.GetStereoProjectionMatrix(Camera.StereoscopicEye.Left).m11):1/Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f)):1;
  return Mathf.Max(.0001f,QualitySettings.lodBias*projection);
 }
 public static bool IsCoral(LODGroup group){
  for(var t=group.transform;t;t=t.parent){var name=t.name.ToLowerInvariant();if(name.Contains("coral")||name.StartsWith("scanned "))return true;}
  return false;
 }
 public static bool IsVegetation(LODGroup group){for(var t=group.transform;t;t=t.parent){string n=t.name.ToLowerInvariant();if(n.Contains("seagrass")||n.StartsWith("plants_")||n.Contains("kelp"))return true;}return IsCoral(group);}
 public static bool IsGrass(LODGroup group){for(var t=group.transform;t;t=t.parent){string n=t.name.ToLowerInvariant();if(n.Contains("seagrass")||n.StartsWith("plants_"))return true;}return false;}
 public static bool UsesSmoothLod(LODGroup group)=>IsVegetation(group)||group.GetComponent<ReefStableLod>()?.boundedScenery==true;
 public static Vector3 Distances(LODGroup group){
  var stable=group.GetComponent<ReefStableLod>();
  if(stable&&stable.detailDistances.x>0)return stable.detailDistances;
  for(var t=group.transform;t;t=t.parent){string n=t.name.ToLowerInvariant();if(n.Contains("seagrass")||n.StartsWith("plants_")||n.Contains("kelp"))return new Vector3(20,40,90);}
  return new Vector3(CoralNearDistance,CoralMiddleDistance,CoralFarDistance);
 }
 public static void ExtendViewingRange(LODGroup group){
  if(UsesSmoothLod(group)){ConfigureCoral(group);return;}
  var levels=group.GetLODs();var scale=group.transform.lossyScale;
  float size=group.size*Mathf.Max(Mathf.Abs(scale.x),Mathf.Abs(scale.y),Mathf.Abs(scale.z));
  for(int i=0;i<levels.Length;i++){
   float cap=i==levels.Length-1?size/180f:size/(i==0?24f:48f);
   levels[i].screenRelativeTransitionHeight=Mathf.Min(levels[i].screenRelativeTransitionHeight,cap);
  }
  group.SetLODs(levels);
 }
 public static void ConfigureCoral(LODGroup group){
  var lods=group.GetLODs();var s=group.transform.lossyScale;float size=group.size*Mathf.Max(Mathf.Abs(s.x),Mathf.Abs(s.y),Mathf.Abs(s.z));
  float projection=CoralProjectionFactor(Camera.main);
  var ranges=Distances(group);
  float margin=size*.5f;for(int i=0;i<lods.Length;i++){
   float distance=(i==lods.Length-1?ranges.z:i==0?ranges.x:ranges.y*Mathf.Pow(ranges.z/ranges.y,(float)(i-1)/Mathf.Max(1,lods.Length-2)))+margin;
   lods[i].screenRelativeTransitionHeight=Mathf.Clamp(size*projection/(2*distance),.00001f,.95f);
   // Unity expresses width as a fraction of the whole screen-size interval.
   // A fixed 0.25 on LOD0 would start fading tiny corals at arm's length.
   float upper=i==0?1:lods[i-1].screenRelativeTransitionHeight;
   lods[i].fadeTransitionWidth=Mathf.Clamp(lods[i].screenRelativeTransitionHeight*.1f/Mathf.Max(.00001f,upper-lods[i].screenRelativeTransitionHeight),.0001f,.4f);
  }
  bool grass=IsGrass(group);if(grass)for(int i=0;i<lods.Length;i++)lods[i].fadeTransitionWidth=0;
  group.SetLODs(lods);group.fadeMode=grass?LODFadeMode.None:LODFadeMode.CrossFade;group.animateCrossFading=false;group.ForceLOD(-1);
 }
 void Start(){
  if(!readFadePreference)RefreshFadePreference();group=GetComponent<LODGroup>();
  smooth=UsesSmoothLod(group);if(!sharedCamera)sharedCamera=Camera.main;
  if(smooth){ConfigureCoral(group);levels=group.GetLODs();projection=CoralProjectionFactor(sharedCamera);var scale=transform.lossyScale;size=group.size*Mathf.Max(Mathf.Abs(scale.x),Mathf.Abs(scale.y),Mathf.Abs(scale.z));center=transform.TransformPoint(group.localReferencePoint);if(IsGrass(group)){smooth=false;
#if UNITY_ANDROID && !UNITY_EDITOR
   manualGrass=true;
#endif
  }else SelectFade();}
  group.ForceLOD(-1);
  if(manualGrass)SelectGrass();
  // Never reset ForceLOD while moving: native selection owns blend weights.
  next=Time.unscaledTime+Mathf.Abs(GetInstanceID()%50)*.001f;
 }
 void SelectGrass(){
  if(!sharedCamera)return;float height=size*projection/(2*Mathf.Max(.01f,Vector3.Distance(sharedCamera.transform.position,center)));
  int selected=Choose(height);int target=selected<0?levels.Length:selected;
  // Opaque grass needs a dead band, not a screen-door blend. Change the
  // forced level only at a real transition; never reset it every frame.
  if(target!=grassLevel){grassLevel=target;group.ForceLOD(target);}
 }
 void SelectFade(){
  if(!sharedCamera)return;
  float distance=Mathf.Max(.01f,Vector3.Distance(sharedCamera.transform.position,center));
  float nearHeight=size*projection/(2*Mathf.Max(.01f,distance-.35f)),farHeight=size*projection/(2*(distance+.35f));bool blend=false;
  if(CrossFadeEnabled)for(int i=0;i<levels.Length;i++){float lower=levels[i].screenRelativeTransitionHeight,upper=i==0?1:levels[i-1].screenRelativeTransitionHeight;float start=lower+(upper-lower)*levels[i].fadeTransitionWidth;
   // Enable before entering the band and leave only after the native blend
   // ends. The guard covers travel between checks without resetting weights.
   if(nearHeight>=lower&&farHeight<=start){blend=true;break;}}
  var mode=blend?LODFadeMode.CrossFade:LODFadeMode.None;if(group.fadeMode!=mode)group.fadeMode=mode;
 }
 void Update(){
  if((!smooth&&!manualGrass)||!sharedCamera)return;
  if(viewFrame!=Time.frameCount){viewFrame=Time.frameCount;viewPosition=sharedCamera.transform.position;travelled=(viewPosition-lastViewPosition).sqrMagnitude>1;lastViewPosition=viewPosition;viewProjection=CoralProjectionFactor(sharedCamera);}
  if(Time.unscaledTime<next&&!travelled)return;next=Time.unscaledTime+.05f;
  if(Mathf.Abs(viewProjection-projection)>projection*.005f){ConfigureCoral(group);levels=group.GetLODs();projection=viewProjection;grassLevel=-2;}
  if(manualGrass)SelectGrass();else SelectFade();
 }
 public static bool NeedsCoralFade(LOD[] lods,float height){
  for(int i=0;i<lods.Length;i++){float lower=lods[i].screenRelativeTransitionHeight;float upper=i==0?1:lods[i-1].screenRelativeTransitionHeight;float start=lower+(upper-lower)*lods[i].fadeTransitionWidth;float margin=(start-lower)*.1f;if(height>=lower-margin&&height<=start+margin)return true;}
  return false;
 }
 public int Choose(float height){if(levels==null){group=GetComponent<LODGroup>();levels=group.GetLODs();}int chosen=-1;for(int i=0;i<levels.Length;i++)if(height>=levels[i].screenRelativeTransitionHeight){chosen=i;break;}if(current==-2)return current=chosen;int previousRank=current<0?levels.Length:current,rank=chosen<0?levels.Length:chosen;if(rank>previousRank&&height>=levels[previousRank].screenRelativeTransitionHeight*(1-Hysteresis))return current;if(rank<previousRank&&height<levels[rank].screenRelativeTransitionHeight*(1+Hysteresis))return current;return current=chosen;}
 void OnDisable(){grassLevel=-2;if(group)group.ForceLOD(-1);}
}
}
