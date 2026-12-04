using UnityEngine;

namespace Underwater {
// Geometry-fitted volumes follow bones; the envelope is broad-phase only.
[DefaultExecutionOrder(10020),DisallowMultipleComponent]
public sealed class AnimalHeadCollision:MonoBehaviour {
 public const float HeadRadius=.10f;
 public Collider[] surfaces=System.Array.Empty<Collider>();
 public Bounds queryBounds;
 public int fitVersion;
 bool queryActive,queryInitialized;ReefSphereBody body;SquidSwimmer squid;CurledMorayEncounter moray;bool ownersReady;
 FishAgent smallFish;bool checkedFish;
 public bool YieldsToDiver {get{if(!checkedFish){checkedFish=true;smallFish=GetComponent<FishAgent>();}return smallFish&&smallFish.bodyLength<=.8f;}}
 public enum Deformation {Stingray,Fish,Jelly}
 [System.Serializable]public struct StrokePatch {public Transform shape;public Vector3 anchor;public Renderer source;public Deformation deformation;public Vector3 tissueOffset;}
 public StrokePatch[] strokePatches=System.Array.Empty<StrokePatch>();
 readonly RaycastHit[] hits=new RaycastHit[64];MaterialPropertyBlock block;Renderer strokeRenderer;
 public void UpdateStroke(){
  if(strokePatches.Length==0||queryInitialized&&!queryActive)return;if(!strokeRenderer)strokeRenderer=GetComponent<Renderer>();
  if(block==null)block=new MaterialPropertyBlock();Renderer previous=null;
  foreach(var patch in strokePatches)if(patch.shape){
   var renderer=patch.source?patch.source:strokeRenderer;if(!renderer)continue;if(renderer!=previous){renderer.GetPropertyBlock(block);previous=renderer;}
   if(patch.deformation==Deformation.Jelly){float rate=block.GetFloat("_JellyRate");if(rate<=0)rate=1;float jellyPhase=block.GetFloat("_JellyPhase"),time=Shader.GetGlobalFloat("_ReefTime"),t=Mathf.Repeat(time*rate/3.4f+jellyPhase*.15915f,1);float pulse=t<.23f?Mathf.SmoothStep(0,1,t/.23f):1-Mathf.SmoothStep(0,1,(t-.23f)/.77f);var origin=patch.anchor+patch.tissueOffset;float bell=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.18f,0,origin.y));var scale=new Vector3(1-pulse*.16f*bell,1+pulse*.14f*bell,1-pulse*.16f*bell);var jellyPosition=Vector3.Scale(origin-new Vector3(0,.24f,0),scale)+new Vector3(0,.24f,0);jellyPosition.x+=Mathf.Sin(time*rate*1.85f+origin.y*3+jellyPhase)*(1-bell)*.025f;jellyPosition.z+=Mathf.Sin(time*rate*1.85f+origin.y*3+jellyPhase+1.3f)*(1-bell)*.018f;patch.shape.localPosition=jellyPosition-patch.tissueOffset;patch.shape.localScale=scale;continue;}
   bool fish=patch.deformation==Deformation.Fish;float phase=block.GetFloat(fish?"_TailPhase":"_StrokePhase"),strength=block.GetFloat(fish?"_TailAmplitude":"_StrokeStrength"),bend=block.GetFloat("_TurnBend");
   var p=fish?DeformFish(patch.anchor,phase,strength,bend):Deform(patch.anchor,phase,strength);
   var px=patch.anchor+Vector3.right*.01f;var pz=patch.anchor+Vector3.forward*.01f;
   var dx=(fish?DeformFish(px,phase,strength,bend):Deform(px,phase,strength))-p;var dz=(fish?DeformFish(pz,phase,strength,bend):Deform(pz,phase,strength))-p;
   patch.shape.localPosition=p;patch.shape.localRotation=fish?Quaternion.LookRotation(dz.normalized,Vector3.Cross(dz,dx).normalized):Quaternion.FromToRotation(Vector3.up,Vector3.Cross(dz,dx).normalized);
  }
 }
 public static Vector3 DeformFish(Vector3 p,float phase,float amplitude,float bend){float tail=Mathf.Clamp01((.28f-p.z)/.78f),weight=tail*tail;p.x+=Mathf.Sin(phase+tail*3.4f)*weight*amplitude+weight*bend;float fin=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.045f,.11f,Mathf.Abs(p.x)))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.3f,.5f,Mathf.Abs(p.z))));p.y+=Mathf.Sin(phase*.65f+p.z*12)*fin*.008f;return p;}
 public static Vector3 Deform(Vector3 p,float phase,float strength){
  float sign=p.x<0?-1:1,span=Mathf.Clamp01((Mathf.Abs(p.x)-.22f)/1.65f),wave=phase-span*.65f-p.z*.65f;
  p.y+=Mathf.Sin(wave)*Mathf.Pow(span,1.35f)*.58f*strength;p.x-=sign*span*span*(1-Mathf.Cos(wave))*.06f*strength;
  if(p.z< -1.1f)p.x+=Mathf.Sin(phase*.6f-p.z)*.055f*Mathf.Clamp01(-p.z-1.1f);return p;
 }
 void LateUpdate(){UpdateStroke();}
 public bool CouldContact(Vector3 point,Vector3 delta,float padding=HeadRadius){
  if(!gameObject.activeInHierarchy)return false;if(queryBounds.size.sqrMagnitude<.000001f)return true;
  var scale=transform.lossyScale;var box=queryBounds;box.Expand(new Vector3(padding/Mathf.Max(.0001f,Mathf.Abs(scale.x)),padding/Mathf.Max(.0001f,Mathf.Abs(scale.y)),padding/Mathf.Max(.0001f,Mathf.Abs(scale.z)))*2);
  var matrix=transform.worldToLocalMatrix;return ReefHeadClearance.SegmentEntry(box,matrix.MultiplyPoint3x4(point),matrix.MultiplyVector(delta),out _);
 }
 public bool Prepare(Vector3 point,Vector3 delta){return SetQueryActive(CouldContact(point,delta,2));}
 public bool SetQueryActive(bool active){if(queryInitialized&&queryActive==active)return false;queryInitialized=true;queryActive=active;foreach(var surface in surfaces)if(surface)surface.enabled=active;if(active)UpdateStroke();return true;}
 bool Owns(Collider shape){foreach(var surface in surfaces)if(surface==shape)return true;return false;}
 public bool Clear(Vector3 point,float radius=HeadRadius){if(!CouldContact(point,Vector3.zero,radius))return true;if(SetQueryActive(true))Physics.SyncTransforms();foreach(var surface in surfaces)if(surface&&surface.enabled&&surface.gameObject.activeInHierarchy&&surface.bounds.SqrDistance(point)<radius*radius&&Vector3.Distance(point,surface.ClosestPoint(point))<radius)return false;return true;}
 public Vector3 LimitTravel(Vector3 eye,Vector3 delta){
  if(delta.sqrMagnitude<.00000001f||!CouldContact(eye,delta))return delta;if(SetQueryActive(true))Physics.SyncTransforms();float distance=delta.magnitude,permitted=distance;
  int count=Physics.SphereCastNonAlloc(eye,HeadRadius,delta/distance,hits,distance+.003f,1<<9,QueryTriggerInteraction.Collide);
  for(int i=0;i<count;i++){
   var hit=hits[i];if(!Owns(hit.collider))continue;
   var away=eye-hit.collider.ClosestPoint(eye);if(hit.distance<=.001f&&(away.sqrMagnitude<.0000001f||Vector3.Dot(delta,away)>0))continue;
   permitted=Mathf.Min(permitted,Mathf.Max(0,hit.distance-.003f));
  }
  return delta*(permitted/distance);
 }
 public Vector3 LimitAnimalTravel(Vector3 delta){if(YieldsToDiver)return delta;var diver=Diver.Instance;if(!diver||!diver.Head||diver.MenuOpen)return delta;return -LimitTravel(diver.Head.position,-delta);}
 public void ResolveHeadContact(SphereCollider probe,Vector3 eye){
  if(!CouldContact(eye,Vector3.zero)||Diver.Instance&&Diver.Instance.MenuOpen)return;
  if(YieldsToDiver&&smallFish.GetComponent<SeaLife>()?.IsHeld==true)return;
  if(!ownersReady){ownersReady=true;body=GetComponent<ReefSphereBody>();squid=GetComponent<SquidSwimmer>();moray=GetComponent<CurledMorayEncounter>();}
  if(moray&&moray.State==CurledMorayEncounter.Phase.Resting||!body&&!squid)return;
  for(int pass=0;pass<3;pass++){
   float deepest=0;Vector3 correction=Vector3.zero;
   foreach(var surface in surfaces){
    if(!surface||!surface.enabled||surface.bounds.SqrDistance(eye)>HeadRadius*HeadRadius)continue;
    if(Physics.ComputePenetration(probe,eye,Quaternion.identity,surface,surface.transform.position,surface.transform.rotation,out var direction,out float depth)&&depth>deepest){deepest=depth;correction=-direction*(depth+.002f);}
   }
   if(deepest<=0)break;var movement=Vector3.ClampMagnitude(correction,.12f);if(body)body.Move(movement);else if(squid.ClearPose(transform.position+movement,transform.rotation))transform.position+=movement;Physics.SyncTransforms();
  }
 }
}
}
