using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
namespace Underwater.Editor {
public static class ReferenceMatchedMorayScene {
 const string Scene="Assets/Scenes/Moray_Blender_Reference.unity";
 const string Fbx="Assets/UnderwaterArt/ReferenceMatchedMoray/MorayReference.fbx";
 [MenuItem("Underwater/Open Blender reference moray")]
 public static void Open(){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(Scene);}
 public static void Create(){
  AssetDatabase.Refresh();var importer=(ModelImporter)AssetImporter.GetAtPath(Fbx);
  importer.animationType=ModelImporterAnimationType.Legacy;importer.importAnimation=true;importer.isReadable=true;
  importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.animationCompression=ModelImporterAnimationCompression.Off;
  importer.importCameras=false;importer.importLights=false;
  var takes=importer.defaultClipAnimations;foreach(var take in takes){take.name="ReferenceSwim";take.loopTime=true;take.wrapMode=WrapMode.Loop;}importer.clipAnimations=takes;importer.SaveAndReimport();
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Fbx));
  model.name="Blender reference moray";
  var skin=model.GetComponentInChildren<SkinnedMeshRenderer>();
  skin.quality=SkinQuality.Bone4;
  skin.sharedMaterials=new[]{AssetDatabase.LoadAssetAtPath<Material>("Assets/UnderwaterArt/TripoMoray/TripoMoray.mat"),AssetDatabase.LoadAssetAtPath<Material>("Assets/UnderwaterArt/TripoMoray/MouthLining.mat")};
  if(skin.sharedMaterials.Any(m=>!m))throw new Exception("Moray materials missing");
  var clip=AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<AnimationClip>().Single(c=>!c.name.StartsWith("__"));
  var animation=model.GetComponent<Animation>();if(!animation)animation=model.AddComponent<Animation>();
  animation.AddClip(clip,"ReferenceSwim");animation.clip=clip;animation.playAutomatically=true;animation.wrapMode=WrapMode.Loop;animation.cullingType=AnimationCullingType.AlwaysAnimate;
  bool first=true;var envelope=new Bounds();var localEnvelope=new Bounds();
  for(int f=0;f<=40;f++){
   clip.SampleAnimation(model,clip.length*f/40);
   foreach(var p in OctopusRepairValidation.Points(skin)){
    var q=(skin.rootBone?skin.rootBone:skin.transform).InverseTransformPoint(p);
    if(first){envelope=new Bounds(p,Vector3.zero);localEnvelope=new Bounds(q,Vector3.zero);first=false;}else{envelope.Encapsulate(p);localEnvelope.Encapsulate(q);}
   }
  }
  localEnvelope.Expand(localEnvelope.size.magnitude*.05f);skin.localBounds=localEnvelope;skin.updateWhenOffscreen=false;
  clip.SampleAnimation(model,0);var start=OctopusRepairValidation.Points(skin);
  clip.SampleAnimation(model,clip.length*.5f);var middle=OctopusRepairValidation.Points(skin);
  clip.SampleAnimation(model,clip.length);var last=OctopusRepairValidation.Points(skin);
  float moved=start.Zip(middle,(a,b)=>(a-b).magnitude).Max(),seam=start.Zip(last,(a,b)=>(a-b).magnitude).Max();
  if(moved<.02f||seam>.001f)throw new Exception("Animation motion/seam failed "+moved+"/"+seam);
  clip.SampleAnimation(model,0);
  var camera=new GameObject("Preview camera").AddComponent<Camera>();camera.tag="MainCamera";camera.gameObject.AddComponent<AudioListener>();
  camera.orthographic=true;camera.orthographicSize=envelope.size.magnitude*.39f;camera.nearClipPlane=.01f;camera.farClipPlane=30;
  camera.transform.position=envelope.center+new Vector3(-1.5f,.75f,.08f)*envelope.size.magnitude;camera.transform.LookAt(envelope.center);
  camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.63f,.65f,.65f);
  RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.65f,.65f,.65f);
  var key=new GameObject("Soft studio light").AddComponent<Light>();key.type=LightType.Directional;key.intensity=1.1f;key.transform.rotation=Quaternion.Euler(45,-35,0);
  EditorSceneManager.SaveScene(scene,Scene);AssetDatabase.SaveAssets();
  Directory.CreateDirectory("Renders/ReferenceMatchedMoray");
  File.WriteAllText("Renders/ReferenceMatchedMoray/UnitySceneValidation.txt","PASS: Blender FBX imported with ReferenceSwim; automatic looping playback; original materials; sampled culling bounds; half-cycle deformation="+moved+"m; seam="+seam+"m.\n");
  Debug.Log("BLENDER_MORAY_SCENE_PASS "+Scene+" motion="+moved+" seam="+seam);
 }
}
}


