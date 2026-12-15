using UnityEngine;
namespace Underwater {
public class SeaLife:MonoBehaviour {
 public string kind; public bool danger,consequence=true,grabbable,observationOnly,stationary;
 public bool proximityEnabled=true,cautionEnabled=true; public AudioClip cautionVoice,reactionVoice;
 bool wasGlowing,hasEncounter;ReefDangerZone dangerZone;public bool IsHeld=>hand;
 ReefSphereBody body;FishAgent swimmer;Vector3 origin,scale,heldContact;Quaternion heldRotation,heldStartRotation; float reacted=-100,heldUntil,heldAt;Transform hand;Renderer[] renderers;Material[] materials;Color[] colors;
 void Start(){hasEncounter=kind.ToLowerInvariant().Contains("jelly")||GetComponent<ReefEncounter>()||GetComponent<ReefCruiser>()||GetComponent<ReefFishFollower>();dangerZone=GetComponent<ReefDangerZone>();body=GetComponent<ReefSphereBody>();swimmer=GetComponent<FishAgent>();origin=transform.position;scale=transform.localScale;renderers=GetComponentsInChildren<Renderer>();materials=new Material[renderers.Length];colors=new Color[renderers.Length];for(int i=0;i<renderers.Length;i++){materials[i]=(danger&&!dangerZone)?renderers[i].material:renderers[i].sharedMaterial;colors[i]=materials[i]&&materials[i].HasProperty("_Color")?materials[i].color:Color.white;}}
 void Update(){if(!hand&&!ReefSimulationRange.Active(transform))return;if(hand){StepHeld(Mathf.Min(Time.deltaTime,.05f),Time.time);return;}if(swimmer&&!danger)return;
 if(!hasEncounter&&!swimmer&&!stationary&&kind!="Coral"&&kind!="Fire coral"&&kind!="Ray tail"){
 var target=origin+new Vector3(Mathf.Sin(Time.time*.16f+origin.z)*1.4f,Mathf.Sin(Time.time*.5f+origin.x)*.2f,Mathf.Cos(Time.time*.16f+origin.z)*.7f);
 if(kind=="Lumen"&&Diver.Instance&&Diver.Instance.Zone>=3)target=Diver.Instance.transform.position+Diver.Instance.Head.forward*2+Vector3.up;
 if(Time.time-reacted<2)target+=Vector3.forward*1.3f;
 if(body)body.Move((target-transform.position)*Mathf.Clamp01(Time.deltaTime*.7f));else transform.position=Vector3.Lerp(transform.position,target,Time.deltaTime*.7f);}
 if(kind=="Coral")transform.rotation=Quaternion.Euler(0,0,Mathf.Sin(Time.time+origin.x)*4);
 if(danger&&dangerZone)return;
 if(materials==null||!Diver.Instance)return;float d=Diver.Instance.DistanceToHands(transform.position);
 if(observationOnly)return;
 if(danger){bool glow=proximityEnabled&&d<.65f;if(glow!=wasGlowing){wasGlowing=glow;for(int i=0;i<materials.Length;i++){if(materials[i]&&materials[i].HasProperty("_Color"))materials[i].color=glow?Color.Lerp(colors[i],Color.red,.55f):colors[i];}}
 if(cautionEnabled&&d<.48f&&Time.time-reacted>4){Diver.Instance.Say(Warning(),cautionVoice);reacted=Time.time;}
 if(consequence&&d<.3f&&Time.time-reacted>.5f){Diver.Instance.Hurt(reactionVoice);reacted=Time.time;}}
 else if(d<.55f&&Time.time-reacted>3)React();
 }
 public string Warning(){if(kind=="Lionfish")return "Whoa. Don't touch those spines.";if(kind=="Ray tail")return "Careful. Watch the tail.";if(kind=="Moon jelly")return "Careful. Give it some space.";if(kind=="Comb jelly")return "Give the jelly some space. Watch without touching.";if(kind=="Box jelly")return "Careful. Keep clear of the stinging tentacles.";if(kind=="Fire coral")return "Careful. Don't touch that coral.";return "Don't touch that one.";}
 public void DangerReaction(){if(kind=="Lionfish")reacted=Time.time;}
 public void React(){reacted=Time.time;GetComponent<ReefCreatureInfo>()?.Reveal();}
 public Vector3 HeldContactPosition=>transform.TransformPoint(heldContact);
 public bool HasGrabSnap {get;private set;}
 public string HeldSnapName {get;private set;}
 public float HeldThickness {get;private set;}
 public Quaternion HeldRelativeRotation=>heldRotation;
 public void Grab(Transform h){
  if(!grabbable||danger||observationOnly||!h||hand)return;
  if(scale.sqrMagnitude<.00001f)scale=transform.localScale;if(!body)body=GetComponent<ReefSphereBody>();
  var touch=GetComponent<FishTouchBody>();var contact=touch?touch.PalmSupport(h.up):h.position;
  heldContact=transform.InverseTransformPoint(contact);heldRotation=Quaternion.Inverse(h.rotation)*transform.rotation;
  heldStartRotation=heldRotation;
  HasGrabSnap=FishGrabSnaps.Select(this,h,out var snap);HeldSnapName=HasGrabSnap?snap.name:null;HeldThickness=0;
  if(HasGrabSnap){
   heldContact=snap.position;
   // Seat the selected body surface against the palm.
   var surface=FishGripSurface.For(this);var normal=surface!=null?surface.NormalAt(snap.position,snap.normal):snap.normal;
   var lengthAxis=Vector3.ProjectOnPlane(Vector3.forward,normal).normalized;
   heldRotation=Quaternion.Inverse(Quaternion.LookRotation(lengthAxis,-normal));
   // Hold the central body across the palm so fingers wrap its girth,
   // rather than curling lengthwise through the head and belly.
   var glove=h.GetComponentInParent<ScubaGlove>();if(glove)heldRotation=Quaternion.AngleAxis(glove.LeftHand?-90:90,Vector3.up)*heldRotation;
   // Either head direction seats the same body surface on the palm. Keep the
   // direction closest to the catch instead of forcing a half-turn on pickup.
   var reversed=Quaternion.AngleAxis(180,Vector3.up)*heldRotation;
   if(Quaternion.Angle(heldStartRotation,reversed)<Quaternion.Angle(heldStartRotation,heldRotation))heldRotation=reversed;
   HeldThickness=transform.TransformVector(snap.normal*snap.thickness).magnitude;
  }
  hand=h;heldAt=Time.time;heldUntil=heldAt+2;
 }
 public void StepHeld(float dt,float now){
  if(!hand)return;if(now>=heldUntil||!hand.gameObject.activeInHierarchy){Release();return;}
  // Follow the selected mesh snap and its authored orientation. Actors without
  // a small-fish profile retain their original relative catch orientation.
  // Blend the catch in hand space, then follow the grip exactly. Persistent
  // rotation lag or root wobble tilts the flesh back through stationary fingers.
  // The existing fin/tail animation still supplies the held animal's motion.
  float catchBlend=Mathf.SmoothStep(0,1,Mathf.Clamp01((now-heldAt)/.18f));
  var rotation=hand.rotation*Quaternion.Slerp(heldStartRotation,heldRotation,catchBlend);
  var offset=transform.InverseTransformVector(transform.TransformPoint(heldContact)-transform.position);
  // The grip anchor is already on the visible glove surface. Adding clearance
  // here lifts the fish off the palm; damping this target adds a moving gap.
  var target=hand.position-rotation*Vector3.Scale(offset,transform.lossyScale);
  if(now-heldAt>.2f&&(target-transform.position).sqrMagnitude>.45f*.45f){Release();return;}
  var before=transform.rotation;transform.rotation=rotation;
  if(body&&!body.Clear(transform.position)){transform.rotation=before;Release();return;}
  var delta=Vector3.ClampMagnitude(target-transform.position,4*Mathf.Max(0,dt));
  if(body)body.Move(delta);else transform.position+=delta;transform.localScale=scale;
 }
 public void Release(){if(!hand)return;origin=transform.position;hand=null;transform.localScale=scale;}
}
}





