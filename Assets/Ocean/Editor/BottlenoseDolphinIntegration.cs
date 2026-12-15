using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
public static class BottlenoseDolphinIntegration {
 const string Folder="Assets/UnderwaterArt/BottlenoseDolphin/", Scene="Assets/Scenes/Underwater_Realistic.unity", Output="ArtSource/BottlenoseDolphin/";
 static DolphinSwimController[] Dolphins()=>UnityEngine.Object.FindObjectsByType<DolphinSwimController>(FindObjectsSortMode.None).OrderBy(d=>d.podIndex).ToArray();
 static Vector3[] Points(SkinnedMeshRenderer skin)=>OctopusRepairValidation.Points(skin);
 static Bounds Envelope(Transform root,SkinnedMeshRenderer[] skins){bool first=true;Bounds b=default;foreach(var skin in skins)foreach(var p in Points(skin)){var q=root.InverseTransformPoint(p);if(first){b=new Bounds(q,Vector3.zero);first=false;}else b.Encapsulate(q);}return b;}
 static Material Material(string name,bool eyes){var path=Folder+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat){mat=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(mat,path);}mat.shader=Shader.Find("Underwater/Imported Marine Skin");mat.SetFloat("_Cull",2);mat.color=eyes?new Color(.018f,.022f,.025f):Color.white;mat.mainTexture=eyes?null:AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"dolphin_diffuse_009.png");mat.SetFloat("_Glossiness",eyes?.6f:.32f);if(!eyes){mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"dolphin_normal_007.png"));mat.EnableKeyword("_NORMALMAP");}mat.enableInstancing=true;EditorUtility.SetDirty(mat);return mat;}
 public static void Run(){
  AssetDatabase.Refresh();foreach(var file in new[]{"dolphin_diffuse_009.png","dolphin_normal_007.png"}){var ti=(TextureImporter)AssetImporter.GetAtPath(Folder+file);ti.maxTextureSize=16384;ti.mipmapEnabled=true;ti.isReadable=false;ti.textureCompression=TextureImporterCompression.Uncompressed;if(file.Contains("normal"))ti.textureType=TextureImporterType.NormalMap;var android=ti.GetPlatformTextureSettings("Android");android.overridden=true;android.maxTextureSize=16384;android.format=TextureImporterFormat.Automatic;android.textureCompression=TextureImporterCompression.Uncompressed;ti.SetPlatformTextureSettings(android);ti.SaveAndReimport();}
  var imp=(ModelImporter)AssetImporter.GetAtPath(Folder+"Bottlenose.fbx");imp.animationType=ModelImporterAnimationType.Legacy;imp.importAnimation=true;imp.importCameras=false;imp.importLights=false;imp.isReadable=false;imp.meshCompression=ModelImporterMeshCompression.Off;imp.animationCompression=ModelImporterAnimationCompression.Off;imp.resampleCurves=false;imp.materialImportMode=ModelImporterMaterialImportMode.None;var clips=imp.defaultClipAnimations;foreach(var c in clips){c.name="Bottlenose_Swim";c.loopTime=true;c.wrapMode=WrapMode.Loop;c.lockRootPositionXZ=true;c.lockRootHeightY=true;c.lockRootRotation=true;}imp.clipAnimations=clips;imp.SaveAndReimport();
  var clip=AssetDatabase.LoadAllAssetsAtPath(Folder+"Bottlenose.fbx").OfType<AnimationClip>().Single(c=>!c.name.StartsWith("__"));var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"Bottlenose.fbx");var bodyMat=Material("Skin",false);var eyeMat=Material("Eyes",true);
  var scene=EditorSceneManager.OpenScene(Scene);var dolphins=Dolphins();if(dolphins.Length!=3)throw new Exception("Expected three dolphins");
  foreach(var d in dolphins){
   var root=d.transform;var oldPose=root.localToWorldMatrix;var colliders=d.GetComponentsInChildren<Collider>(true).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));var oldSkins=d.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r=>r.enabled).ToArray();var before=Envelope(root,oldSkins);var oldVisual=d.animationPlayer.transform.parent;
   foreach(var r in d.GetComponentsInChildren<Renderer>())r.enabled=false;foreach(var a in d.GetComponentsInChildren<Animation>())a.enabled=false;foreach(var a in d.GetComponentsInChildren<ReefImportedAnimation>())a.enabled=false;
   var wrapper=new GameObject("Optimized bottlenose dolphin").transform;wrapper.SetParent(root,false);wrapper.SetAsFirstSibling();var model=(GameObject)PrefabUtility.InstantiatePrefab(prefab);model.transform.SetParent(wrapper,false);PrefabUtility.UnpackPrefabInstance(model,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);clip.SampleAnimation(model,0);
   var bones=model.GetComponentsInChildren<Transform>();var head=bones.Single(b=>b.name=="head_01");var tail=bones.Single(b=>b.name=="spine.007");var forward=Vector3.ProjectOnPlane(head.position-tail.position,Vector3.up);wrapper.localRotation=Quaternion.FromToRotation(root.InverseTransformDirection(forward).normalized,Vector3.forward);
   var skins=model.GetComponentsInChildren<SkinnedMeshRenderer>();var initial=Envelope(root,skins);wrapper.localScale=Vector3.one*(before.size.z/initial.size.z);wrapper.localPosition=before.center-Envelope(root,skins).center;
   foreach(var skin in skins){skin.sharedMaterials=new[]{bodyMat,eyeMat};skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;skin.receiveShadows=false;skin.updateWhenOffscreen=false;skin.quality=SkinQuality.Bone4;}
   var player=model.GetComponent<Animation>();if(!player)player=model.AddComponent<Animation>();player.AddClip(clip,clip.name);player.clip=clip;player.playAutomatically=false;player.enabled=false;player.wrapMode=WrapMode.Loop;
   var playback=model.AddComponent<ReefImportedAnimation>();playback.distanceClock=true;playback.exactTravelSync=true;playback.travelRateSmoothTime=.22f;playback.travelActor=root;playback.speed=1;playback.minimumTravelRate=0;playback.cycleOffset=d.podIndex/3f;
   d.animationPlayer=player;d.skin=skins.OrderByDescending(s=>s.sharedMesh.vertexCount).First();d.suppliedSwim=playback;
   // Preserve collision-owned cruise speed. One authored stroke at cruise; half travel gives half playback.
   var patrol=d.GetComponent<ReefLargeAnimalPatrol>();playback.referenceTravelSpeed=patrol?patrol.speed:d.compactPatrol?d.compactSpeed:d.referenceSpeed;
   Bounds envelope=default;bool first=true;var skinBounds=skins.ToDictionary(s=>s,s=>new Bounds());
   for(int f=0;f<=60;f++){clip.SampleAnimation(model,clip.length*f/60);foreach(var skin in skins){var b=skinBounds[skin];bool sf=f==0;foreach(var p in Points(skin)){var local=root.InverseTransformPoint(p);if(first){envelope=new Bounds(local,Vector3.zero);first=false;}else envelope.Encapsulate(local);var q=(skin.rootBone?skin.rootBone:skin.transform).InverseTransformPoint(p);if(sf){b=new Bounds(q,Vector3.zero);sf=false;}else b.Encapsulate(q);}skinBounds[skin]=b;}}
   foreach(var pair in skinBounds){var b=pair.Value;b.Expand(.08f/Mathf.Max(.0001f,(pair.Key.rootBone?pair.Key.rootBone:pair.Key.transform).lossyScale.x));pair.Key.localBounds=b;}clip.SampleAnimation(model,clip.length*playback.cycleOffset);envelope.Expand(.08f);d.GetComponent<ReefAnimalClearance>().animatedBody=envelope;var encounter=d.GetComponent<ReefEncounter>();if(encounter)encounter.skin=skins;
   if(oldVisual&&oldVisual!=root&&(oldVisual.name=="Supplied animated Dolphin"||oldVisual.name=="Optimized bottlenose dolphin")&&!oldVisual.GetComponentsInChildren<Collider>(true).Any())UnityEngine.Object.DestroyImmediate(oldVisual.gameObject);
   if(root.localToWorldMatrix!=oldPose||colliders.Any(p=>!p.Key||EditorJsonUtility.ToJson(p.Key)!=p.Value))throw new Exception("Placement or collider changed");EditorUtility.SetDirty(d);
  }
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Validate();Capture();Debug.Log("BOTTLENOSE_REPLACEMENT_PASSED");
 }
 public static void Validate(){
  EditorSceneManager.OpenScene(Scene);var dolphins=Dolphins();var report=new StringBuilder();foreach(var d in dolphins){var a=d.suppliedSwim;if(!a||!a.exactTravelSync)throw new Exception("Missing travel sync");a.InitializePlayback();float savedSmoothing=a.travelRateSmoothTime;a.travelRateSmoothTime=0;float previous=a.CycleTime;foreach(float rate in new[]{0f,.5f,1f,1.5f,0f}){a.MatchTravel(rate*a.referenceTravelSpeed,a.referenceTravelSpeed);a.StepPlayback(.1f);if(Mathf.Abs(a.CurrentRate-rate)>.0001f||Mathf.Abs(a.CycleTime-previous-.1f*rate)>.0001f)throw new Exception("Travel sync mismatch");previous=a.CycleTime;}
   a.travelRateSmoothTime=savedSmoothing;var model=a.gameObject;var clip=d.animationPlayer.clip;clip.SampleAnimation(model,0);var first=Points(d.skin);clip.SampleAnimation(model,clip.length);var last=Points(d.skin);float seam=first.Zip(last,(x,y)=>Vector3.Distance(x,y)).Max();if(seam>.002f)throw new Exception("Clip loop seam "+seam);clip.SampleAnimation(model,clip.length*.25f);float deformation=first.Zip(Points(d.skin),(x,y)=>Vector3.Distance(x,y)).Max();if(deformation<.03f)throw new Exception("Missing deformation");report.AppendLine(d.name+": 19-bone rig, "+d.skin.sharedMesh.triangles.Length/3+" triangles; clip="+clip.length+" s; loop error="+seam+" m; deformation="+deformation+" m. Stop/half/cruise/1.5x playback verified.");}
  EditorSceneManager.OpenScene(Scene);dolphins=Dolphins();float[] distance=new float[3];float maxStop=0;float[] stopped=new float[3];for(int frame=0;frame<2400;frame++)for(int i=0;i<dolphins.Length;i++){var d=dolphins[i];var before=d.transform.position;d.GetComponent<WreckCreature>().Step(.05f);d.suppliedSwim.StepPlayback(.05f);d.GetComponent<ReefAnimalClearance>().Enforce();Physics.SyncTransforms();float travel=Vector3.Distance(before,d.transform.position);distance[i]+=travel;stopped[i]=travel<.00025f?stopped[i]+.05f:0;maxStop=Mathf.Max(maxStop,stopped[i]);if(!d.GetComponent<ReefSphereBody>().Clear(d.transform.position))throw new Exception("Dolphin collision during patrol");if(!float.IsFinite(d.skin.bounds.size.sqrMagnitude))throw new Exception("Invalid skin bounds");}
  if(distance.Any(v=>v<10)||maxStop>2)throw new Exception("Dolphin patrol stalled: "+string.Join(",",distance)+" stop="+maxStop);report.AppendLine("120-second collision-controlled patrol: travel="+string.Join(", ",distance.Select(v=>v.ToString("F2")))+" m; longest stop="+maxStop+" s.");File.WriteAllText(Output+"UnityValidation.txt",report.ToString());Debug.Log(report.ToString());EditorSceneManager.OpenScene(Scene);
 }
 public static void ValidateBounds(){
  EditorSceneManager.OpenScene(Scene);var report=new StringBuilder();foreach(var d in Dolphins()){
   var model=d.animationPlayer.gameObject;var clip=d.animationPlayer.clip;var bones=model.GetComponentsInChildren<Transform>();if(Vector3.Dot((bones.Single(b=>b.name=="head_01").position-bones.Single(b=>b.name=="spine.007").position).normalized,d.transform.forward)<.95f)throw new Exception("Dolphin faces away from travel");
   for(int frame=0;frame<=60;frame++){clip.SampleAnimation(model,clip.length*frame/60);var bounds=d.skin.bounds;bounds.Expand(.002f);foreach(var p in Points(d.skin))if(!bounds.Contains(p))throw new Exception("Animated vertex outside culling bounds at frame "+frame);if(bounds.size.magnitude>6)throw new Exception("Oversized dolphin bounds");}
   report.AppendLine(d.name+": +Z forward; all vertices inside tight culling bounds across 61 poses; renderer bounds diagonal <6 m.");
  }File.WriteAllText(Output+"BoundsValidation.txt",report.ToString());Debug.Log("BOTTLENOSE_BOUNDS_PASSED\n"+report);EditorSceneManager.OpenScene(Scene);
 }
 public static void Capture(){
  EditorSceneManager.OpenScene(Scene);var d=Dolphins()[0];var clip=d.animationPlayer.clip;var model=d.animationPlayer.gameObject;foreach(var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))if(!r.transform.IsChildOf(model.transform))r.enabled=false;
  var cam=new GameObject("Bottlenose review camera").AddComponent<Camera>();cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.025f,.08f,.12f);cam.nearClipPlane=.01f;cam.farClipPlane=100;cam.orthographic=true;RenderSettings.fog=false;RenderSettings.ambientLight=Color.gray;var light=new GameObject("Review light").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.5f;light.transform.rotation=Quaternion.Euler(30,-35,0);
  for(int i=0;i<4;i++){clip.SampleAnimation(model,clip.length*i/4);var actual=Envelope(d.transform,new[]{d.skin});Debug.Log("BOTTLENOSE_BOUNDS actual="+actual+" renderer="+d.skin.bounds+" rendererScale="+d.skin.transform.lossyScale+" rootScale="+d.skin.rootBone.lossyScale);var center=d.transform.TransformPoint(actual.center);var view=i==1?d.transform.forward:i==2?-d.transform.right:d.transform.right+d.transform.forward*.6f+Vector3.up*.25f;cam.transform.position=center+view.normalized*8;cam.transform.LookAt(center);cam.orthographicSize=actual.size.magnitude*d.transform.lossyScale.x*.46f;DolphinMotionIntegration.CapturePosed(cam,d.skin,Output+"Unity_"+i+".png");}EditorSceneManager.OpenScene(Scene);
 }
}
}





