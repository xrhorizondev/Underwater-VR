using UnityEngine;
namespace Underwater {
// Audio time is the sole breathing clock, shared with exhaled particles and sound.
public sealed class DiverBreathing:MonoBehaviour {
 const int EnvelopeRate=20;
 AudioSource source;float nextBreath;float[] envelope;
 public float ExhaleEnvelope{
  get{if(!source||!source.isPlaying||envelope==null||envelope.Length==0)return 0;float frame=source.time*EnvelopeRate;int i=Mathf.Min((int)frame,envelope.Length-1);return Mathf.Lerp(envelope[i],envelope[Mathf.Min(i+1,envelope.Length-1)],frame-i);}
 }
 void Start(){source=UnderwaterAudio.Create(transform,"Regulator breathing",false,1,70);source.clip=Resources.Load<AudioClip>("RegulatorCycle");if(source.clip)envelope=BuildEnvelope(source.clip);}
 // Follow the low-frequency bubble energy throughout the recording, rather
 // than emitting only in the first 1.8 seconds of a repeated four-second clip.
 public static float[] BuildEnvelope(AudioClip clip){
  var samples=new float[clip.samples*clip.channels];if(!clip.GetData(samples,0))return new float[0];
  int window=Mathf.Max(1,clip.frequency/EnvelopeRate);var result=new float[Mathf.CeilToInt((float)clip.samples/window)];
  float low=0,alpha=1-Mathf.Exp(-2*Mathf.PI*450/clip.frequency),peak=0;
  for(int frame=0;frame<result.Length;frame++){double energy=0;int start=frame*window,end=Mathf.Min(start+window,clip.samples);
   for(int i=start;i<end;i++){float sample=0;for(int channel=0;channel<clip.channels;channel++)sample+=samples[i*clip.channels+channel]/clip.channels;low+=alpha*(sample-low);energy+=low*low;}
   result[frame]=Mathf.Sqrt((float)(energy/Mathf.Max(1,end-start)));peak=Mathf.Max(peak,result[frame]);
  }
  for(int i=0;i<result.Length;i++)result[i]=Mathf.SmoothStep(0,1,Mathf.InverseLerp(peak*.18f,peak*.65f,result[i]));return result;
 }
 void Update(){if(!source||!source.clip)return;if(!source.isPlaying&&Time.time>=nextBreath){source.pitch=Random.Range(.98f,1.02f);source.Play();nextBreath=Time.time+source.clip.length/source.pitch+Random.Range(.4f,1.2f);}source.volume=Mathf.MoveTowards(source.volume,Diver.Instance&&Diver.Instance.VoicePlaying?.10f:.25f,Time.deltaTime*.4f);}
 void OnDisable(){if(source)source.Stop();}
}
}
