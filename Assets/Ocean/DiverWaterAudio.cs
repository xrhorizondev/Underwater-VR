using UnityEngine;
namespace Underwater {
// One local water voice; tracking jumps never produce a swimming splash.
public sealed class DiverWaterAudio:MonoBehaviour {
 AudioSource source;Vector3 lastHead,lastLeft,lastRight;bool primed;float level;
 void Start(){var go=new GameObject("Movement through water");go.transform.SetParent(transform,false);source=go.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=true;UnderwaterAudio.Configure(source,true,3,100);source.loop=true;go.transform.localPosition=new Vector3(0,-.5f,0);source.dopplerLevel=0;source.priority=100;source.volume=0;source.clip=Resources.Load<AudioClip>("DiverWaterMovement");if(source.clip)source.Play();}
 public static float MovementLevel(float headSpeed,float handSpeed,bool menu,bool jump)=>menu||jump?0:Mathf.Clamp01(headSpeed*.5f+handSpeed*.12f);
 void Update(){var d=Diver.Instance;if(!source||!d||!d.Head)return;float dt=Time.deltaTime;if(dt<=0)return;
  var h=d.Head.position;var l=d.Head.InverseTransformPoint(d.LeftPalm);var r=d.Head.InverseTransformPoint(d.RightPalm);
  if(!primed){lastHead=h;lastLeft=l;lastRight=r;primed=true;}
  float distance=Vector3.Distance(h,lastHead);bool jump=distance>1.5f;float hands=(Vector3.Distance(l,lastLeft)+Vector3.Distance(r,lastRight))/dt;
  float target=MovementLevel(distance/dt,hands,d.MenuOpen,jump);level=jump||d.MenuOpen?0:Mathf.MoveTowards(level,target,dt*(target>level?3:1.8f));
  source.volume=level*.12f*(d.VoicePlaying?.35f:1);source.pitch=Mathf.Lerp(.8f,1.3f,level);lastHead=h;lastLeft=l;lastRight=r;
 }
 void OnDisable(){if(source)source.Stop();primed=false;}
 void OnEnable(){if(source&&source.clip)source.Play();}
}
}
