using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
namespace Underwater.Editor {
public static class DolphinMorayBodyValidation {
 const string Scene="Assets/Scenes/Underwater_Realistic.unity",Output="Renders/DolphinMorayBody/";
 public static void Run(){Directory.CreateDirectory(Output);Dolphins();Moray();MoraySandTravelCheck.Run();Debug.Log("DOLPHIN_MORAY_BODY_VALIDATED");}
 static void Dolphins(){
  EditorSceneManager.OpenScene(Scene);var report=new System.Text.StringBuilder();
  foreach(var dolphin in Object.FindObjectsByType<DolphinSwimController>(FindObjectsSortMode.None)){
   dolphin.Initialize();var driver=dolphin.suppliedSwim;var bones=dolphin.skin.bones;var positions=bones.Select(b=>b.localPosition).ToArray();var scales=bones.Select(b=>b.localScale).ToArray();var body=bones.First(b=>b.name=="spine.001");var head=bones.First(b=>b.name=="head_01");Quaternion bodyFirst=body.localRotation,headFirst=head.localRotation;float bodyRange=0,headRange=0,skinTravel=0,bodySkin=0,headSkin=0;Vector3[] first=null;float speed=dolphin.referenceSpeed;bool capturedUp=false,capturedDown=false;
   for(int frame=0;frame<360;frame++){
    dolphin.transform.position+=dolphin.transform.forward*speed/72;driver.StepPlayback(1f/72);
    bodyRange=Mathf.Max(bodyRange,Quaternion.Angle(bodyFirst,body.localRotation));headRange=Mathf.Max(headRange,Quaternion.Angle(headFirst,head.localRotation));
    for(int i=0;i<bones.Length;i++)if(Vector3.Distance(positions[i],bones[i].localPosition)>.0001f||Vector3.Distance(scales[i],bones[i].localScale)>.00001f)throw new Exception("Dolphin body overlay changes bone lengths/scales");
    if(frame%18==0){var world=OctopusRepairValidation.Points(dolphin.skin);var renderBounds=dolphin.skin.bounds;renderBounds.Expand(.002f);foreach(var p in world)if(!renderBounds.Contains(p))throw new Exception("Dolphin leaves rendering bounds");var points=world.Select(dolphin.transform.InverseTransformPoint).ToArray();if(first==null)first=points;for(int i=0;i<points.Length;i++)skinTravel=Mathf.Max(skinTravel,Vector3.Distance(first[i],points[i]));var envelope=dolphin.GetComponent<ReefAnimalClearance>().animatedBody;foreach(var p in points)if(!envelope.Contains(p))throw new Exception("Dolphin body motion leaves ground envelope: "+dolphin.name+" point="+p);
     float bodyAmplitude=dolphin.bodyFlexDegrees,headAmplitude=dolphin.headNodDegrees;dolphin.bodyFlexDegrees=dolphin.headNodDegrees=0;var sample=typeof(ReefImportedAnimation).GetMethod("SamplePose",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);sample.Invoke(driver,new object[]{0f});var neutral=OctopusRepairValidation.Points(dolphin.skin);dolphin.bodyFlexDegrees=bodyAmplitude;dolphin.headNodDegrees=headAmplitude;sample.Invoke(driver,new object[]{0f});var weights=dolphin.skin.sharedMesh.boneWeights;int bodyIndex=Array.IndexOf(bones,body),headIndex=Array.IndexOf(bones,head);for(int i=0;i<world.Length;i++){float delta=Vector3.Distance(world[i],neutral[i]);if(Influence(weights[i],bodyIndex)>.2f)bodySkin=Mathf.Max(bodySkin,delta);if(Influence(weights[i],headIndex)>.2f)headSkin=Mathf.Max(headSkin,delta);}
    }
    if(dolphin.podIndex==0&&!capturedUp&&driver.BodyFlexAngle>2){Capture(dolphin,"Upstroke");capturedUp=true;}if(dolphin.podIndex==0&&!capturedDown&&driver.BodyFlexAngle< -2){Capture(dolphin,"Downstroke");capturedDown=true;}
   }
   if(bodyRange<1.5f||headRange<.3f||bodySkin<.003f||headSkin<.001f)throw new Exception("Dolphin body/head skin motion is not visible: "+bodySkin+" / "+headSkin);
   var actor=dolphin.transform.localToWorldMatrix;float clock=driver.CycleTime;for(int i=0;i<72;i++)driver.StepPlayback(1f/72);if(actor!=dolphin.transform.localToWorldMatrix||Mathf.Abs(clock-driver.CycleTime)>.0001f||Mathf.Abs(driver.BodyFlexAngle)>.001f)throw new Exception("Dolphin stopped stroke/root changed");
   report.AppendLine($"PASS {dolphin.name}: torso excursion={bodyRange:F2}deg, head excursion={headRange:F2}deg, added torso skin motion={bodySkin:F3}m and head skin motion={headSkin:F3}m; bone lengths/scales, distance clock, stop and rendering/clearance bounds preserved.");
  }
  File.WriteAllText(Output+"Dolphins.txt",report.ToString());Debug.Log("DOLPHIN_BODY_HEAD_PASSED\n"+report);
 }
 static float Influence(BoneWeight w,int index)=>(w.boneIndex0==index?w.weight0:0)+(w.boneIndex1==index?w.weight1:0)+(w.boneIndex2==index?w.weight2:0)+(w.boneIndex3==index?w.weight3:0);
 static void Capture(DolphinSwimController dolphin,string phase){var camera=Camera.main;foreach(var r in dolphin.GetComponentsInChildren<Renderer>())r.gameObject.layer=31;camera.cullingMask=1<<31;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.025f,.09f,.14f);camera.nearClipPlane=.01f;camera.fieldOfView=45;camera.transform.position=dolphin.skin.bounds.center+dolphin.transform.right*3.2f+Vector3.up*.65f;camera.transform.LookAt(dolphin.skin.bounds.center);var optics=camera.GetComponent<ReefOptics>();if(optics)optics.enabled=false;RenderSettings.fog=false;ReefCorrectionAudit.Capture(camera,Output+"Dolphin"+phase+".png");}
 static void Moray(){
  EditorSceneManager.OpenScene(Scene);Physics.SyncTransforms();var eel=Object.FindFirstObjectByType<CurledMorayEncounter>();eel.Initialize();var bones=eel.skin.bones;var rest=bones.Select(b=>b.localRotation).ToArray();var positions=bones.Select(b=>b.localPosition).ToArray();var scales=bones.Select(b=>b.localScale).ToArray();var origin=eel.transform.position;float head=0,body=0,tail=0,drift=0;var spine=bones.Where(b=>b.name.StartsWith("Spine")&&int.TryParse(b.name.Substring(5),out _)).OrderBy(b=>int.Parse(b.name.Substring(5))).ToArray();
  for(int i=0;i<576;i++){
   eel.Step(1f/72);drift=Mathf.Max(drift,Vector3.Distance(origin,eel.transform.position));for(int j=0;j<bones.Length;j++){float angle=Quaternion.Angle(rest[j],bones[j].localRotation);if(bones[j].name=="Head")head=Mathf.Max(head,angle);if(bones[j].name.StartsWith("Spine"))body=Mathf.Max(body,angle);if(bones[j]==spine.Last())tail=Mathf.Max(tail,angle);if(Vector3.Distance(positions[j],bones[j].localPosition)>.00001f||Vector3.Distance(scales[j],bones[j].localScale)>.00001f)throw new Exception("Resting moray skeleton stretched");}
   if(Vector3.ProjectOnPlane(eel.transform.position-origin,Vector3.up).magnitude>.0001f||eel.State!=CurledMorayEncounter.Phase.Resting)throw new Exception("Idle moray left shelter");
  }
  if(body<1||tail<1||head<.6f||drift>.025f)throw new Exception("Resting moray motion missing or root drift excessive");eel.referenceMotion.Sample(0,0);var loop=bones.Select(b=>b.localRotation).ToArray();eel.referenceMotion.Sample(4,0);if(bones.Select((b,i)=>Quaternion.Angle(loop[i],b.localRotation)).Max()>.1f)throw new Exception("Moray idle loop has a seam");
  File.WriteAllText(Output+"Moray.txt",$"PASS: eight-second unattended idle: body={body:F2}deg tail={tail:F2}deg head={head:F2}deg root vertical adjustment={drift:F4}m; no horizontal drift, bone stretch or behaviour change; seamless four-second loop.\n");Debug.Log("MORAY_VISIBLE_IDLE_PASSED");
 }
}
}
