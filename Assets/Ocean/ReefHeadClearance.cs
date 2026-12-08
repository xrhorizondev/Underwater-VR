using UnityEngine;
namespace Underwater {
// One coordinator for geometry-fitted animal colliders. No proximity blackout.
[DefaultExecutionOrder(11000),DisallowMultipleComponent]
public sealed class ReefHeadClearance:MonoBehaviour {
 public const float TravelPadding=AnimalHeadCollision.HeadRadius;
 AnimalHeadCollision[] animals;SphereCollider probe;int surfaceCount;
 public float Opacity=>0;
 public int SurfaceCount=>surfaceCount;
 public int AnimalCount=>animals==null?0:animals.Length;
 public void Initialize(){
  if(animals!=null)return;animals=FindObjectsByType<AnimalHeadCollision>(FindObjectsSortMode.None);
  foreach(var animal in animals)surfaceCount+=animal.surfaces.Length;
  if(animals.Length>0){var go=new GameObject("Animal head contact probe");go.layer=2;go.transform.SetParent(transform,false);probe=go.AddComponent<SphereCollider>();probe.radius=TravelPadding;probe.isTrigger=true;}
  Prepare(transform.position,Vector3.zero);
  Debug.Log("REEF_HEAD_CLEARANCE animals="+animals.Length+" colliders="+surfaceCount+" proximityFade=false");
 }
 void Prepare(Vector3 point,Vector3 delta){using var metric=ReefWorkMetrics.Measure(ReefWorkMetrics.Work.Head);
  bool changed=false;foreach(var animal in animals)if(animal&&animal.enabled)changed|=animal.Prepare(point,delta);
  if(changed)Physics.SyncTransforms();
 }
 public bool CanOccupy(Vector3 eye){Initialize();Prepare(eye,Vector3.zero);foreach(var animal in animals)if(animal&&animal.enabled&&!animal.YieldsToDiver&&!animal.Clear(eye))return false;return true;}
 public Vector3 LimitTravel(Vector3 eye,Vector3 delta)=>LimitTrackedTravel(eye,delta);
 public Vector3 LimitTrackedTravel(Vector3 eye,Vector3 delta){
  Initialize();if(delta.sqrMagnitude<.00000001f)return delta;Prepare(eye,delta);Physics.SyncTransforms();
  foreach(var animal in animals)if(animal&&animal.enabled&&!animal.YieldsToDiver)delta=animal.LimitTravel(eye,delta);return delta;
 }
 public float Distance(Vector3 point){Initialize();Prepare(point,Vector3.zero);float nearest=float.PositiveInfinity;foreach(var animal in animals)if(animal&&animal.enabled&&animal.CouldContact(point,Vector3.zero,.3f))foreach(var shape in animal.surfaces)if(shape&&shape.enabled)nearest=Mathf.Min(nearest,Vector3.Distance(point,shape.ClosestPoint(point)));return nearest;}
 // Shared allocation-free segment/bounds test for broad-phase rejection only.
 public static bool SegmentEntry(Bounds box,Vector3 start,Vector3 delta,out float entry){
  entry=0;float exit=1;var minimum=box.min;var maximum=box.max;
  for(int axis=0;axis<3;axis++){
   if(Mathf.Abs(delta[axis])<.0000001f){if(start[axis]<minimum[axis]||start[axis]>maximum[axis])return false;continue;}
   float a=(minimum[axis]-start[axis])/delta[axis],b=(maximum[axis]-start[axis])/delta[axis];if(a>b){float swap=a;a=b;b=swap;}entry=Mathf.Max(entry,a);exit=Mathf.Min(exit,b);if(entry>exit)return false;
  }
  return exit>=0&&entry<=1;
 }
 public void Refresh(float dt){Initialize();Prepare(transform.position,Vector3.zero);}
 void LateUpdate(){
  Refresh(Time.unscaledDeltaTime);if(!probe)return;Physics.SyncTransforms();
  foreach(var animal in animals)if(animal&&animal.enabled)animal.ResolveHeadContact(probe,transform.position);
 }
}
}
