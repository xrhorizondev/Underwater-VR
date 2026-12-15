using UnityEngine;
namespace Underwater {
public sealed class WreckCreature:MonoBehaviour {
 public enum Species {Moray,Grouper,Dolphin}
 public Species species;public Transform jaw;public Vector3 habitatCenter;public float phase;
 WreckCreature[] pod;ReefSphereBody body;ReefCreatureInfo info;Collider touch;Renderer skin;MaterialPropertyBlock block;Vector3 home,homeForward,loopCenter;float clock,reacted=-100,cooldown;bool ready;
 readonly ReefRayNavigation navigation=new ReefRayNavigation();
 DolphinSwimController coordinatedDolphin;GrouperSwimController smoothGrouper;ReefAnimalClearance clearance;ReefImportedAnimation swimStroke;float swimSpeed=.7f,dolphinBank;
 float grouperStroke,grouperSpeed=.17f;public float ActualSpeed{get;private set;}public float StrokePhase=>grouperStroke;
 public float JawAngle{get;private set;}public bool Reacting=>clock-reacted<4;
 public void Initialize(){if(ready)return;ready=true;body=GetComponent<ReefSphereBody>();clearance=GetComponent<ReefAnimalClearance>();info=GetComponent<ReefCreatureInfo>();skin=GetComponent<Renderer>();touch=transform.Find("Animal body solid")?.GetComponent<Collider>();block=new MaterialPropertyBlock();if(species==Species.Moray&&clearance)clearance.Enforce();home=transform.position;homeForward=species==Species.Moray?Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized:transform.forward;loopCenter=habitatCenter;if(species==Species.Dolphin)pod=FindObjectsByType<WreckCreature>(FindObjectsSortMode.None);}
 public float HandDistance(Vector3 hand)=>touch?Vector3.Distance(hand,touch.ClosestPoint(hand)):Mathf.Max(0,Vector3.Distance(hand,transform.position)-.3f);
 void Update(){var diver=Diver.Instance;if(diver&&diver.MenuOpen||!ReefSimulationRange.Active(transform))return;Initialize();Vector3? head=diver&&diver.Head?diver.Head.position:(Vector3?)null;Vector3? palm=diver?(HandDistance(diver.LeftPalm)<HandDistance(diver.RightPalm)?diver.LeftPalm:diver.RightPalm):(Vector3?)null;Step(Mathf.Min(Time.deltaTime,.05f),head,palm);}
 public void React(){Initialize();if(clock<cooldown)return;reacted=clock;cooldown=clock+9;if(info)info.Reveal();}
 public void Step(float dt,Vector3? head=null,Vector3? hand=null){Initialize();clock+=dt;if(species==Species.Dolphin){if(!coordinatedDolphin)coordinatedDolphin=GetComponent<DolphinSwimController>();if(coordinatedDolphin&&coordinatedDolphin.enabled){coordinatedDolphin.Step(dt,head,hand);ActualSpeed=coordinatedDolphin.ActualSpeed;return;}}
  if(species==Species.Grouper){if(!smoothGrouper)smoothGrouper=GetComponent<GrouperSwimController>();if(smoothGrouper&&smoothGrouper.enabled){smoothGrouper.Step(dt,head,hand);ActualSpeed=smoothGrouper.ActualSpeed;return;}}
  if(hand.HasValue&&HandDistance(hand.Value)<.16f||species==Species.Moray&&head.HasValue&&Vector3.Distance(head.Value,home)<1.5f)React();
  float age=clock-reacted;
  if(species==Species.Moray){
   JawAngle=age<1.3f?38:7+Mathf.Sin(clock*1.8f)*3;if(jaw)jaw.localRotation=Quaternion.Slerp(jaw.localRotation,Quaternion.Euler(JawAngle,0,0),1-Mathf.Exp(-dt*7));
   float retreat=Mathf.SmoothStep(0,1,Mathf.Clamp01((age-.2f)/1))*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01((age-3)/4)))*.65f;
   Vector3 start=transform.position,morayGoal=home-homeForward*retreat;float step=.55f*dt;var proposed=Vector3.MoveTowards(start,morayGoal,step);
   // Rise at the same bounded speed before crossing a higher terrain cell.
   // Letting MoveSliding clamp the whole step could snap the moray upward.
   if(clearance&&clearance.RequiredHeight(proposed,transform.rotation,out float floor)&&floor>proposed.y){if(floor-start.y>step)proposed=start+Vector3.up*step;else proposed=Vector3.MoveTowards(start,new Vector3(proposed.x,floor,proposed.z),step);}
   if(body)body.Move(proposed-start);return;
  }
  Vector3 goal;float speed;
  if(species==Species.Dolphin){var focus=habitatCenter;if(head.HasValue&&Vector3.Distance(head.Value,habitatCenter)<14){focus=habitatCenter+Vector3.ClampMagnitude(head.Value-habitatCenter,7);focus.y=Mathf.Clamp(head.Value.y+.35f,habitatCenter.y-1.5f,habitatCenter.y+2);}
   loopCenter=Vector3.MoveTowards(loopCenter,focus,dt*.6f);float radius=age<9?3.4f:4.5f;float angle=clock*.16f+phase;goal=loopCenter+new Vector3(Mathf.Sin(angle)*radius,Mathf.Sin(angle*1.4f)*.3f,Mathf.Cos(angle)*radius);speed=age<9?1:.7f;
   if(head.HasValue&&(transform.position-head.Value).sqrMagnitude<2.2f*2.2f)goal=transform.position+(transform.position-head.Value).normalized*4;
  }else{goal=home+new Vector3(Mathf.Sin(clock*.13f)*1.6f,Mathf.Sin(clock*.23f)*.1f,Mathf.Cos(clock*.13f)*1.2f);speed=age<4?.045f:.17f;}
  if(species==Species.Grouper){grouperSpeed=Mathf.MoveTowards(grouperSpeed,speed,.12f*dt);speed=grouperSpeed;}var direction=(goal-transform.position).normalized;if(direction.sqrMagnitude<.001f)direction=transform.forward;if(species==Species.Dolphin&&pod!=null){Vector3 separation=Vector3.zero;foreach(var other in pod)if(other&&other!=this&&other.species==Species.Dolphin){Vector3 away=transform.position-other.transform.position;float distance=away.magnitude;if(distance>0.01f&&distance<4)separation+=away/distance*(4-distance)*.9f;}direction=(direction+separation).normalized;}
  direction=navigation.Direction(transform,body,direction,speed,dt);
  if(species==Species.Dolphin&&pod!=null)foreach(var other in pod)if(other&&other!=this&&other.species==Species.Dolphin){Vector3 away=transform.position-other.transform.position;float gap=away.magnitude;if(gap>.01f&&gap<3.8f)direction=(direction+away/gap*(3.8f-gap)*4).normalized;}
  if(species==Species.Dolphin){direction.y=Mathf.Clamp(direction.y,-.25f,.25f);direction.Normalize();swimSpeed=Mathf.MoveTowards(swimSpeed,speed,.3f*dt);speed=swimSpeed;var oldForward=transform.forward;var forward=Vector3.RotateTowards(oldForward,direction.normalized,20*Mathf.Deg2Rad*dt,0);float turn=Vector3.SignedAngle(oldForward,forward,Vector3.up)/Mathf.Max(dt,.001f);dolphinBank=Mathf.Lerp(dolphinBank,Mathf.Clamp(-turn*.4f,-8,8),1-Mathf.Exp(-dt*1.8f));var nextRotation=Quaternion.LookRotation(forward,Vector3.up)*Quaternion.AngleAxis(dolphinBank,Vector3.forward);bool canTurn=true;if(body&&clearance&&clearance.RequiredHeight(transform.position,nextRotation,out float height)&&height>transform.position.y+.012f){body.MoveSliding(Vector3.up*Mathf.Min(height-transform.position.y+.02f,.3f*dt));canTurn=height<=transform.position.y+.012f;}if(canTurn)transform.rotation=nextRotation;}else transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(direction),28*dt);if(body){Vector3 delta=transform.forward*speed*dt,before=transform.position;if(species==Species.Dolphin&&pod!=null)foreach(var other in pod)if(other&&other!=this&&other.species==Species.Dolphin){Vector3 away=transform.position-other.transform.position;if(away.sqrMagnitude<3.2f*3.2f&&Vector3.Dot(delta,away)<0)delta=Vector3.ProjectOnPlane(delta,away.normalized);}
   if(species==Species.Dolphin&&clearance&&clearance.RequiredHeight(transform.position+delta,transform.rotation,out float floor)&&floor>transform.position.y+delta.y+.012f)delta=Vector3.up*Mathf.Min(floor-transform.position.y+.02f,.3f*dt);body.MoveSliding(delta);if(species==Species.Dolphin&&pod!=null)foreach(var other in pod)if(other&&other!=this&&other.species==Species.Dolphin&&(transform.position-other.transform.position).sqrMagnitude<2.8f*2.8f&&(transform.position-other.transform.position).sqrMagnitude<(before-other.transform.position).sqrMagnitude)transform.position=before;
   if(species==Species.Dolphin){if(!swimStroke)swimStroke=GetComponentInChildren<ReefImportedAnimation>();if(swimStroke)swimStroke.MatchTravel(Vector3.Distance(before,transform.position)/Mathf.Max(dt,.001f),.7f);}
   ActualSpeed=Vector3.Distance(before,transform.position)/Mathf.Max(dt,.001f);navigation.RecordMovement(Vector3.Distance(before,transform.position),speed*dt,dt);
  }
  if(skin){skin.GetPropertyBlock(block);if(species==Species.Grouper){float effort=Mathf.Clamp01(ActualSpeed/.17f);grouperStroke+=dt*Mathf.PI*2*Mathf.Lerp(.12f,.65f,effort);block.SetFloat("_TailPhase",grouperStroke+phase);block.SetFloat("_TailAmplitude",Mathf.Lerp(.008f,.03f,effort));}else block.SetFloat("_TailPhase",clock*3.4f+phase);skin.SetPropertyBlock(block);}
 }
}
}
