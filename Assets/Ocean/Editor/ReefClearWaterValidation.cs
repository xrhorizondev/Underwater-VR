using System;
using System.IO;
using UnityEngine;
namespace Underwater.Editor {
public static class ReefClearWaterValidation {
 public static void Run(){
  ReefDepthStabilityValidation.Run();
  var atmosphere=UnityEngine.Object.FindFirstObjectByType<ReefAtmosphere>();var water=atmosphere.GetComponent<ReefUrpWater>();var camera=Camera.main;
  camera.cullingMask=1<<31;var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);quad.layer=31;quad.transform.localScale=Vector3.one*4;UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
  var material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));material.SetColor("_BaseColor",Color.white);material.SetFloat("_Cull",0);quad.GetComponent<Renderer>().sharedMaterial=material;
  float clear=atmosphere.fogClearFraction,strength=atmosphere.depthShadingStrength,minGain=100;var rows=new System.Collections.Generic.List<string>{"depth,distance,old_gray,new_gray,clear_start,opaque_end"};
  foreach(float depth in new[]{15f,55f,75f})foreach(float distance in new[]{1f,15f}){
   camera.transform.SetPositionAndRotation(new Vector3(0,8-depth,0),Quaternion.identity);quad.transform.position=camera.transform.position+Vector3.forward*distance;
   atmosphere.fogClearFraction=.18f;atmosphere.depthShadingStrength=1;atmosphere.Apply(camera);water.Apply(12);float old=ReefDepthStabilityValidation.Capture(camera,"ClarityBefore"+depth+"_"+distance,quad.transform.position).grayscale;
   atmosphere.fogClearFraction=clear;atmosphere.depthShadingStrength=strength;atmosphere.Apply(camera);water.Apply(12);float current=ReefDepthStabilityValidation.Capture(camera,"ClarityAfter"+depth+"_"+distance,quad.transform.position).grayscale;
   if(current<old-.005f||depth>=55&&current<old*1.45f)throw new Exception("Insufficient clearer-water improvement at "+depth+"m / "+distance+"m: "+old+" -> "+current);
   minGain=Mathf.Min(minGain,current/Mathf.Max(.001f,old));rows.Add($"{depth},{distance},{old},{current},{RenderSettings.fogStartDistance},{RenderSettings.fogEndDistance}");
  }
  UnityEngine.Object.DestroyImmediate(quad);UnityEngine.Object.DestroyImmediate(material);File.WriteAllLines("Renders/DepthStability/Clarity.csv",rows);
  camera.cullingMask=-1;foreach(int zone in new[]{0,2,4}){var centre=OceanWorld.Centers[zone];camera.transform.position=centre+new Vector3(0,2,-5);camera.transform.LookAt(centre+new Vector3(0,1,12));atmosphere.Apply(camera);water.Apply(12);ReefDepthStabilityValidation.Capture(camera,"ClearHabitat"+zone,centre+Vector3.forward*12);}
  Debug.Log("CLEAR_WATER PASSED: six before/after rendered samples; deep visibility gain >=45%; min gain="+minGain+"; depth/head-turn/surface regressions passed");
 }
}
}
