using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
namespace Underwater.Editor {
public static class HandGrabInspection {
 const string Output="Renders/HandGrabInspection/";
 public static void Run(){Inspect(false);}
 public static void Probe(){Inspect(true);}
 static void Inspect(bool probe){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");Directory.CreateDirectory(Output);
  var sources=Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None).Where(f=>f.grabbable&&!f.danger&&!f.observationOnly).GroupBy(f=>f.kind).Select(g=>g.First()).OrderBy(f=>f.kind).ToArray();
  var report=new StringBuilder();int cases=0,crossings=0,interiors=0;float worstTip=0,worstGap=0;
  var camera=new GameObject("Hand grip inspection camera").AddComponent<Camera>();camera.enabled=false;camera.cullingMask=1<<31;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.035f,.045f,.055f);camera.nearClipPlane=.005f;camera.farClipPlane=5;camera.fieldOfView=48;
  RenderSettings.fog=false;RenderSettings.ambientLight=new Color(.6f,.6f,.6f);Shader.SetGlobalFloat("_ReefLight",1);
  foreach(var source in sources){
   if(probe&&source.kind!="Blue tang"&&source.kind!="Yellow tang"&&source.kind!="Copperband butterflyfish")continue;
   SmallFishSnapRepair.Geometry(source,out var fishVertices,out var fishTriangles);
   foreach(bool left in new[]{true,false})foreach(var snap in FishGrabSnaps.Find(source.kind).points){
    if(probe&&!(source.kind=="Blue tang"&&snap.name=="Left flank"||source.kind=="Yellow tang"&&snap.name==(left?"Belly":"Upper body")||source.kind=="Copperband butterflyfish"&&snap.name==(left?"Upper body":"Belly")))continue;
    var rig=new GameObject("Grab pose inspection");rig.transform.position=new Vector3(900,2,0);var glove=ScubaGlove.Create(rig.transform,left);
    var fish=Object.Instantiate(source.gameObject,rig.transform.position,Quaternion.identity).GetComponent<SeaLife>();var guard=fish.GetComponent<ReefAnimalClearance>();if(guard)Object.DestroyImmediate(guard);
    foreach(var t in rig.GetComponentsInChildren<Transform>())t.gameObject.layer=31;foreach(var t in fish.GetComponentsInChildren<Transform>())t.gameObject.layer=31;
    try{
     var desired=fish.transform.rotation*Quaternion.LookRotation(Vector3.forward,-snap.normal);glove.transform.rotation=desired*Quaternion.Inverse(glove.GripAnchor.rotation)*glove.transform.rotation;
     glove.transform.position+=fish.transform.TransformPoint(snap.position)-glove.GripAnchor.position;fish.Grab(glove.GripAnchor);
     var labels=Resources.Load<TextAsset>(left?"GloveLeftContact":"GloveRightContact").bytes;int handCount=BitConverter.ToInt32(labels,0);
     var skin=glove.GetComponentInChildren<SkinnedMeshRenderer>();var rest=skin.sharedMesh.vertices;int tip=0;for(int v=1;v<handCount;v++)if(rest[v].z>rest[tip].z)tip=v;
     for(int frame=0;frame<48;frame++){fish.StepHeld(1f/72,Time.time+frame/72f);glove.Animate(.35f,.9f,1f/72,fish);glove.ResolveContact();}
     ContactFitValidation.AssertIntact(glove);
     var baked=new Mesh();skin.BakeMesh(baked);var posed=baked.vertices;int pass=0,inside=0;var insideDigits=new int[6];float depth=0;
     for(int v=0;v<handCount;v++)if(labels[v+4]>0){
      var start=fish.transform.InverseTransformPoint(skin.transform.TransformPoint(rest[v]));var end=fish.transform.InverseTransformPoint(skin.transform.TransformPoint(posed[v]));var delta=end-start;
      if(Inside(end,fish.transform,fishVertices,fishTriangles,out float d)){inside++;insideDigits[labels[v+4]]++;depth=Mathf.Max(depth,d);}
      if(delta.sqrMagnitude<1e-10f)continue;
      if(SmallFishSnapRepair.Hit(start,delta,fishVertices,fishTriangles,out var hit)){
       float travelled=fish.transform.TransformVector(delta).magnitude,first=fish.transform.TransformVector(hit-start).magnitude;
       if(first+.00075f<travelled)pass++;
      }
     }
     float tipError=Vector3.Distance(glove.FingertipPosition,skin.transform.TransformPoint(posed[tip]));worstTip=Mathf.Max(worstTip,tipError);if(tipError>.0001f)throw new Exception("Tracked fingertip differs from rendered fingertip: "+source.kind);
     var previous=posed.Select(v=>fish.transform.InverseTransformPoint(skin.transform.TransformPoint(v))).ToArray();
     var handBounds=new Bounds(skin.transform.TransformPoint(posed[0]),Vector3.zero);foreach(var vertex in posed)handBounds.Encapsulate(skin.transform.TransformPoint(vertex));
     Object.DestroyImmediate(baked);
     float gap=Vector3.Distance(fish.HeldContactPosition,glove.GripAnchor.position);worstGap=Mathf.Max(gap,worstGap);if(gap>.003f)throw new Exception("Grip lost palm contact");
     string key=source.kind.Replace(' ','_')+"_"+(left?"L":"R")+"_"+snap.name.Replace(' ','_');
     var centre=(skin.bounds.center+fish.transform.TransformPoint(fish.GetComponent<FishTouchBody>().GripCenter))*.5f;
     var combined=handBounds;foreach(var vertex in fishVertices)combined.Encapsulate(fish.transform.TransformPoint(vertex));centre=combined.center;
     float distance=combined.extents.magnitude/Mathf.Sin(camera.fieldOfView*.5f*Mathf.Deg2Rad)*1.12f;
     for(int angle=0;angle<2;angle++){var view=glove.GripAnchor.up*(angle==0?.23f:-.23f)+glove.GripAnchor.right*.24f-glove.GripAnchor.forward*.19f;camera.transform.position=centre+view.normalized*distance;camera.transform.LookAt(centre,glove.GripAnchor.forward);ReefCorrectionAudit.Capture(camera,Output+key+"_"+angle+".png");}
     interiors+=inside;report.AppendLine($"{source.kind} left={left} snap={snap.name} restToPoseCrossings={pass} insideFingerVertices={inside} insideDigits={string.Join(",",insideDigits)} maxInsideDepth={depth:F6} palmGap={gap:F6} tipError={tipError:F6}");
     for(int frame=0;frame<24;frame++){
      glove.transform.position+=Vector3.forward*.002f;glove.transform.rotation=Quaternion.AngleAxis(2,Vector3.up)*glove.transform.rotation;fish.StepHeld(1f/72,Time.time+(48+frame)/72f);glove.Animate(.35f,.9f,1f/72,fish);glove.ResolveContact();ContactFitValidation.AssertIntact(glove);
      if(frame==5||frame==15||frame==23){int moving=Crossings(fish,skin,previous,labels,fishVertices,fishTriangles,out previous,out int movingInside);crossings+=moving;interiors+=movingInside;report.AppendLine($"  movingFrame={frame} crossingVertices={moving} insideFingerVertices={movingInside}");}
      else {var current=new Mesh();skin.BakeMesh(current);previous=current.vertices.Select(v=>fish.transform.InverseTransformPoint(skin.transform.TransformPoint(v))).ToArray();Object.DestroyImmediate(current);}
     }
     fish.Release();for(int frame=0;frame<36;frame++){glove.Animate(0,0,1f/72);glove.ResolveContact();}ContactFitValidation.AssertIntact(glove);cases++;
    }finally{Object.DestroyImmediate(fish.gameObject);Object.DestroyImmediate(rig);}
   }
  }
  Object.DestroyImmediate(camera.gameObject);report.AppendLine($"cases={cases} crossings={crossings} interiors={interiors} worstTipError={worstTip} worstPalmGap={worstGap}");File.WriteAllText(Output+"Inspection.txt",report.ToString());
  if(crossings>0||interiors>0)throw new Exception("Finger intersection: crossings="+crossings+" interior="+interiors);
  Debug.Log("HAND_GRAB_INSPECTION_PASSED cases="+cases+" meshCrossings=0");
 }
 static bool Inside(Vector3 point,Transform fish,Vector3[] vertices,int[] triangles,out float depth){
  depth=float.PositiveInfinity;foreach(var direction in new[]{new Vector3(1,.271f,.139f).normalized,new Vector3(-.173f,1,.347f).normalized,new Vector3(.239f,-.311f,1).normalized}){if(!InsideRay(point,direction,fish,vertices,triangles,out float d))return false;depth=Mathf.Min(depth,d);}return true;
 }
 static bool InsideRay(Vector3 point,Vector3 direction,Transform fish,Vector3[] vertices,int[] triangles,out float depth){float closest=float.PositiveInfinity;float facing=0;
  for(int i=0;i<triangles.Length;i+=3){var a=vertices[triangles[i]];var e1=vertices[triangles[i+1]]-a;var e2=vertices[triangles[i+2]]-a;var h=Vector3.Cross(direction,e2);float det=Vector3.Dot(e1,h);if(Mathf.Abs(det)<1e-10f)continue;float inverse=1/det;var offset=point-a;float u=Vector3.Dot(offset,h)*inverse;if(u<0||u>1)continue;var q=Vector3.Cross(offset,e1);float v=Vector3.Dot(direction,q)*inverse;if(v<0||u+v>1)continue;float t=Vector3.Dot(e2,q)*inverse;if(t>0&&t<closest){closest=t;facing=Vector3.Dot(Vector3.Cross(e1,e2),direction);}}
  depth=fish.TransformVector(direction*closest).magnitude;return facing>0&&depth>.00075f;
 }
 static int Crossings(SeaLife fish,SkinnedMeshRenderer skin,Vector3[] previous,byte[] labels,Vector3[] vertices,int[] triangles,out Vector3[] current,out int inside){
  var baked=new Mesh();skin.BakeMesh(baked);var posed=baked.vertices;current=posed.Select(v=>fish.transform.InverseTransformPoint(skin.transform.TransformPoint(v))).ToArray();int count=0;inside=0;
  for(int v=0;v<BitConverter.ToInt32(labels,0);v++)if(labels[v+4]>0){var from=previous[v];var to=current[v];if(Inside(to,fish.transform,vertices,triangles,out _))inside++;var delta=to-from;if(delta.sqrMagnitude<1e-10f)continue;if(SmallFishSnapRepair.Hit(from,delta,vertices,triangles,out var hit)&&fish.transform.TransformVector(hit-from).magnitude+.00075f<fish.transform.TransformVector(delta).magnitude&&!Inside(from,fish.transform,vertices,triangles,out _))count++;}
  Object.DestroyImmediate(baked);return count;
 }
}
}
