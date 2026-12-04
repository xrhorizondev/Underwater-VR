using UnityEngine;
namespace Underwater {
public static class UnderwaterAudio {
 static readonly System.Random random=new System.Random();
 static readonly System.Collections.Generic.List<AudioSource> calls=new System.Collections.Generic.List<AudioSource>(3);
 static float nextCall,quietUntil;
 public static float Range(float min,float max)=>Mathf.Lerp(min,max,(float)random.NextDouble());
 public static int Index(int count)=>random.Next(count);
 public static bool IsQuiet(float now)=>now<quietUntil;
 public static float CallMix(float now)=>IsQuiet(now)?.12f:1;
 public static void ResetCalls(){calls.Clear();nextCall=quietUntil=0;}
 public static void QuietUntil(float until){quietUntil=Mathf.Max(quietUntil,until);}
 public static bool TryBeginCall(AudioSource source,float now){calls.RemoveAll(a=>!a||!a.isPlaying);if(IsQuiet(now)||now<nextCall||calls.Count>=3)return false;calls.Add(source);nextCall=now+Range(2.5f,5f);return true;}
 public static float Edge(float now,float start,float end,float fade)=>Mathf.Clamp01(Mathf.Min((now-start)/fade,(end-now)/fade));
 public static float PlayExcerpt(AudioSource source,float now,float minDuration,float maxDuration,ref float previousOffset){
  float duration=Mathf.Min(source.clip.length,Range(minDuration,maxDuration)),available=Mathf.Max(0,source.clip.length-duration);
  float offset=Range(0,available);if(available>1&&Mathf.Abs(offset-previousOffset)<available*.25f)offset=(offset+available*.5f)%available;
  previousOffset=offset;source.time=offset;source.volume=0;source.Play();return now+duration/source.pitch;
 }
 public static void Filter(AudioSource source,float distance,float nearCutoff,float farCutoff){source.GetComponent<AudioLowPassFilter>().cutoffFrequency=Mathf.Lerp(nearCutoff,farCutoff,Mathf.SmoothStep(0,1,Mathf.InverseLerp(source.minDistance,source.maxDistance,distance)));}
 public static AudioSource Create(Transform parent,string label,bool spatial,float distance,int priority){var go=new GameObject(label);go.transform.SetParent(parent,false);var source=go.AddComponent<AudioSource>();Configure(source,spatial,distance,priority);return source;}
 public static void Configure(AudioSource source,bool spatial,float distance,int priority){
  source.playOnAwake=false;source.loop=false;source.volume=0;source.spatialBlend=spatial?1:0;source.spatialize=spatial;source.dopplerLevel=0;source.rolloffMode=AudioRolloffMode.Custom;source.minDistance=.8f;source.maxDistance=distance;source.priority=priority;source.reverbZoneMix=0;
  source.SetCustomCurve(AudioSourceCurveType.CustomRolloff,new AnimationCurve(new Keyframe(0,1),new Keyframe(.1f,.8f),new Keyframe(.35f,.4f),new Keyframe(.65f,.14f),new Keyframe(1,0)));
  if(spatial){var hrtf=source.GetComponent<MetaXRAudioSource>();if(!hrtf)hrtf=source.gameObject.AddComponent<MetaXRAudioSource>();hrtf.EnableSpatialization=true;hrtf.EnableAcoustics=false;}
  var low=source.GetComponent<AudioLowPassFilter>();if(!low)low=source.gameObject.AddComponent<AudioLowPassFilter>();low.cutoffFrequency=5000;low.lowpassResonanceQ=1;
  var high=source.GetComponent<AudioHighPassFilter>();if(!high)high=source.gameObject.AddComponent<AudioHighPassFilter>();high.cutoffFrequency=80;high.highpassResonanceQ=1;
 }
}
}
