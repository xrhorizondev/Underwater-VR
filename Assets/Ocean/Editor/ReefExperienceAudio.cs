using System;
using System.IO;
using UnityEngine;
using UnityEditor;
namespace Underwater.Editor {
public static class ReefExperienceAudio {
 const int Rate=24000;const string Folder="Assets/Ocean/Resources/";
 public static void Bake(){
  Write("DiverWaterMovement",8,0);if(!File.Exists("Assets/Ocean/Resources/RegulatorCycle.wav"))Write("DiverBubbleRelease",.22f,1);Write("ReefFishCroaks",11,2);Write("ReefFishPops",13,3);Write("SharkWaterPass",9,4);AssetDatabase.Refresh();
  foreach(string n in new[]{"DiverWaterMovement","DiverBubbleRelease","ReefFishCroaks","ReefFishPops","SharkWaterPass"}){
   var importer=(AudioImporter)AssetImporter.GetAtPath(Folder+n+".wav");var settings=importer.defaultSampleSettings;settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.Vorbis;settings.quality=.7f;importer.defaultSampleSettings=settings;importer.forceToMono=true;importer.SaveAndReimport();
   var clip=Resources.Load<AudioClip>(n);if(!clip)throw new Exception("Missing audio "+n);var samples=new float[clip.samples*clip.channels];if(!clip.GetData(samples,0))throw new Exception("Unreadable audio "+n);double energy=0;float peak=0;foreach(var value in samples){energy+=value*value;peak=Mathf.Max(peak,Mathf.Abs(value));}if(energy<.001||peak>.96f)throw new Exception("Silent/clipped "+n);Debug.Log("EXPERIENCE_AUDIO_VALIDATED "+n+" peak="+peak+" rms="+Math.Sqrt(energy/samples.Length));
  }
  if(DiverWaterAudio.MovementLevel(0,0,false,false)!=0||DiverWaterAudio.MovementLevel(2,0,false,false)<.9f||DiverWaterAudio.MovementLevel(5,5,false,true)!=0||DiverWaterAudio.MovementLevel(5,5,true,false)!=0)throw new Exception("Movement audio gating failed");
 }
 static void Write(string name,float duration,int kind){int count=Mathf.RoundToInt(duration*Rate);var random=new System.Random(840+kind);float low=0,slow=0;double phase=0;using(var w=new BinaryWriter(File.Create(Folder+name+".wav"))){w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+count*2);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(Rate);w.Write(Rate*2);w.Write((short)2);w.Write((short)16);w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(count*2);
  for(int i=0;i<count;i++){float t=i/(float)Rate;float noise=(float)random.NextDouble()*2-1;low=Mathf.Lerp(low,noise,.055f);slow=Mathf.Lerp(slow,low,.008f);float value=0;
   if(kind==0)value=(low*.8f+slow*1.5f)*(.75f+.2f*Mathf.Sin(t*2.4f));
   if(kind==1){float age=t%.047f;value=(Mathf.Sin(2*Mathf.PI*(540+1800*age)*age)*Mathf.Exp(-age*95)*.23f+low*.18f)*Mathf.Sin(Mathf.PI*t/duration);}
   if(kind==2){float age=t%2.71f;float env=age<.28f?Mathf.Sin(age/.28f*Mathf.PI):0;phase+=2*Math.PI*(115+35*Mathf.Sin(t*19))/Rate;value=((float)Math.Sin(phase)*.22f+low*.1f)*env;}
   if(kind==3){float age=t%1.83f;for(int p=0;p<3;p++){float a=age-p*.09f;if(a>0&&a<.07f)value+=Mathf.Sin(a*2*Mathf.PI*(260+p*90))*Mathf.Exp(-a*85)*.3f;}}
   if(kind==4)value=(slow*2+low*.4f)*(.45f+.4f*Mathf.Pow(Mathf.Sin(t*Mathf.PI/duration),2));
   float edge=Mathf.Clamp01(Mathf.Min(t/.02f,(duration-t)/.04f));w.Write((short)(Mathf.Clamp(value*edge,-.9f,.9f)*32767));
  }
 }}
}
}
