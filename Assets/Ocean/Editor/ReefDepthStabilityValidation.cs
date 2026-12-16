using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Underwater.Editor {
public static class ReefDepthStabilityValidation {
 const string Output="Renders/DepthStability/";
 public static void Run(){
  ReefUrpWaterRepair.Run();
  var atmosphere=UnityEngine.Object.FindFirstObjectByType<ReefAtmosphere>();var water=atmosphere.GetComponent<ReefUrpWater>();var camera=Camera.main;
  Directory.CreateDirectory(Output);camera.cullingMask=1<<31;camera.aspect=960f/540;
  var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);quad.layer=31;quad.transform.localScale=Vector3.one*4;
  UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
  var material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));material.SetColor("_BaseColor",Color.white);material.SetFloat("_Cull",0);quad.GetComponent<Renderer>().sharedMaterial=material;
  float maxError=0;
  foreach(float depth in new[]{15f,55f,75f}){
   camera.transform.SetPositionAndRotation(new Vector3(0,8-depth,0),Quaternion.identity);quad.transform.position=camera.transform.position+Vector3.forward*15;
   atmosphere.Apply(camera);water.Apply(12);Color reference=Capture(camera,"Depth"+depth+"Reference",quad.transform.position);
   foreach(var turn in new[]{new Vector3(0,-25,0),new Vector3(0,25,0),new Vector3(-20,0,0),new Vector3(20,0,0)}){
    camera.transform.rotation=Quaternion.Euler(turn);atmosphere.Apply(camera);water.Apply(12);
    Color sample=Capture(camera,"Depth"+depth+"Turn"+turn.x+"_"+turn.y,quad.transform.position);
    float error=Mathf.Max(Mathf.Abs(reference.r-sample.r),Mathf.Max(Mathf.Abs(reference.g-sample.g),Mathf.Abs(reference.b-sample.b)));
    maxError=Mathf.Max(maxError,error);
    if(error>3/255f)throw new Exception("Head-turn colour drift at depth "+depth+": "+error);
   }
  }
  float Nearby(float depth){
   camera.transform.SetPositionAndRotation(new Vector3(0,8-depth,0),Quaternion.identity);quad.transform.position=camera.transform.position+Vector3.forward;
   atmosphere.Apply(camera);water.Apply(12);return Capture(camera,"Nearby"+depth,quad.transform.position).grayscale;
  }
  float shallow=Nearby(7),deep=Nearby(75);
  if(deep>=shallow*.85f||deep<shallow*.35f)throw new Exception("Nearby deep surfaces must darken without becoming black: "+shallow+" / "+deep);
  UnityEngine.Object.DestroyImmediate(quad);UnityEngine.Object.DestroyImmediate(material);
  var plane=GameObject.Find("Sea surface plane | fixed Y=8");
  if(!plane||plane.GetComponent<Collider>()||plane.GetComponent<Renderer>().shadowCastingMode!=ShadowCastingMode.Off)throw new Exception("Missing collider-free sea plane");
  var bounds=plane.GetComponent<Renderer>().bounds;
  if(Mathf.Abs(bounds.center.y-8)>.001f||bounds.min.x> -45||bounds.max.x<45||bounds.min.z> -20||bounds.max.z<260)throw new Exception("Surface plane does not cover reef at Y=8");
  var planePosition=plane.transform.position;
  camera.cullingMask=1;camera.transform.SetPositionAndRotation(new Vector3(0,5,0),Quaternion.Euler(-85,0,0));atmosphere.Apply(camera);water.Apply(12);
  Color surface=Capture(camera,"SeaSurface",new Vector3(0,8,.25f));
  camera.transform.rotation=Quaternion.Euler(-60,30,0);atmosphere.Apply(camera);water.Apply(12);
  if(plane.transform.position!=planePosition||surface.b<.3f||surface.g<.3f)throw new Exception("Sea plane moved with camera or is not visible");
  File.WriteAllText(Output+"Validation.json","{\"passed\":true,\"rotationMaxError\":"+maxError.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"nearShallow\":"+shallow.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"nearDeep\":"+deep.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"surfaceY\":8}");
  Debug.Log("DEPTH_STABILITY PASSED: 12 head turns at three depths; max error="+maxError+"; nearby shallow/deep="+shallow+"/"+deep+"; fixed visible Y=8 sea plane without collider");
 }
 internal static Color Capture(Camera camera,string name,Vector3 point){
  var target=new RenderTexture(960,540,24);RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
  var previous=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(960,540,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,960,540),0,0);image.Apply();
  var uv=camera.WorldToViewportPoint(point);if(uv.z<=0||uv.x<0||uv.x>1||uv.y<0||uv.y>1)throw new Exception("Fixture point outside view");
  Color result=image.GetPixel(Mathf.Clamp(Mathf.FloorToInt(uv.x*960),0,959),Mathf.Clamp(Mathf.FloorToInt(uv.y*540),0,539));
  File.WriteAllBytes(Output+name+".png",image.EncodeToPNG());RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(target);return result;
 }
}
}
