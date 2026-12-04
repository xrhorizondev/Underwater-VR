using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
public static class UnderwaterAudioValidation {
 static readonly string[] Clips={"HydrophoneReefBed","HydrophoneShrimp","HydrophoneWhale","RegulatorCycle","HydrophoneDolphin","HydrophoneOffshoreDolphin","HydrophoneHumpback","HydrophoneGrouper"};
 public static void Run(){
  foreach(string name in Clips){string path="Assets/Ocean/Resources/"+name+".wav";var importer=(AudioImporter)AssetImporter.GetAtPath(path);if(!importer)throw new Exception("Missing recording "+path);
   importer.forceToMono=true;var serialized=new SerializedObject(importer);var normalize=serialized.FindProperty("m_Normalize");if(normalize!=null)normalize.boolValue=false;serialized.ApplyModifiedPropertiesWithoutUndo();var settings=importer.defaultSampleSettings;settings.loadType=name=="HydrophoneReefBed"||name=="HydrophoneWhale"?AudioClipLoadType.CompressedInMemory:AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.Vorbis;settings.quality=.7f;importer.defaultSampleSettings=settings;importer.SaveAndReimport();
   var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);if(!clip||clip.channels!=1||clip.length<3)throw new Exception("Invalid recording "+name);
   // GetData requires decompressed import data; restore the runtime load type
   // after checking the samples so long ambience stays compressed on Quest.
   var runtimeLoadType=settings.loadType;if(runtimeLoadType!=AudioClipLoadType.DecompressOnLoad){settings.loadType=AudioClipLoadType.DecompressOnLoad;importer.defaultSampleSettings=settings;importer.SaveAndReimport();clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);}
   var samples=new float[clip.samples];if(!clip.GetData(samples,0))throw new Exception("Unreadable recording "+name);double energy=0;float peak=0;foreach(float value in samples){if(float.IsNaN(value))throw new Exception("Invalid audio samples "+name);energy+=value*value;peak=Mathf.Max(peak,Mathf.Abs(value));}if(peak>.98f||energy/samples.Length<.0000001)throw new Exception("Silent or clipped recording "+name);
   if(name=="RegulatorCycle"){
    if(clip.length<45)throw new Exception("Breathing recording must contain at least 45 seconds of natural variation");var envelope=DiverBreathing.BuildEnvelope(clip);
    if(envelope.Length<clip.length*19||envelope.Any(v=>float.IsNaN(v)||v<0||v>1))throw new Exception("Invalid breathing envelope");
    for(int start=0;start+200<=envelope.Length;start+=200)if(!envelope.Skip(start).Take(200).Any(v=>v>.1f)||!envelope.Skip(start).Take(200).Any(v=>v<.05f))throw new Exception("Breathing envelope must alternate throughout the recording");
   }
   if(name=="HydrophoneReefBed"&&clip.length<58)throw new Exception("Background recording too short for extended passages");Debug.Log("UNDERWATER_RECORDING "+name+" seconds="+clip.length);
   if(runtimeLoadType!=AudioClipLoadType.DecompressOnLoad){settings.loadType=runtimeLoadType;importer.defaultSampleSettings=settings;importer.SaveAndReimport();}
  }
  if(AudioSettings.GetSpatializerPluginName()!="Meta XR Audio"||!AudioSettings.GetSpatializerPluginNames().Contains("Meta XR Audio"))throw new Exception("Meta HRTF not loaded");
  var settingsAsset=MetaXRAudioSettings.Instance;settingsAsset.voiceLimit=16;EditorUtility.SetDirty(settingsAsset);AssetDatabase.SaveAssets();
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");var listeners=UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None);if(listeners.Length!=1||!listeners[0].enabled||!listeners[0].GetComponent<Camera>())throw new Exception("Expected exactly one VR camera listener");
  if(ReefSoundscape.ReefDensity(OceanWorld.Centers[0])<.9f||ReefSoundscape.ReefDensity(OceanWorld.Centers[6])>.01f)throw new Exception("Habitat blend incorrect");
  var root=new GameObject("Audio validation only");try{var soundscape=root.AddComponent<ReefSoundscape>();soundscape.Initialize();var sources=root.GetComponentsInChildren<AudioSource>().Concat(GameObject.Find("World-anchored underwater audio").GetComponentsInChildren<AudioSource>()).ToArray();if(sources.Length!=7)throw new Exception("Unbounded environment voices");foreach(var source in sources){if(source.loop||source.playOnAwake)throw new Exception("Unexpected continuous loop");if(source.spatialBlend==1&&(!source.spatialize||!source.GetComponent<MetaXRAudioSource>()||source.GetComponent<MetaXRAudioSource>().EnableAcoustics))throw new Exception("HRTF configuration incorrect");}}
  finally{UnityEngine.Object.DestroyImmediate(root);}
  ValidateEcosystem();
  Directory.CreateDirectory("Renders/UnderwaterAudio");File.WriteAllText("Renders/UnderwaterAudio/Validation.txt","PASS: Eight mono recorded assets imported; non-silent, no sample clipping.\nPASS: Meta XR Audio native HRTF loaded. Voice limit 16, room reflections disabled.\nPASS: One VR camera listener; seven bounded environmental voices, non-looping.\nPASS: Offshore placement in every habitat remains underwater, varies in direction/depth and stays outside reef corridor.\nPASS: Nearby dolphin sources remain attached to their actor and use recorded communication with smooth attenuation.\nPASS: Audio randomness preserves Unity gameplay random state.\nPASS: Surface-wave legacy sources stopped and disconnected.\nPASS: Quiet periods suppress new animal calls.\nNOT TESTED: headset listening, perceived localization/realism, combined-output clipping, Quest frame time.\nRecordings and credits: Tools/NaturalAudio/UNDERWATER_AUDIO.md.\n");Debug.Log("UNDERWATER_AUDIO_VALIDATED");
 }
 static void ValidateEcosystem(){
  var randomState=UnityEngine.Random.state;float expected=UnityEngine.Random.value;UnityEngine.Random.state=randomState;
  for(int i=0;i<200;i++)UnderwaterAudio.Range(30,90);if(UnityEngine.Random.value!=expected)throw new Exception("Audio changes gameplay RNG");UnityEngine.Random.state=randomState;
  foreach(var center in OceanWorld.Centers)for(int angle=0;angle<360;angle+=15)foreach(bool large in new[]{false,true}){
   var position=ReefSoundscape.OffshorePosition(center,large,angle,large?110:60,angle%2==0?-18:6);
   if(position.y>4||position.y< -65||Mathf.Abs(position.x)<(large?45:28)||(position-center).magnitude<28)throw new Exception("Invalid environmental call position");
  }
  var actor=new GameObject("Dolphin audio validation");var legacy=new GameObject("Legacy wave audio validation");
  try{
   actor.AddComponent<SeaLife>().kind="Dolphin";actor.AddComponent<FeaturedCreatureAudio>().Initialize();var source=actor.GetComponent<AudioSource>();
   if(!source.clip||source.clip.name!="HydrophoneDolphin"||source.transform!=actor.transform||source.spatialBlend!=1||source.maxDistance<28||source.reverbZoneMix!=0)throw new Exception("Dolphin audio not attached/configured");
   var curve=source.GetCustomCurve(AudioSourceCurveType.CustomRolloff);float previous=1;for(int i=0;i<=100;i++){float gain=curve.Evaluate(i/100f);if(gain>previous+.0001f||gain<0)throw new Exception("Non-monotonic audio attenuation");previous=gain;}
   UnderwaterAudio.Filter(source,1,10000,3500);float near=source.GetComponent<AudioLowPassFilter>().cutoffFrequency;UnderwaterAudio.Filter(source,32,10000,3500);if(source.GetComponent<AudioLowPassFilter>().cutoffFrequency>=near)throw new Exception("Distance filtering failed");
   var wave=legacy.AddComponent<AudioSource>();wave.clip=Resources.Load<AudioClip>("ReefWaterAmbience");wave.loop=true;wave.playOnAwake=true;ReefSoundscape.RemoveSurfaceAudio();if(wave.clip||wave.loop||wave.playOnAwake)throw new Exception("Surface wave audio survived");
   UnderwaterAudio.ResetCalls();UnderwaterAudio.QuietUntil(20);if(UnderwaterAudio.TryBeginCall(source,10)||!UnderwaterAudio.IsQuiet(19)||UnderwaterAudio.IsQuiet(21))throw new Exception("Quiet call gating failed");
  }finally{UnderwaterAudio.ResetCalls();UnityEngine.Object.DestroyImmediate(actor);UnityEngine.Object.DestroyImmediate(legacy);}
 }
}
}

