using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.XR;
namespace Underwater {
// Temporary review-build fixture only. No instance is added to normal builds.
public sealed class CreatureEyeVrReview:MonoBehaviour {
 public Transform[] specimens;public string[] labels;public Light reviewLight;public TextMesh caption;
 Camera view;int stereoFrames;readonly List<XRDisplaySubsystem> displays=new();
 static bool Requested(){
#if UNITY_ANDROID && !UNITY_EDITOR
  using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");using var intent=activity.Call<AndroidJavaObject>("getIntent");return intent.Call<bool>("getBooleanExtra","reefEyeReview",false);
#else
  return false;
#endif
 }
 bool Ready(){SubsystemManager.GetSubsystems(displays);return Application.isFocused&&view&&view.stereoEnabled&&displays.Exists(d=>d.running);}
 void Rendered(Camera camera){if(camera==view&&Ready())stereoFrames++;}
 IEnumerator Start(){
  if(!Requested()){Destroy(gameObject);yield break;}
  view=Camera.main;Camera.onPostRender+=Rendered;float deadline=Time.realtimeSinceStartup+120;
  while((!Ready()||stereoFrames<4)&&Time.realtimeSinceStartup<deadline)yield return new WaitForSecondsRealtime(.2f);
  if(!Ready()||stereoFrames<4){Debug.LogWarning("EYE_VR_UNVERIFIED headset not actively rendering");yield break;}
  transform.SetParent(view.transform,false);string folder=Path.Combine(Application.persistentDataPath,"CreatureEyeReview");Directory.CreateDirectory(folder);int samples=0;
  using var exploration=new ReefDiagnosticExploration();
  for(int i=0;i<specimens.Length;i++)for(int state=0;state<3;state++){
   foreach(var specimen in specimens)specimen.gameObject.SetActive(false);var target=specimens[i];target.gameObject.SetActive(true);
   float distance=state==2?2.2f:1.1f;target.localPosition=new Vector3(0,-.06f,distance);target.localRotation=Quaternion.Euler(0,state==1?115:70,0);
   reviewLight.intensity=state==2?.08f:.65f;reviewLight.color=state==2?new Color(.2f,.5f,.8f):new Color(.65f,.85f,1);
   caption.text=labels[i]+" | "+(state==0?"side / near":state==1?"grazing / near":"blue / far");caption.transform.localPosition=new Vector3(0,.28f,1);
   int before=stereoFrames;deadline=Time.realtimeSinceStartup+45;
   while((!Ready()||stereoFrames-before<60)&&Time.realtimeSinceStartup<deadline)yield return null;
   if(!Ready()||stereoFrames-before<60){Debug.LogWarning("EYE_VR_UNVERIFIED interrupted at "+labels[i]);yield break;}
   yield return new WaitForEndOfFrame();string path=Path.Combine(folder,"Eye_"+i.ToString("00")+"_"+state+".png");
   if(File.Exists(path))File.Delete(path);ScreenCapture.CaptureScreenshot(path,ScreenCapture.StereoScreenCaptureMode.BothEyes);
   yield return new WaitForSecondsRealtime(1.5f);
   if(!File.Exists(path)||new FileInfo(path).Length<1000){Debug.LogWarning("EYE_VR_UNVERIFIED missing stereo capture "+path);yield break;}
   samples++;Debug.Log("EYE_VR_SAMPLE creature="+labels[i]+" state="+state+" stereoFrames="+(stereoFrames-before)+" focused=true file="+path);
  }
  foreach(var specimen in specimens)specimen.gameObject.SetActive(false);reviewLight.enabled=false;caption.text="Eye review complete";
  Debug.Log("EYE_VR_VERIFIED samples="+samples+" stereoFrames="+stereoFrames+" graphics="+SystemInfo.graphicsDeviceType+" output="+folder);
  yield return new WaitForSecondsRealtime(2);Destroy(gameObject);
 }
 void OnDestroy(){Camera.onPostRender-=Rendered;}
}
}
