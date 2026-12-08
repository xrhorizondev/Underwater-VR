using System;using System.Diagnostics;using UnityEngine;
namespace Underwater {
public sealed class ReefWorkMetrics:MonoBehaviour {
 public enum Work {SpaceAvoid,SpaceLimit,SpaceRotation,Ground,BodyMove,Head,LOD,Patrol,Animation,School,Glove,Motor}
 static readonly long[] ticks=new long[12];static readonly int[] calls=new int[12];static bool enabledProbe;int sampled;float start;
 public readonly struct Scope:IDisposable {readonly int id;readonly long begin;public Scope(int index){id=index;begin=Stopwatch.GetTimestamp();}public void Dispose(){if(begin==0)return;ticks[id]+=Stopwatch.GetTimestamp()-begin;calls[id]++;}}
 public static Scope Measure(Work work)=>enabledProbe&&(Time.frameCount&7)==0?new Scope((int)work):default;
 void Awake(){enabledProbe=true;start=Time.realtimeSinceStartup;}
 void LateUpdate(){if((Time.frameCount&7)==0)sampled++;if(Time.realtimeSinceStartup-start<5)return;string line="REEF_WORK sampledFrames="+sampled;for(int i=0;i<12;i++){line+=" "+(Work)i+"Ms="+(ticks[i]*1000.0/Stopwatch.Frequency/Math.Max(1,sampled)).ToString("F2")+" calls="+calls[i];ticks[i]=0;calls[i]=0;}UnityEngine.Debug.Log(line);sampled=0;start=Time.realtimeSinceStartup;}
 void OnDestroy(){enabledProbe=false;}
}
}
