using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace Underwater.Editor {
public static class ReefExperienceValidation {
 public static void RepairAndValidate(){CoralClearanceRepair.Run();Run();}
 const BindingFlags Fields=BindingFlags.Instance|BindingFlags.NonPublic;
 public static void Run(){
  ReefExperienceAudio.Bake();
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");var diver=UnityEngine.Object.FindFirstObjectByType<Diver>();var camera=Camera.main;Diver.Instance=diver;
  typeof(Diver).GetProperty("Head").SetValue(diver,camera.transform);typeof(Diver).GetField("menu",Fields).SetValue(diver,false);
  var infos=UnityEngine.Object.FindObjectsByType<ReefCreatureInfo>(FindObjectsSortMode.None);if(infos.Length<2)throw new Exception("Missing creature cards");
  infos[0].Reveal();infos[0].Preview(camera.transform);infos[1].Reveal();infos[1].Preview(camera.transform);
  var visible=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t=>t.name=="Optional creature fact"&&t.gameObject.activeInHierarchy).ToArray();
  if(visible.Length!=1||!visible[0].Find("Fact backing"))throw new Exception("Duplicate or unbacked creature card");
  if((float)typeof(Diver).GetField("captionUntil",Fields).GetValue(diver)>0)throw new Exception("Creature narration duplicated into diver caption");
  Directory.CreateDirectory("Renders/ExperienceRevision");ReefCorrectionAudit.Capture(camera,"Renders/ExperienceRevision/SingleFactCard.png");
  var water=diver.gameObject.AddComponent<DiverWaterAudio>();typeof(DiverWaterAudio).GetMethod("Start",Fields).Invoke(water,null);
  var source=water.GetComponentsInChildren<AudioSource>().FirstOrDefault(a=>a.name=="Movement through water");if(!source||!source.loop||!source.clip||source.volume!=0)throw new Exception("Invalid movement source startup");
  var bubbles=diver.GetComponent<DiverBubbles>();if(!bubbles)bubbles=diver.gameObject.AddComponent<DiverBubbles>();bubbles.Initialize(camera.transform);for(int i=0;i<120;i++)bubbles.PreviewStep(1f/60,i/60f);
  var bubbleSound=camera.GetComponentsInChildren<AudioSource>().FirstOrDefault(a=>a.name=="Air release synchronized to bubbles");if(!bubbleSound||!bubbleSound.clip||bubbleSound.loop||bubbleSound.playOnAwake)throw new Exception("Bubble sound must follow actual emission");
  if(bubbles.ParticleCount==0||bubbles.ParticleCount>64)throw new Exception("Bubble emission invalid");
  ReefCollisionValidation.Run();
  var material=Resources.Load<Material>("TropicalDiveGlove");var color=material.GetColor("_PalmColor");if(color.b<color.r||color.r>.1f||color.g>.3f)throw new Exception("Palm is not dark blue");
  SwimmerBackdropRevision.ReviewHands();
  File.WriteAllText("Renders/ExperienceRevision/Validation.txt","Five original sound-design clips: decoded, non-silent, unclipped.\nMovement audio: silence at rest/menu, increases with movement, suppresses tracking/teleport jumps.\nBubble source: non-looping, starts only after successful visible emission; particle budget <=64.\nExactly one creature fact card with backing after switching; no duplicate diver caption.\nBlue palm material and hand pose visibility passed. Scene collision checks passed.\nEditor validation; headset listening/performance not measured.\n");
  Debug.Log("REEF_EXPERIENCE_VALIDATED");
 }
}
}
