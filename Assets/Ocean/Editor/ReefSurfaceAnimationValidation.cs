using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Underwater.Editor {
public static class ReefSurfaceAnimationValidation {
 const string Output="Renders/SurfaceAnimation/";
 public static void Run(){
  ReefDepthStabilityValidation.Run();
  Directory.CreateDirectory(Output);var camera=Camera.main;var atmosphere=UnityEngine.Object.FindFirstObjectByType<ReefAtmosphere>();var water=atmosphere.GetComponent<ReefUrpWater>();
  camera.cullingMask=1;camera.aspect=16f/9;camera.transform.SetPositionAndRotation(new Vector3(0,5,0),Quaternion.Euler(-85,0,0));atmosphere.Apply(camera);
  var plane=GameObject.Find("Sea surface plane | fixed Y=8");Vector3 position=plane.transform.position;
  if(plane.GetComponent<Renderer>().sharedMaterial.shader.name!="Underwater/Animated Sea Surface")throw new Exception("Animated surface shader is not assigned");
  Color32[] first=null,last=null;
  for(int i=0;i<32;i++){
   water.Apply(i*.2f);var pixels=Capture(camera,"Frame"+i.ToString("00"));if(i==0)first=pixels;last=pixels;
  }
  float movement=Difference(first,last);water.Apply(0);float repeat=Difference(first,Capture(camera,"Repeat"));
  if(movement<.005f||repeat>1/255f||plane.transform.position!=position)throw new Exception("Surface motion/repeat/anchor failed: "+movement+" / "+repeat);
  CheckTurns(camera,water,new Vector3(0,8,.8f),new[]{new Vector3(-85,0,0),new Vector3(-65,0,0),new Vector3(-85,25,0),new Vector3(-85,-25,0)},"SurfaceHead");
  ValidateCaustics(camera,atmosphere,water);
  File.WriteAllText(Output+"Validation.json","{\"passed\":true,\"frames\":32,\"seconds\":6.2,\"motionDifference\":"+movement.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"repeatDifference\":"+repeat.ToString(System.Globalization.CultureInfo.InvariantCulture)+"}");
  Debug.Log("SURFACE_ANIMATION PASSED: 32 time samples, motion="+movement+", repeat="+repeat+"; surface fixed in world space; depth/head-turn regression passed");
 }
 static void ValidateCaustics(Camera camera,ReefAtmosphere atmosphere,ReefUrpWater water){
  var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);quad.layer=31;quad.transform.localScale=Vector3.one*12;quad.transform.rotation=Quaternion.Euler(90,0,0);UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
  var material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));material.SetColor("_BaseColor",new Color(.4f,.4f,.4f));material.SetFloat("_Cull",0);quad.GetComponent<Renderer>().sharedMaterial=material;camera.cullingMask=1<<31;
  float Motion(float depth,string prefix){
   quad.transform.position=new Vector3(0,8-depth,0);camera.transform.SetPositionAndRotation(quad.transform.position+Vector3.up*3,Quaternion.Euler(85,0,0));atmosphere.Apply(camera);
   water.Apply(0);var a=Capture(camera,prefix+"0");water.Apply(6);return Difference(a,Capture(camera,prefix+"6"));
  }
  float shallow=Motion(9,"SandShallow"),deep=Motion(60,"SandDeep");
  if(shallow<.001f||deep>1/255f)throw new Exception("Shallow caustics must move and fade at depth: "+shallow+" / "+deep);
  quad.transform.position=new Vector3(0,-1,0);camera.transform.position=new Vector3(0,2,0);atmosphere.Apply(camera);
  CheckTurns(camera,water,quad.transform.position,new[]{new Vector3(85,0,0),new Vector3(65,0,0),new Vector3(85,25,0),new Vector3(85,-25,0)},"SandHead");
  Debug.Log("SAND_CAUSTICS PASSED: shallow motion="+shallow+"; deep motion="+deep+"; depth attenuation retained");
  UnityEngine.Object.DestroyImmediate(quad);UnityEngine.Object.DestroyImmediate(material);
 }
 static void CheckTurns(Camera camera,ReefUrpWater water,Vector3 point,Vector3[] rotations,string prefix){
  Color reference=default;float worst=0;
  for(int i=0;i<rotations.Length;i++){
   camera.transform.rotation=Quaternion.Euler(rotations[i]);water.Apply(3);var pixels=Capture(camera,prefix+i);var uv=camera.WorldToViewportPoint(point);
   if(uv.x<0||uv.x>1||uv.y<0||uv.y>1)throw new Exception("Animation head-turn fixture outside view");
   float px=uv.x*640-.5f,py=uv.y*360-.5f;int x=Mathf.FloorToInt(px),y=Mathf.FloorToInt(py);
   Color At(int sx,int sy)=>pixels[Mathf.Clamp(sy,0,359)*640+Mathf.Clamp(sx,0,639)];
   Color sample=Color.Lerp(Color.Lerp(At(x,y),At(x+1,y),px-x),Color.Lerp(At(x,y+1),At(x+1,y+1),px-x),py-y);
   if(i==0)reference=sample;else worst=Mathf.Max(worst,Mathf.Max(Mathf.Abs(reference.r-sample.r),Mathf.Max(Mathf.Abs(reference.g-sample.g),Mathf.Abs(reference.b-sample.b))));
  }
  if(worst>3/255f)throw new Exception(prefix+" animation moves with head: "+worst);
  Debug.Log("ANIMATION_HEAD_ANCHOR PASSED: "+prefix+" max error="+worst);
 }
 static float Difference(Color32[] a,Color32[] b){double sum=0;for(int i=0;i<a.Length;i++)sum+=Math.Abs(a[i].r-b[i].r)+Math.Abs(a[i].g-b[i].g)+Math.Abs(a[i].b-b[i].b);return(float)(sum/(a.Length*3*255));}
 static Color32[] Capture(Camera camera,string name){
  var target=new RenderTexture(640,360,24);RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
  var before=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(640,360,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,640,360),0,0);image.Apply();
  File.WriteAllBytes(Output+name+".png",image.EncodeToPNG());var pixels=image.GetPixels32();RenderTexture.active=before;UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(target);return pixels;
 }
}
}
