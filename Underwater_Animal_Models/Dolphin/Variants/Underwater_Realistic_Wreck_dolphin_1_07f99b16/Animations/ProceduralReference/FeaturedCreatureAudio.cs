using UnityEngine;
namespace Underwater {
// Audio reads the actor's position; it never drives its movement or animation.
[RequireComponent(typeof(AudioSource))]
public sealed class FeaturedCreatureAudio:MonoBehaviour {
 public AudioClip clip;public float audibleDistance=6,volume=.1f;
 AudioSource source;Vector3 previous;float nextPass,start,until,offset=-1;bool dolphin,ready;
 public void Initialize(){if(ready)return;ready=true;source=GetComponent<AudioSource>();var life=GetComponent<SeaLife>();dolphin=GetComponent<DolphinSwimController>()||(life&&life.kind=="Dolphin");
  UnderwaterAudio.Configure(source,true,dolphin?32:audibleDistance,dolphin?85:140);source.minDistance=dolphin?2:.8f;
  clip=Resources.Load<AudioClip>(dolphin?"HydrophoneDolphin":"SharkWaterPass");source.clip=clip;previous=transform.position;nextPass=Time.time+UnderwaterAudio.Range(2f,6f);
 }
 void Awake(){Initialize();}
 void Update(){Initialize();float dt=Time.deltaTime;if(dt<=0)return;float now=Time.time,delta=Vector3.Distance(previous,transform.position),speed=delta/dt;previous=transform.position;var d=Diver.Instance;
  float distance=d&&d.Head?Vector3.Distance(transform.position,d.Head.position):float.MaxValue;bool near=d&&d.Head&&!d.MenuOpen&&distance<source.maxDistance;
  if(near&&delta<1.5f&&(dolphin||speed>.15f)&&now>=nextPass&&!source.isPlaying&&clip){
   if(!dolphin||UnderwaterAudio.TryBeginCall(source,now)){source.pitch=UnderwaterAudio.Range(.98f,1.02f);start=now;until=UnderwaterAudio.PlayExcerpt(source,now,dolphin?3f:1.5f,dolphin?5.5f:3f,ref offset);nextPass=until+UnderwaterAudio.Range(dolphin?7f:12f,dolphin?18f:24f);}
   else nextPass=now+UnderwaterAudio.Range(1f,3f);
  }
  float gate=near&&delta<1.5f?1:0,duck=d&&d.VoicePlaying?.4f:1;
  float target=(dolphin?.48f:Mathf.Min(volume,.1f))*gate*duck*UnderwaterAudio.Edge(now,start,until,.4f)*(dolphin?UnderwaterAudio.CallMix(now):Mathf.Clamp01(speed*.7f));
  source.volume=Mathf.MoveTowards(source.volume,target,dt*.65f);UnderwaterAudio.Filter(source,distance,dolphin?10000:3200,dolphin?3500:1000);
  if(source.isPlaying&&(now>=until||!near)&&source.volume<.001f)source.Stop();
 }
 void OnDisable(){if(source)source.Stop();}
}
}
