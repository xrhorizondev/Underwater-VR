using UnityEngine;
namespace Underwater {
// Recorded fauna only. World-fixed calls imply animals beyond visual range.
public class ReefSoundscape:MonoBehaviour {
 Transform environmentRoot;AudioSource water,effects,whale,dolphin;readonly AudioSource[] reef=new AudioSource[3];
 readonly float[] reefStart=new float[3],reefEnd=new float[3],reefOffset={-1,-1,-1};
 AudioClip click,travel,blue,humpback;bool ready,useBlue;float nextBed,nextWhale,nextDolphin,nextReef,quietAt,bedEnd,bedStart,whaleStart,whaleEnd,dolphinStart,dolphinEnd,whaleOffset=-1,dolphinOffset=-1,lastBearing;
 public void Initialize(){if(ready)return;UnderwaterAudio.ResetCalls();environmentRoot=new GameObject("World-anchored underwater audio").transform;
  water=UnderwaterAudio.Create(transform,"Hydrophone diffuse bed",false,35,96);water.clip=Resources.Load<AudioClip>("HydrophoneReefBed");
  effects=UnderwaterAudio.Create(transform,"Travel cues",false,1,80);effects.volume=.12f;
  whale=UnderwaterAudio.Create(environmentRoot,"Distant recorded whale",true,260,130);whale.minDistance=24;whale.spread=22;whale.GetComponent<AudioHighPassFilter>().cutoffFrequency=25;
  blue=Resources.Load<AudioClip>("HydrophoneWhale");humpback=Resources.Load<AudioClip>("HydrophoneHumpback");useBlue=UnderwaterAudio.Index(2)==0;
  dolphin=UnderwaterAudio.Create(environmentRoot,"Distant dolphin communication",true,150,145);dolphin.minDistance=10;dolphin.clip=Resources.Load<AudioClip>("HydrophoneOffshoreDolphin");
  string[] names={"HydrophoneShrimp","HydrophoneReefBed","HydrophoneGrouper"};
  for(int i=0;i<reef.Length;i++){reef[i]=UnderwaterAudio.Create(environmentRoot,"Recorded reef activity "+i,true,38,170);reef[i].minDistance=2;reef[i].clip=Resources.Load<AudioClip>(names[i]);}
  click=Resources.Load<AudioClip>("ReefClick");travel=Resources.Load<AudioClip>("ReefTravel");float now=Time.time;
  quietAt=now+UnderwaterAudio.Range(65,110);nextWhale=now+UnderwaterAudio.Range(30,90);nextDolphin=now+UnderwaterAudio.Range(18,45);nextReef=now+UnderwaterAudio.Range(5,12);lastBearing=UnderwaterAudio.Range(0,360);ready=true;
 }
 void Start(){Initialize();if(!GetComponent<DiverWaterAudio>())gameObject.AddComponent<DiverWaterAudio>();if(!GetComponent<CreatureProximityAudio>())gameObject.AddComponent<CreatureProximityAudio>();
  foreach(var life in FindObjectsByType<SeaLife>(FindObjectsSortMode.None))if(life.kind=="Dolphin"&&!life.GetComponent<FeaturedCreatureAudio>())life.gameObject.AddComponent<FeaturedCreatureAudio>();
  RemoveSurfaceAudio();
 }
 // Explicit legacy clips are rejected even if a saved AudioSource refers to them.
 public static bool IsSurfaceClip(AudioClip clip){if(!clip)return false;string n=clip.name.ToLowerInvariant();return n=="reefwaterambience"||n.Contains("surfacewave")||n.Contains("surface_wave")||n.Contains("surf_break")||n.Contains("shoreline")||n.Contains("oceanwaves")||n.Contains("ocean_waves");}
 public static void RemoveSurfaceAudio(){foreach(var source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(IsSurfaceClip(source.clip)){source.Stop();source.playOnAwake=false;source.loop=false;source.clip=null;}}
 static readonly int[] ReefZones={0,1,2,7};
 public static float ReefDensity(Vector3 position){float density=0;foreach(int z in ReefZones)density=Mathf.Max(density,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(10,30,Vector3.Distance(position,OceanWorld.Centers[z]))));return density;}
 // Offshore positions outside the narrow reef corridor, always below the surface.
 public static Vector3 OffshorePosition(Vector3 listener,bool whale,float bearing,float radius,float depth){
  float radians=bearing*Mathf.Deg2Rad;var p=listener+new Vector3(Mathf.Cos(radians)*radius,depth,Mathf.Sin(radians)*radius);
  float offshore=whale?45:28;if(Mathf.Abs(p.x)<offshore)p.x=(Mathf.Cos(radians)>=0?1:-1)*offshore;
  p.y=Mathf.Clamp(p.y,-65,whale?-5:4);return p;
 }
 Vector3 NextPosition(Vector3 head,bool large){lastBearing=(lastBearing+UnderwaterAudio.Range(65,295))%360;return OffshorePosition(head,large,lastBearing,UnderwaterAudio.Range(large?75:38,large?145:85),UnderwaterAudio.Range(large?-22:-12,large?5:8));}
 void Update(){if(!ready)return;var d=Diver.Instance;if(!d||!d.Head)return;float now=Time.time,dt=Time.deltaTime;var head=d.Head.position;
  float deep=Mathf.Clamp01((-head.y-8)/38),density=ReefDensity(head),duck=d.VoicePlaying?.35f:1;
  if(now>=quietAt){float end=now+UnderwaterAudio.Range(6,12);UnderwaterAudio.QuietUntil(end);quietAt=end+UnderwaterAudio.Range(65,110);}
  float calm=UnderwaterAudio.CallMix(now),menu=d.MenuOpen?.25f:1;
  if(!water.isPlaying&&now>=nextBed&&water.clip){float duration=Mathf.Min(water.clip.length,UnderwaterAudio.Range(45,58));water.time=UnderwaterAudio.Range(0,Mathf.Max(0,water.clip.length-duration));water.Play();bedStart=now;bedEnd=now+duration;}
  water.volume=Mathf.MoveTowards(water.volume,.20f*Mathf.Lerp(.18f,1,density)*Mathf.Lerp(1,.4f,deep)*duck*Mathf.Lerp(.35f,1,calm)*menu*UnderwaterAudio.Edge(now,bedStart,bedEnd,3),dt*.12f);
  if(water.isPlaying&&now>=bedEnd){water.Stop();nextBed=now+UnderwaterAudio.Range(.5f,1.5f);}water.GetComponent<AudioLowPassFilter>().cutoffFrequency=Mathf.Lerp(4500,1400,deep);
  if(now>=nextWhale&&!whale.isPlaying&&!d.MenuOpen&&!UnderwaterAudio.IsQuiet(now)){
   whale.clip=useBlue?blue:humpback;if(whale.clip&&UnderwaterAudio.TryBeginCall(whale,now)){useBlue=!useBlue;whale.transform.position=NextPosition(head,true);whale.pitch=UnderwaterAudio.Range(.98f,1.02f);whaleStart=now;whaleEnd=UnderwaterAudio.PlayExcerpt(whale,now,12,20,ref whaleOffset);nextWhale=now+UnderwaterAudio.Range(30,90);}
  }
  if(now>=nextDolphin&&!dolphin.isPlaying&&!d.MenuOpen&&!UnderwaterAudio.IsQuiet(now)&&dolphin.clip&&UnderwaterAudio.TryBeginCall(dolphin,now)){
   dolphin.transform.position=NextPosition(head,false);dolphin.pitch=UnderwaterAudio.Range(.98f,1.02f);dolphinStart=now;dolphinEnd=UnderwaterAudio.PlayExcerpt(dolphin,now,3,5.5f,ref dolphinOffset);nextDolphin=now+UnderwaterAudio.Range(35,75);
  }
  UpdateCall(whale,head,now,whaleStart,whaleEnd,.30f*duck*calm*menu,850,280,dt);
  UpdateCall(dolphin,head,now,dolphinStart,dolphinEnd,.25f*duck*calm*menu,6500,2200,dt);
  int active=0;foreach(var patch in reef)if(patch.isPlaying)active++;
  if(now>=nextReef){nextReef=now+UnderwaterAudio.Range(8,20);if(density>.15f&&calm>.5f&&!d.MenuOpen&&active<2){
   int first=UnderwaterAudio.Index(reef.Length);for(int j=0;j<reef.Length;j++){int i=(first+j)%reef.Length;var a=reef[i];if(a.isPlaying||!a.clip)continue;
    int zone=ReefZones[0];float nearest=float.MaxValue;foreach(int z in ReefZones){float distance=(head-OceanWorld.Centers[z]).sqrMagnitude;if(distance<nearest){nearest=distance;zone=z;}}
    float angle=UnderwaterAudio.Range(0,Mathf.PI*2),radius=UnderwaterAudio.Range(5,17);var center=OceanWorld.Centers[zone];a.transform.position=center+new Vector3(Mathf.Cos(angle)*radius,UnderwaterAudio.Range(-3,0),Mathf.Sin(angle)*radius);
    a.pitch=UnderwaterAudio.Range(.98f,1.02f);reefStart[i]=now;reefEnd[i]=UnderwaterAudio.PlayExcerpt(a,now,i==1?8:3,i==1?16:5,ref reefOffset[i]);break;
   }
  }}
  for(int i=0;i<reef.Length;i++)UpdateCall(reef[i],head,now,reefStart[i],reefEnd[i],(i==2?.10f:.075f)*density*duck*calm*menu,5000,i==2?800:1600,dt);
 }
 static void UpdateCall(AudioSource source,Vector3 listener,float now,float start,float end,float gain,float nearCutoff,float farCutoff,float dt){
  float target=gain*UnderwaterAudio.Edge(now,start,end,source.maxDistance>100?1.5f:.4f);source.volume=Mathf.MoveTowards(source.volume,target,dt*.35f);UnderwaterAudio.Filter(source,Vector3.Distance(listener,source.transform.position),nearCutoff,farCutoff);
  if(source.isPlaying&&now>=end&&source.volume<.001f)source.Stop();
 }
 void OnDisable(){if(water)water.Stop();if(whale)whale.Stop();if(dolphin)dolphin.Stop();foreach(var a in reef)if(a)a.Stop();if(effects)effects.Stop();}
 void OnDestroy(){if(environmentRoot){if(Application.isPlaying)Destroy(environmentRoot.gameObject);else DestroyImmediate(environmentRoot.gameObject);}}
 public void Cue(bool teleport){var clip=teleport?travel:click;if(effects&&clip)effects.PlayOneShot(clip);}
}
}
