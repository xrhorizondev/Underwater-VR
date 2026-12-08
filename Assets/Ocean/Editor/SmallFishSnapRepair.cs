using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
public static class SmallFishSnapRepair {
 const string Scene="Assets/Scenes/Underwater_Realistic.unity",Output="Renders/SmallFishSnaps/";
 internal static bool Hit(Vector3 origin,Vector3 direction,Vector3[] vertices,int[] triangles,out Vector3 point){
  float closest=float.PositiveInfinity;point=default;
  for(int i=0;i<triangles.Length;i+=3){var a=vertices[triangles[i]];var e1=vertices[triangles[i+1]]-a;var e2=vertices[triangles[i+2]]-a;var h=Vector3.Cross(direction,e2);float det=Vector3.Dot(e1,h);if(Mathf.Abs(det)<1e-9f)continue;float inv=1/det;var s=origin-a;float u=inv*Vector3.Dot(s,h);if(u<0||u>1)continue;var q=Vector3.Cross(s,e1);float v=inv*Vector3.Dot(direction,q);if(v<0||u+v>1)continue;float t=inv*Vector3.Dot(e2,q);if(t>0&&t<closest){closest=t;point=origin+direction*t;}}
  return !float.IsPositiveInfinity(closest);
 }
 internal static void Geometry(SeaLife fish,out Vector3[] vertices,out int[] triangles){
  var filters=fish.GetComponentsInChildren<MeshFilter>();var filter=filters.OrderByDescending(f=>f.sharedMesh?f.sharedMesh.vertexCount:0).First();var detail=filter.GetComponent<ReefFishDetail>();var mesh=detail&&detail.full?detail.full:filter.sharedMesh;
  vertices=mesh.vertices.Select(v=>fish.transform.InverseTransformPoint(filter.transform.TransformPoint(v))).ToArray();triangles=mesh.triangles;
 }
 public static void Bake(){
  EditorSceneManager.OpenScene(Scene);Directory.CreateDirectory(Output);var profiles=new List<FishGrabSnaps.Profile>();
  foreach(var fish in UnityEngine.Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None).Where(f=>f.grabbable&&!f.danger&&!f.observationOnly).GroupBy(f=>f.kind).Select(g=>g.First())){
   Geometry(fish,out var vertices,out var triangles);var touch=fish.GetComponent<FishTouchBody>();var b=touch.bodyBounds;var center=b.center+Vector3.forward*b.size.z*.08f;var points=new List<FishGrabSnaps.Point>();
   foreach(var direction in new[]{Vector3.left,Vector3.right,Vector3.down,Vector3.up}){
    var origin=center;
    // Offset vertical rays from the midline to avoid dorsal/anal fin sheets.
    if(Mathf.Abs(direction.y)>.5f)origin.x+=b.extents.x*.38f;
    if(!Hit(origin,direction,vertices,triangles,out var point)||!Hit(origin,-direction,vertices,triangles,out var opposite))throw new Exception("Missing flesh surface for "+fish.kind+" "+direction);
    points.Add(new FishGrabSnaps.Point{name=direction==Vector3.left?"Left flank":direction==Vector3.right?"Right flank":direction==Vector3.down?"Belly":"Upper body",position=point,normal=direction,thickness=Vector3.Distance(point,opposite)});
   }
   profiles.Add(new FishGrabSnaps.Profile{kind=fish.kind,points=points.ToArray()});
  }
  File.WriteAllText("Assets/Ocean/Resources/SmallFishGrabSnaps.json",JsonUtility.ToJson(new FishGrabSnaps.Library{profiles=profiles.ToArray()},true));AssetDatabase.Refresh();FishGrabSnaps.Reload();
  Validate();
 }
 public static void Validate(){
  EditorSceneManager.OpenScene(Scene);Directory.CreateDirectory(Output);FishGrabSnaps.Reload();int cases=0;float worst=0,worstSurface=0;var report=new System.Text.StringBuilder();
  var sources=UnityEngine.Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None).Where(f=>f.grabbable&&!f.danger&&!f.observationOnly).GroupBy(f=>f.kind).Select(g=>g.First()).ToArray();
  foreach(var source in sources){var profile=FishGrabSnaps.Find(source.kind);if(profile==null||profile.points.Length!=4)throw new Exception("Missing snap profile: "+source.kind);
   foreach(bool left in new[]{true,false})foreach(var snap in profile.points){
    var rig=new GameObject("Species snap validation");rig.transform.position=new Vector3(900,2,0);var glove=ScubaGlove.Create(rig.transform,left);var fish=UnityEngine.Object.Instantiate(source.gameObject,rig.transform.position,Quaternion.identity).GetComponent<SeaLife>();var ground=fish.GetComponent<ReefAnimalClearance>();if(ground)UnityEngine.Object.DestroyImmediate(ground);
    try{
     Geometry(fish,out var vertices,out var triangles);if(!Hit(snap.position+snap.normal*.01f,-snap.normal,vertices,triangles,out var surface)||Vector3.Distance(surface,snap.position)>.0005f)throw new Exception("Snap not on visible mesh: "+fish.kind+" "+snap.name);
     var desired=fish.transform.rotation*Quaternion.LookRotation(Vector3.forward,-snap.normal);glove.transform.rotation=desired*Quaternion.Inverse(glove.GripAnchor.rotation)*glove.transform.rotation;
     glove.transform.position+=fish.transform.TransformPoint(snap.position)-glove.GripAnchor.position;
     var root=glove.transform.position;fish.Grab(glove.GripAnchor);if(!fish.HasGrabSnap||fish.HeldSnapName!=snap.name)throw new Exception("Wrong selected snap: "+fish.kind);
     float now=Time.time;for(int i=0;i<36;i++){fish.StepHeld(1f/72,now+i/72f);glove.Animate(0,1,1f/72,fish);glove.ResolveContact();}
     if(Quaternion.Angle(glove.GripAnchor.rotation*fish.HeldRelativeRotation,fish.transform.rotation)>1.5f)throw new Exception("Snap orientation mismatch");
     var skin=glove.GetComponentInChildren<SkinnedMeshRenderer>();if(skin.GetBlendShapeWeight(2)<40||glove.transform.position!=root)throw new Exception("Snap lost curl or moved tracked root");ContactFitValidation.AssertIntact(glove);
     var baked=new Mesh();skin.BakeMesh(baked);var gloveVertices=baked.vertices.Select(v=>fish.transform.InverseTransformPoint(skin.transform.TransformPoint(v))).ToArray();
     bool palmHit=Hit(snap.position-snap.normal*.02f,snap.normal,gloveVertices,baked.triangles,out var palmSurface);UnityEngine.Object.DestroyImmediate(baked);
     float surfaceGap=palmHit?fish.transform.TransformVector(palmSurface-snap.position).magnitude:float.PositiveInfinity;
     // Precision grips can have space under the palm while the fingers and
     // thenar pad support the fish. Check actual whole-hand surface contact.
     var gripSurface=FishGripSurface.For(fish);float contactGap=float.PositiveInfinity;
     foreach(var vertex in gloveVertices){var nearest=gripSurface.ClosestPoint(vertex);contactGap=Mathf.Min(contactGap,fish.transform.TransformVector(nearest-vertex).magnitude);}
     worstSurface=Mathf.Max(float.IsInfinity(worstSurface)?0:worstSurface,contactGap);
     if(contactGap>.0051f)throw new Exception("Rendered hand has no fish contact: "+fish.kind+" "+snap.name+" left="+left+" gap="+contactGap);
     for(int i=0;i<18;i++){glove.transform.position+=Vector3.forward/72;glove.transform.rotation=Quaternion.AngleAxis(1,Vector3.up)*glove.transform.rotation;fish.StepHeld(1f/72,now+(36+i)/72f);float gap=Vector3.Distance(fish.HeldContactPosition,glove.GripAnchor.position);worst=Mathf.Max(worst,gap);if(gap>.001f)throw new Exception("Snap follow gap: "+fish.kind);}
     if(snap.name=="Belly")Capture(fish,glove,left);
     fish.Release();glove.Animate(0,0,1);glove.ResolveContact();if(glove.HoldingPoseWeight>.001f)throw new Exception("Release leaves curl");fish.Grab(glove.GripAnchor);fish.StepHeld(1f/72,Time.time+2.1f);if(fish.IsHeld)throw new Exception("Escape timer lost");cases++;
    }finally{UnityEngine.Object.DestroyImmediate(fish.gameObject);UnityEngine.Object.DestroyImmediate(rig);}
   }
   report.AppendLine(source.kind+": four mesh-surface snaps; both hands, moving follow, curl, release and escape passed.");
  }
  int instances=0;
  foreach(var fish in UnityEngine.Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None).Where(f=>f.grabbable&&!f.danger&&!f.observationOnly)){
   var profile=FishGrabSnaps.Find(fish.kind);if(profile==null)throw new Exception("Unconfigured fish: "+fish.name);Geometry(fish,out var vertices,out var triangles);
   foreach(var snap in profile.points)if(!Hit(snap.position+snap.normal*.01f,-snap.normal,vertices,triangles,out var surface)||Vector3.Distance(surface,snap.position)>.0005f)throw new Exception("Instance mesh differs from profile: "+fish.name);
   instances++;
  }
  report.AppendLine("Cases="+cases+" fishInstances="+instances+" maxAnchorGap="+worst+" m maxRenderedContactSeparation="+worstSurface+" m. Headset confirmation pending.");File.WriteAllText(Output+"Validation.txt",report.ToString());Debug.Log("SMALL_FISH_SNAPS_PASSED "+report);
  ContactFitValidation.ValidateHands();
 }
 static void Capture(SeaLife fish,ScubaGlove glove,bool left){var camera=Camera.main;if(!camera)return;var center=fish.GetComponent<FishTouchBody>().transform.TransformPoint(fish.GetComponent<FishTouchBody>().GripCenter);camera.transform.position=center+glove.GripAnchor.up*.15f+glove.GripAnchor.right*.25f-glove.GripAnchor.forward*.16f;camera.transform.LookAt(center,glove.GripAnchor.forward);camera.nearClipPlane=.01f;camera.fieldOfView=55;ReefCorrectionAudit.Capture(camera,Output+fish.kind.Replace(' ','_')+(left?"_Left":"_Right")+".png");}
}
}
