using System.Collections.Generic;
using UnityEngine;
namespace Underwater {
// Two short water-displacement voices; no synthetic animal vocalizations.
public sealed class CreatureProximityAudio:MonoBehaviour {
 readonly List<Transform> animals=new List<Transform>();readonly AudioSource[] voices=new AudioSource[2];readonly Transform[] owners=new Transform[2];readonly Vector3[] previous=new Vector3[2];readonly float[] start=new float[2],until=new float[2],offset={-1,-1};
 AudioClip movement;float nextPass;
 void Start(){movement=Resources.Load<AudioClip>("SharkWaterPass");foreach(var life in FindObjectsByType<SeaLife>(FindObjectsSortMode.None)){string n=life.kind.ToLowerInvariant();if((n.Contains("shark")||n.Contains("ray")||n.Contains("moray")||n.Contains("turtle")||n.Contains("squid")||n.Contains("grouper")||n.Contains("dolphin"))&&(!life.GetComponent<FeaturedCreatureAudio>()||n.Contains("dolphin")))animals.Add(life.transform);}
  foreach(var school in FindObjectsByType<FishSchool>(FindObjectsSortMode.None))if(!animals.Contains(school.transform))animals.Add(school.transform);
  for(int i=0;i<voices.Length;i++){voices[i]=UnderwaterAudio.Create(transform,"Nearby water displacement "+i,true,7,150);voices[i].clip=movement;}
 }
 void Update(){var d=Diver.Instance;if(!d||!d.Head)return;float now=Time.time,dt=Time.deltaTime;if(dt<=0)return;
  for(int i=0;i<voices.Length;i++){var a=voices[i];if(!owners[i]){if(a.isPlaying)a.Stop();continue;}var owner=owners[i];float delta=Vector3.Distance(owner.position,previous[i]),speed=delta/dt;previous[i]=owner.position;a.transform.position=owner.position;
   float distance=Vector3.Distance(owner.position,d.Head.position);float gate=d.MenuOpen||!owner.gameObject.activeInHierarchy||now>=until[i]||delta>1.5f?0:Mathf.Clamp01(speed*.7f);
   a.volume=Mathf.MoveTowards(a.volume,.065f*gate*UnderwaterAudio.Edge(now,start[i],until[i],.4f)*(d.VoicePlaying?.3f:1),dt*.2f);UnderwaterAudio.Filter(a,distance,2800,700);
   if(a.volume<.001f&&(gate==0||!a.isPlaying)){a.Stop();owners[i]=null;}
  }
  if(d.MenuOpen||now<nextPass)return;nextPass=now+UnderwaterAudio.Range(2,5);animals.RemoveAll(t=>!t);
  // Nearest moving actor wins, rather than repeatedly selecting the first school.
  Transform nearest=null;float closest=36;
  foreach(var animal in animals){if(!animal.gameObject.activeInHierarchy)continue;bool taken=false;foreach(var owner in owners)if(owner==animal)taken=true;if(taken)continue;float distance=(animal.position-d.Head.position).sqrMagnitude;if(distance<closest){closest=distance;nearest=animal;}}
  if(!nearest||!movement)return;
  for(int i=0;i<voices.Length;i++)if(!owners[i]){owners[i]=nearest;previous[i]=nearest.position;start[i]=now;voices[i].transform.position=nearest.position;voices[i].pitch=UnderwaterAudio.Range(.98f,1.02f);until[i]=UnderwaterAudio.PlayExcerpt(voices[i],now,1.5f,3,ref offset[i]);return;}
 }
 void OnDisable(){for(int i=0;i<voices.Length;i++){if(voices[i])voices[i].Stop();owners[i]=null;}}
}
}
