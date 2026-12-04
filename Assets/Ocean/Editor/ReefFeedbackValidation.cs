using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

namespace Underwater.Editor {
public static class ReefFeedbackValidation {
 const string Output="Renders/DolphinLodFollowup/";
 public static void Run(){Directory.CreateDirectory(Output);File.WriteAllText(Output+"DolphinContact.txt","");Contact(1f/72);Contact(1f/30);Coverage();Lods();ReefCollisionValidation.Run();AnimalHeadCollisionRepair.ValidateAll();Debug.Log("REEF_FEEDBACK_VALIDATED");}
 static void Contact(float dt){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");var diver=Object.FindFirstObjectByType<Diver>();Diver.Instance=diver;
  var head=diver.transform.Find("Head");typeof(Diver).GetProperty("Head").SetValue(diver,head);typeof(Diver).GetField("menu",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(diver,false);
  int cases=0;foreach(var dolphin in Object.FindObjectsByType<DolphinSwimController>(FindObjectsSortMode.None).OrderBy(d=>d.podIndex)){
   dolphin.Initialize();var actor=dolphin.transform;var contact=actor.GetComponent<AnimalHeadCollision>();contact.SetQueryActive(true);Physics.SyncTransforms();
   var points=OctopusRepairValidation.Points(dolphin.skin);var nose=points.Aggregate((a,b)=>Vector3.Dot(a,actor.forward)>Vector3.Dot(b,actor.forward)?a:b);
   head.position=nose+actor.forward*.15f;var fixedHead=head.position;var probeObject=new GameObject("Contact regression head probe");var probe=probeObject.AddComponent<SphereCollider>();probe.radius=AnimalHeadCollision.HeadRadius;probe.isTrigger=true;probeObject.layer=2;probeObject.transform.position=fixedHead;
   var contactForward=actor.forward;float contactTravel=0;float turn=0;for(int frame=0;frame<Mathf.CeilToInt(3/dt);frame++){
    var old=actor.position;var rotation=actor.rotation;dolphin.Step(dt,head.position);dolphin.suppliedSwim.StepPlayback(dt);Physics.SyncTransforms();contact.ResolveHeadContact(probe,head.position);Physics.SyncTransforms();
    contactTravel+=Vector3.Distance(old,actor.position);turn=Mathf.Max(turn,Quaternion.Angle(rotation,actor.rotation)/dt);if((actor.position-old).magnitude>dolphin.referenceSpeed*dt+.121f)throw new Exception("Contact caused a dolphin jump");if(head.position!=fixedHead)throw new Exception("Animal contact moved camera");
    var body=actor.GetComponent<ReefSphereBody>();foreach(var peer in dolphin.pod)if(peer&&peer!=dolphin){var other=peer.GetComponent<ReefSphereBody>();if(Vector3.Distance(body.WorldCenter,other.WorldCenter)<body.radius+other.radius)throw new Exception("Head avoidance intersects a pod member");}
   }
   float contactTurn=Vector3.Angle(contactForward,actor.forward);if(contactTurn<5||contactTravel<.15f)throw new Exception("Dolphin stays frozen against obstructing head: "+actor.name+" turn="+contactTurn+" travel="+contactTravel);
   head.position+=Vector3.up*20;float distance=0,maxStop=0,stopped=0;
   for(int frame=0;frame<Mathf.CeilToInt(5/dt);frame++){var before=actor.position;dolphin.Step(dt,head.position);dolphin.suppliedSwim.StepPlayback(dt);Physics.SyncTransforms();float moved=Vector3.Distance(before,actor.position);distance+=moved;stopped=moved<.0001f?stopped+dt:0;maxStop=Mathf.Max(maxStop,stopped);if(!actor.GetComponent<ReefSphereBody>().Clear(actor.position))throw new Exception("Dolphin left valid terrain clearance");}
   if(distance<dolphin.referenceSpeed*2||maxStop>1)throw new Exception("Dolphin remains stuck after contact: "+actor.name+" travel="+distance+" stop="+maxStop);
   if(turn>12)throw new Exception("Dolphin avoidance turned abruptly: "+turn);
   File.AppendAllText(Output+"DolphinContact.txt",$"PASS {actor.name} {1/dt:F0}Hz: three-second nose obstruction turn={contactTurn:F2}deg travel={contactTravel:F3}m; five-second release travel={distance:F3}m, max stop={maxStop:F3}s, max contact turn={turn:F2}deg/s; head unchanged.\n");Object.DestroyImmediate(probeObject);cases++;
  }
  Diver.Instance=null;Debug.Log("DOLPHIN_CONTACT_RECOVERY_PASSED cases="+cases+" hz="+1/dt);
 }
 static void Coverage(){
  EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Ocean/Editor/ReefCoverageValidation.shader");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Coverage validation shader failed");
  var camera=new GameObject("Coverage test camera").AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=1;camera.transform.position=new Vector3(0,0,-3);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;camera.allowHDR=false;camera.allowMSAA=true;
  var rt=new RenderTexture(64,64,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear){antiAliasing=4};camera.targetTexture=rt;var texture=new Texture2D(64,64,TextureFormat.RGB24,false,true);var previous=RenderTexture.active;
  var outgoing=GameObject.CreatePrimitive(PrimitiveType.Quad);var incoming=GameObject.CreatePrimitive(PrimitiveType.Quad);outgoing.transform.localScale=incoming.transform.localScale=Vector3.one*2;
  var a=new Material(shader);var b=new Material(shader);outgoing.GetComponent<Renderer>().sharedMaterial=a;incoming.GetComponent<Renderer>().sharedMaterial=b;
  float worst=0;for(int step=1;step<32;step++){float fade=step/32f;a.SetFloat("_Fade",fade);b.SetFloat("_Fade",-fade);camera.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,64,64),0,0);texture.Apply();for(int x=20;x<44;x++)for(int y=20;y<44;y++)worst=Mathf.Max(worst,1-texture.GetPixel(x,y).r);
   incoming.GetComponent<Renderer>().forceRenderingOff=true;camera.Render();texture.ReadPixels(new Rect(0,0,64,64),0,0);texture.Apply();float average=0;for(int x=20;x<44;x++)for(int y=20;y<44;y++)average+=texture.GetPixel(x,y).r/576;if(Mathf.Abs(average-fade)>.08f)throw new Exception("MSAA fade is not gradual: "+fade+" rendered="+average);incoming.GetComponent<Renderer>().forceRenderingOff=false;
  }
  if(worst>.02f)throw new Exception("LOD blend exposes uncovered MSAA samples: "+worst);
  var group=new GameObject("Native LOD coverage test").AddComponent<LODGroup>();outgoing.transform.SetParent(group.transform);incoming.transform.SetParent(group.transform);group.SetLODs(new[]{new LOD(.4f,new[]{outgoing.GetComponent<Renderer>()}){fadeTransitionWidth=.5f},new LOD(.01f,new[]{incoming.GetComponent<Renderer>()})});group.RecalculateBounds();group.fadeMode=LODFadeMode.CrossFade;group.animateCrossFading=false;a.SetFloat("_Native",1);b.SetFloat("_Native",1);bool intermediate=false;
  for(int step=0;step<24;step++){
   camera.orthographicSize=1+step*.15f;camera.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,64,64),0,0);texture.Apply();float together=0;for(int x=30;x<34;x++)for(int y=30;y<34;y++)together+=texture.GetPixel(x,y).r/16;if(together<.98f)throw new Exception("Native LOD blend exposes a gap: "+together);
   incoming.GetComponent<Renderer>().forceRenderingOff=true;camera.Render();texture.ReadPixels(new Rect(0,0,64,64),0,0);texture.Apply();float alone=0;for(int x=30;x<34;x++)for(int y=30;y<34;y++)alone+=texture.GetPixel(x,y).r/16;intermediate|=alone>.05f&&alone<.95f;incoming.GetComponent<Renderer>().forceRenderingOff=false;
  }
  if(!intermediate)throw new Exception("Native LOD selection never rendered intermediate coverage");File.WriteAllText(Output+"Coverage.txt","PASS: 31 complementary four-sample blend phases; outgoing coverage tracks its fade; 24 native LOD distances include intermediate blending with no dark gaps.\n");RenderTexture.active=previous;Object.DestroyImmediate(texture);Object.DestroyImmediate(a);Object.DestroyImmediate(b);rt.Release();Object.DestroyImmediate(rt);
  var reef=Resources.Load<Shader>("QuestReef");if(ShaderUtil.ShaderHasError(reef))throw new Exception("Quest reef shader errors");Debug.Log("REEF_MSAA_COVERAGE_PASSED");
 }
 static void Lods(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");ReefStableLod.RefreshFadePreference();if(!ReefStableLod.CrossFadeEnabled)throw new Exception("Smooth LOD blend not enabled");int groups=0;
  foreach(var group in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(ReefStableLod.IsVegetation)){ReefStableLod.ConfigureCoral(group);var lods=group.GetLODs();if(ReefStableLod.IsGrass(group)){if(group.fadeMode!=LODFadeMode.None||lods.Any(l=>l.fadeTransitionWidth!=0))throw new Exception("Grass still has noisy screen-door fading");}else foreach(var lod in lods)if(lod.fadeTransitionWidth<=0)throw new Exception("Missing coral LOD blend band");groups++;}
  File.WriteAllText(Output+"Lods.txt","PASS: "+groups+" vegetation groups; coral keeps native spatial blends, grass uses opaque geometry without screen-door fading.\n");
 }
}
}
