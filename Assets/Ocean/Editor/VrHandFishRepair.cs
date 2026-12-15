using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
namespace Underwater.Editor {
public static class VrHandFishRepair {
 const string Output="Renders/HandFishOctopus/";
 public static void All(){Apply();ContactFitValidation.ValidateHands();OctopusCrawlIntegration.Validate();VrMeshIntegrityReview.Inventory();ValidateOptimized();Debug.Log("VR_HAND_FISH_OCTOPUS_VALIDATED");}
 public static void OptimizeOnly(){VrMeshIntegrityReview.Inventory();ValidateOptimized();}
 static void ValidateOptimized(){
  int jelly=0,grass=0;foreach(var detail in Object.FindObjectsByType<ReefFishDetail>(FindObjectsSortMode.None))if(detail.GetComponent<SkinnedMeshRenderer>()){
   var skin=detail.GetComponent<SkinnedMeshRenderer>();if(detail.distant.triangles.Length>=detail.full.triangles.Length*.6f||detail.distant.bindposes.Length!=detail.full.bindposes.Length||detail.distant.blendShapeCount!=detail.full.blendShapeCount||detail.distant.colors.Length!=detail.distant.vertexCount)throw new Exception("Invalid distant jelly geometry");detail.Select(detail.transform.position);if(skin.sharedMesh!=detail.full)throw new Exception("Close jelly detail lost");detail.Select(detail.transform.position+Vector3.forward*100);if(skin.sharedMesh!=detail.distant)throw new Exception("Distant jelly detail not selected");jelly++;
  }
  foreach(var group in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(g=>g.name=="Seagrass cell")){
   var lods=group.GetLODs();var near=lods[0].renderers[0].GetComponent<MeshFilter>().sharedMesh;var far=lods[2].renderers[0].GetComponent<MeshFilter>().sharedMesh;if(far.triangles.Length*4!=near.triangles.Length||near.uv.Length!=near.vertexCount||lods[0].renderers[0].sharedMaterial.shader.name!="Underwater/Seagrass"||group.fadeMode!=LODFadeMode.None)throw new Exception("Opaque grass blade geometry/material invalid");grass++;
  }
  if(jelly==0||grass==0)throw new Exception("Missing far-geometry optimization");File.WriteAllText(Output+"Optimization.txt","PASS: "+jelly+" skinned jelly detail components retain bones, morphs and tissue colors; full close geometry restored. "+grass+" opaque grass cells retain all near blades with fourfold distant triangle reduction; no thin-blade coverage pattern.\n");
 }
 public static void Apply(){
  var path="Assets/UnderwaterArt/Textures/DiveGlovePrint.png";var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.mipmapEnabled=true;importer.wrapMode=TextureWrapMode.Repeat;importer.filterMode=FilterMode.Trilinear;importer.anisoLevel=4;importer.maxTextureSize=16384;importer.SaveAndReimport();
  AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);if(!texture)throw new Exception("Glove print texture did not import");var material=Resources.Load<Material>("TropicalDiveGlove");material.SetTexture("_PrintTex",texture);EditorUtility.SetDirty(material);AssetDatabase.SaveAssets();if(!material.GetTexture("_PrintTex"))throw new Exception("Glove print material lost its texture");
  VrMeshIntegrityReview.Verify();SmallFish();Debug.Log("HAND_FISH_REPAIR_VALIDATED");
 }
 public static void SmallFish(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");var source=Object.FindObjectsByType<FishAgent>(FindObjectsSortMode.None).First(f=>f.bodyLength<=.8f);var fish=Object.Instantiate(source.gameObject,new Vector3(900,2,0),Quaternion.identity).GetComponent<FishAgent>();var ground=fish.GetComponent<ReefAnimalClearance>();if(ground)Object.DestroyImmediate(ground);fish.Initialize(2);
  var large=GameObject.CreatePrimitive(PrimitiveType.Cube);large.name="Large animal collision regression";large.layer=9;large.transform.position=new Vector3(900,2,8);var largeContact=large.AddComponent<AnimalHeadCollision>();largeContact.surfaces=new[]{large.GetComponent<Collider>()};largeContact.queryBounds=new Bounds(Vector3.zero,Vector3.one);
  var rig=new GameObject("Small fish crossing regression");var diver=rig.AddComponent<Diver>();Diver.Instance=diver;var head=new GameObject("Head").transform;head.SetParent(rig.transform);head.position=new Vector3(900,2,1.4f);typeof(Diver).GetProperty("Head").SetValue(diver,head);typeof(Diver).GetField("menu",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(diver,false);var guard=head.gameObject.AddComponent<ReefHeadClearance>();guard.Initialize();
  float lateral=0,travel=0,stalled=0,worstStop=0;var initial=fish.transform.position;for(int i=0;i<240;i++){
   var motion=Vector3.back*1.4f/60;var permitted=guard.LimitTrackedTravel(head.position,motion);if((permitted-motion).sqrMagnitude>.00000001f)throw new Exception("Small fish blocks the rig");head.position+=motion;
   var before=fish.transform.position;fish.Step(1f/60,i/60f,Vector3.forward);Physics.SyncTransforms();float moved=Vector3.Distance(before,fish.transform.position);travel+=moved;stalled=moved<.0001f?stalled+1f/60:0;worstStop=Mathf.Max(stalled,worstStop);lateral=Mathf.Max(lateral,Mathf.Abs(fish.transform.position.x-initial.x));
  }
  if(lateral<.15f||worstStop>.3f||travel<.3f)throw new Exception("Small fish did not bypass player: lateral="+lateral+" stop="+worstStop+" travel="+travel);
  float stop=guard.LimitTravel(new Vector3(900,2,6),Vector3.forward*4).magnitude;if(stop<1.3f||stop>1.5f||guard.CanOccupy(large.transform.position)||!guard.CanOccupy(fish.transform.position))throw new Exception("Small/large animal collision distinction failed");
  Directory.CreateDirectory(Output);File.WriteAllText(Output+"SmallFish.txt",$"PASS: player crossed school-fish path at full 1.4m/s; fish side displacement={lateral:F3}m, travel={travel:F3}m, longest stop={worstStop:F3}s. Large-animal surface still blocks head and teleport.\n");Object.DestroyImmediate(fish.gameObject);Object.DestroyImmediate(large);Object.DestroyImmediate(rig);Diver.Instance=null;Debug.Log("SMALL_FISH_BYPASS_PASSED");
 }
}
}
