using UnityEngine;
namespace Underwater {
[RequireComponent(typeof(CharacterController))]
public class DiverCollisionMotor:MonoBehaviour {
 public const int DiverSolidMask=ReefSphereBody.SolidMask|(1<<9);
 void OnControllerColliderHit(ControllerColliderHit hit){NotifyCreatureContact(hit.collider,hit.point);}
 static void NotifyCreatureContact(Collider surface,Vector3 point){if(!surface||Diver.Instance&&Diver.Instance.MenuOpen)return;surface.GetComponentInParent<CurledMorayEncounter>()?.RequestTouch(point);}
 public float maximumHeadHeight=6.5f; public ReefDiveBounds diveBounds; CharacterController controller;Transform head;Vector3 previousLocal;ReefHeadClearance animalClearance;
 public void Initialize(){controller=GetComponent<CharacterController>();head=transform.Find("Head");controller.radius=.28f;controller.skinWidth=.025f;controller.stepOffset=0;controller.minMoveDistance=0;controller.slopeLimit=90;controller.excludeLayers|=1<<9;animalClearance=head.GetComponent<ReefHeadClearance>();if(!animalClearance)animalClearance=head.gameObject.AddComponent<ReefHeadClearance>();Fit();previousLocal=head.localPosition;}
 void Fit(){float height=Mathf.Clamp(head.localPosition.y+.18f,.65f,2.4f);controller.height=height;controller.center=new Vector3(head.localPosition.x,height*.5f,head.localPosition.z);}
 public void TrackHead(){
  if(!controller)Initialize();
  Vector3 tracking=head.localPosition-previousLocal;if(tracking.sqrMagnitude<.000025f){ConstrainWater();return;}
  var trackedDelta=transform.TransformVector(tracking);var animalCorrection=animalClearance.LimitTrackedTravel(head.position-trackedDelta,trackedDelta)-trackedDelta;tracking.y=0;
  // Sweep the old capsule across room-scale motion before moving its local center.
  Vector3 start=transform.position;controller.Move(transform.TransformVector(tracking));Vector3 permitted=transform.position-start;
  controller.enabled=false;transform.position=start+permitted-transform.TransformVector(tracking)+animalCorrection;
  float vertical=head.localPosition.y-previousLocal.y;
  if(Mathf.Abs(vertical)>.00001f){Vector3 direction=Vector3.up*Mathf.Sign(vertical);Vector3 from=head.position-Vector3.up*vertical;if(Physics.SphereCast(from,.2f,direction,out var hit,Mathf.Abs(vertical)+.025f,ReefSphereBody.SolidMask,QueryTriggerInteraction.Ignore)){transform.position-=direction*(Mathf.Abs(vertical)-Mathf.Max(0,hit.distance-.025f));NotifyCreatureContact(hit.collider,hit.point);}}
  Fit();controller.enabled=true;
  controller.Move(Vector3.zero);previousLocal=head.localPosition;ConstrainWater();
 }
 void ConstrainWater(){float excess=head.position.y-maximumHeadHeight;if(excess<=0)return;controller.enabled=false;transform.position-=Vector3.up*excess;controller.enabled=true;}
 public void RefreshHeadComfort(){if(animalClearance)animalClearance.Refresh(0);}
 public Vector3 Move(Vector3 delta){using var metric=ReefWorkMetrics.Measure(ReefWorkMetrics.Work.Motor);if(!controller)Initialize();Physics.SyncTransforms();delta.y=Mathf.Min(delta.y,Mathf.Max(0,maximumHeadHeight-head.position.y));delta=animalClearance.LimitTravel(head.position,delta);Vector3 start=transform.position;controller.Move(delta);ConstrainWater();return transform.position-start;}
 public bool FaceHeading(Vector3 forward){
  if(!controller)Initialize();var current=Vector3.ProjectOnPlane(head.forward,Vector3.up);var desired=Vector3.ProjectOnPlane(forward,Vector3.up);
  if(current.sqrMagnitude<.01f||desired.sqrMagnitude<.01f)return false;
  var rotation=Quaternion.AngleAxis(Vector3.SignedAngle(current,desired,Vector3.up),Vector3.up)*transform.rotation;
  var eye=head.position;controller.enabled=false;transform.SetPositionAndRotation(eye-rotation*head.localPosition,rotation);Fit();controller.enabled=true;previousLocal=head.localPosition;Physics.SyncTransforms();return true;
 }
 public bool TryTeleport(Vector3 feet){
  if(!controller)Initialize();Physics.SyncTransforms();Fit();
  Vector3 offset=transform.TransformVector(new Vector3(head.localPosition.x,0,head.localPosition.z));
  Vector3 root=feet-offset;if(root.y+head.localPosition.y>maximumHeadHeight)return false;
  if(!animalClearance.CanOccupy(root+transform.TransformVector(head.localPosition)))return false;
  if(diveBounds&&!diveBounds.Contains(root+transform.TransformVector(head.localPosition),controller.radius+.03f))return false;
  Vector3 center=root+transform.TransformVector(controller.center);float extent=controller.height*.5f-controller.radius;
  if(Physics.CheckCapsule(center+Vector3.up*extent,center-Vector3.up*extent,controller.radius+.03f,ReefSphereBody.SolidMask,QueryTriggerInteraction.Ignore))return false;
  controller.enabled=false;transform.position=root;controller.enabled=true;previousLocal=head.localPosition;return true;
 }
 // Anchor the first tracked eye pose to the authored view, independent of the
 // headset's room origin or seated/standing tracking height.
 public bool TryPlaceStartingHead(Vector3 eye){
  if(!controller)Initialize();
  return TryTeleport(new Vector3(eye.x,eye.y-head.localPosition.y,eye.z));
 }
}
}
