using UnityEngine;
using UnityEngine.XR;
namespace Underwater {
public class Diver:MonoBehaviour {
 ScubaGlove leftGlove,rightGlove;sealed class GrabState { public SeaLife fish; public bool down,spent; }
 readonly GrabState rightGrab=new GrabState(),leftGrab=new GrabState();SeaLife[] lifeCache;ReefAtmosphere atmosphereCache;DiverCollisionMotor motor;public static Diver Instance;public Transform Head{get;private set;} public int Zone{get;private set;}
 ReefContactFeedback contactFeedback;float nextCaution,nextContact;
 public bool MenuOpen=>menu;
 public bool GrabRequested {get;private set;}
 bool headingAligned,spawnAligned;Vector3 startingEye;readonly System.Collections.Generic.List<XRInputSubsystem> trackingSystems=new System.Collections.Generic.List<XRInputSubsystem>();
 public Vector3 controllerHandPosition=Vector3.zero;
 public Vector3 controllerHandRotation=Vector3.zero;
 bool handFitMode,previousHandFitToggle;
 public bool showDiverBody=false,showMaskRim=false;
 public Vector3 LeftPalm=>leftGlove?leftGlove.PalmPosition:transform.position;
 public Vector3 RightPalm=>rightGlove?rightGlove.PalmPosition:transform.position;
 public Vector3 LeftFingertip=>leftGlove?leftGlove.FingertipPosition:LeftPalm;
 public Vector3 RightFingertip=>rightGlove?rightGlove.FingertipPosition:RightPalm;
 public bool VoicePlaying=>voice&&voice.isPlaying;
 public bool ShowCreatureFacts=true;bool previousFactToggle;public bool currentAssist=true,consequences=true;Transform left,right;Vector3 velocity,previousLeft,previousRight;float idle,captionUntil;string caption="";int menuZone;float nextMenuStep;bool previousBack,previousMenuSelect;bool menu=true,previousMenu,previousTeleport,xrStarted;float yaw,pitch;AudioSource voice;Camera cam;TextMesh headsetCaption;
 void Start(){lifeCache=FindObjectsByType<SeaLife>(FindObjectsSortMode.None);atmosphereCache=FindFirstObjectByType<ReefAtmosphere>();Instance=this;Head=transform.Find("Head");startingEye=Head.position;motor=GetComponent<DiverCollisionMotor>();if(!motor)motor=gameObject.AddComponent<DiverCollisionMotor>();motor.Initialize();cam=Head.GetComponent<Camera>();voice=Head.gameObject.AddComponent<AudioSource>();voice.spatialBlend=0;
 if(PlayerPrefs.GetInt("DiveHandFitVersion",0)!=5){controllerHandPosition=Vector3.zero;controllerHandRotation=Vector3.zero;}else controllerHandPosition=new Vector3(PlayerPrefs.GetFloat("DiveHandX",controllerHandPosition.x),PlayerPrefs.GetFloat("DiveHandY",controllerHandPosition.y),PlayerPrefs.GetFloat("DiveHandZ",controllerHandPosition.z));if(PlayerPrefs.GetInt("DiveHandFitVersion",0)==5)controllerHandRotation=new Vector3(PlayerPrefs.GetFloat("DiveHandPitch",controllerHandRotation.x),PlayerPrefs.GetFloat("DiveHandYaw",controllerHandRotation.y),PlayerPrefs.GetFloat("DiveHandRoll",controllerHandRotation.z));
 leftGlove=ScubaGlove.Create(transform,true);rightGlove=ScubaGlove.Create(transform,false);left=leftGlove.transform;right=rightGlove.transform;leftGlove.SetControllerFit(controllerHandPosition,controllerHandRotation,true);rightGlove.SetControllerFit(controllerHandPosition,controllerHandRotation,false);
 // The player rig renders only tracked hands; no torso, straps or mask.
 var text=new GameObject("Diver caution caption");text.transform.SetParent(Head,false);text.transform.localPosition=new(0,-.2f,1);headsetCaption=text.AddComponent<TextMesh>();headsetCaption.anchor=TextAnchor.MiddleCenter;headsetCaption.alignment=TextAlignment.Center;headsetCaption.characterSize=.012f;headsetCaption.fontSize=48;
 contactFeedback=Head.gameObject.AddComponent<ReefContactFeedback>();CreateAmbience();gameObject.AddComponent<ReefSoundscape>();if(!GetComponent<DiverImmersion>())gameObject.AddComponent<DiverImmersion>();if(!GetComponent<DiverBubbles>())gameObject.AddComponent<DiverBubbles>();if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--smoke")>=0)StartCoroutine(Smoke()); }
 System.Collections.IEnumerator Smoke(){Application.runInBackground=true;menu=false;yield return new WaitForSeconds(2);Debug.Log("SMOKE: habitats=8 creatures="+FindObjectsByType<SeaLife>(FindObjectsSortMode.None).Length+" teleports="+FindObjectsByType<TeleportShell>(FindObjectsSortMode.None).Length);var rt=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath,"../RuntimePreview.png"),tex.EncodeToPNG());cam.targetTexture=null;RenderTexture.active=null;Destroy(rt);Destroy(tex);yield return new WaitForSeconds(1);Application.Quit();}
 void Update(){
 var l=InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);var r=InputDevices.GetDeviceAtXRNode(XRNode.RightHand);var h=InputDevices.GetDeviceAtXRNode(XRNode.Head);bool xr=h.isValid;
 if(xr){if(!xrStarted){xrStarted=true;menu=false;}if(h.TryGetFeatureValue(CommonUsages.devicePosition,out Vector3 hp))Head.localPosition=hp;if(h.TryGetFeatureValue(CommonUsages.deviceRotation,out Quaternion hr)){Head.localRotation=hr;AlignStartingHeading(h);}Track(l,left);Track(r,right);}
 else{if(Input.GetMouseButton(1)&&!menu){yaw+=Input.GetAxis("Mouse X")*2;pitch=Mathf.Clamp(pitch-Input.GetAxis("Mouse Y")*2,-80,80);Head.localRotation=Quaternion.Euler(pitch,yaw,0);}left.position=Head.TransformPoint(new(-.24f,-.22f,.5f));right.position=Head.TransformPoint(new(.24f,-.22f,.5f));}
 AnimateGlove(leftGlove,l,xr);AnimateGlove(rightGlove,r,xr);
 motor.TrackHead();Vector2 stick=Vector2.zero;l.TryGetFeatureValue(CommonUsages.primary2DAxis,out stick);Vector3 input=Head.forward*(stick.y+Input.GetAxisRaw("Vertical"))+Head.right*(stick.x+Input.GetAxisRaw("Horizontal"));
 input+=Vector3.up*((Input.GetKey(KeyCode.E)?1:0)-(Input.GetKey(KeyCode.Q)?1:0));
 if(xr&&l.TryGetFeatureValue(CommonUsages.gripButton,out bool paddle)&&paddle&&r.TryGetFeatureValue(CommonUsages.gripButton,out bool rightPaddle)&&rightPaddle&&!leftGrab.fish&&!rightGrab.fish&&!NearScoopTarget()){Vector3 delta=(left.localPosition-previousLeft)+(right.localPosition-previousRight);input-=transform.TransformDirection(delta)*15;}
 previousLeft=left.localPosition;previousRight=right.localPosition;
 if(menu){input=Vector3.zero;velocity=Vector3.zero;}bool active=input.sqrMagnitude>.005f;idle=active?0:idle+Time.deltaTime;
 Vector3 target=Vector3.ClampMagnitude(input,1)*1.4f;if(currentAssist&&idle>20&&!menu&&(Zone==4||Zone==6))target=Head.forward*.08f;
 velocity=Vector3.MoveTowards(velocity,target,Time.deltaTime*.65f);velocity=motor.Move(velocity*Time.deltaTime)/Mathf.Max(Time.deltaTime,.0001f);
 
 float nearest=float.MaxValue;for(int i=0;i<8;i++){float d=Vector3.Distance(transform.position,OceanWorld.Centers[i]);if(d<nearest){nearest=d;Zone=i;}}
 if(!atmosphereCache){Color water=Zone==4?new Color(.008f,.025f,.045f):Zone==3?new Color(.025f,.08f,.13f):new Color(.035f,.27f,.34f);RenderSettings.fogColor=Color.Lerp(RenderSettings.fogColor,water,Time.deltaTime);cam.backgroundColor=RenderSettings.fogColor;RenderSettings.fogDensity=Mathf.Lerp(RenderSettings.fogDensity,Zone==4?.085f:Zone==3?.055f:.032f,Time.deltaTime);RenderSettings.ambientLight=Color.Lerp(RenderSettings.ambientLight,Zone==4?new Color(.045f,.07f,.1f):Zone==3?new Color(.1f,.16f,.2f):new Color(.4f,.5f,.53f),Time.deltaTime);
 }
 bool menuPressed=l.TryGetFeatureValue(CommonUsages.menuButton,out bool mb)&&mb;
 if(Input.GetKeyDown(KeyCode.Escape)||menuPressed&&!previousMenu)SetMenu(!menu);previousMenu=menuPressed;
 bool teleportPressed=r.TryGetFeatureValue(CommonUsages.primaryButton,out bool tp)&&tp;
 if(!menu&&(Input.GetKeyDown(KeyCode.T)||teleportPressed&&!previousTeleport))TeleportRay();previousTeleport=teleportPressed;
 bool handFitToggle=l.TryGetFeatureValue(CommonUsages.primaryButton,out bool fitButton)&&fitButton;if(xr&&menu&&handFitToggle&&!previousHandFitToggle)handFitMode=!handFitMode;previousHandFitToggle=handFitToggle;
  bool fitting=xr&&menu&&(handFitMode||r.TryGetFeatureValue(CommonUsages.triggerButton,out bool fitTrigger)&&fitTrigger&&l.TryGetFeatureValue(CommonUsages.gripButton,out bool fitLeft)&&fitLeft&&r.TryGetFeatureValue(CommonUsages.gripButton,out bool fitRight)&&fitRight);
 if(fitting)AdjustHandFit(l,r);
  if(xr&&menu&&!fitting){r.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 choice);if(Mathf.Abs(choice.y)>.65f&&Time.unscaledTime>nextMenuStep){menuZone=(menuZone+(choice.y<0?1:7))%8;nextMenuStep=Time.unscaledTime+.3f;}if(teleportPressed&&!previousMenuSelect){if(motor.TryTeleport(OceanWorld.Centers[menuZone]))SetMenu(false);else Say("That landing spot is obstructed.",null);}}
 previousMenuSelect=teleportPressed;
 bool factToggle=r.TryGetFeatureValue(CommonUsages.secondaryButton,out bool factButton)&&factButton;if(fitting&&factToggle&&!previousFactToggle){controllerHandPosition=Vector3.zero;controllerHandRotation=Vector3.zero;ApplyHandFit();}else if(menu&&!fitting&&(factToggle&&!previousFactToggle||Input.GetKeyDown(KeyCode.I)))ShowCreatureFacts=!ShowCreatureFacts;previousFactToggle=factToggle;
 bool back=l.TryGetFeatureValue(CommonUsages.secondaryButton,out bool backDown)&&backDown;if(back&&!previousBack&&menu)SetMenu(false);previousBack=back;
 headsetCaption.text=xr&&menu?"HABITATS\n"+OceanWorld.Names[menuZone]+"\nRight stick: select | A: dive\nY / left menu: back\nB: creature facts "+(ShowCreatureFacts?"on":"off"):xr&&Time.time<captionUntil?caption:"";
 if(xr&&menu)headsetCaption.text+="\nX: fit hands";
 if(fitting)headsetCaption.text="HAND FIT\nRight stick: height / reach\nLeft trigger + right stick: width\nLeft stick: pitch / yaw\nRight trigger + left stick: roll\nB: reset | X: done | Y: save and resume";
 bool grab=!menu&&(Input.GetMouseButton(0)||r.TryGetFeatureValue(CommonUsages.gripButton,out bool grip)&&grip);
 bool leftGrip=!menu&&l.TryGetFeatureValue(CommonUsages.gripButton,out bool lg)&&lg;
 GrabRequested=grab||leftGrip;UpdateGrab(grab,rightGlove.GripAnchor,lifeCache);UpdateLeftGrab(leftGrip,leftGlove.GripAnchor,lifeCache);
 leftGlove.SetContactFish(rightGrab.fish);rightGlove.SetContactFish(leftGrab.fish);

 }
 void SetMenu(bool open){if(!open){PlayerPrefs.SetInt("DiveHandFitVersion",5);PlayerPrefs.SetFloat("DiveHandX",controllerHandPosition.x);PlayerPrefs.SetFloat("DiveHandY",controllerHandPosition.y);PlayerPrefs.SetFloat("DiveHandZ",controllerHandPosition.z);PlayerPrefs.SetFloat("DiveHandPitch",controllerHandRotation.x);PlayerPrefs.SetFloat("DiveHandYaw",controllerHandRotation.y);PlayerPrefs.SetFloat("DiveHandRoll",controllerHandRotation.z);PlayerPrefs.Save();handFitMode=false;}menu=open;velocity=Vector3.zero;ReleaseGrab();GetComponent<ReefSoundscape>()?.Cue(false);}
 bool NearScoopTarget(){foreach(var f in lifeCache){if(!f||!f.grabbable||f.danger||f.observationOnly)continue;if(Mathf.Min((f.transform.position-LeftPalm).sqrMagnitude,(f.transform.position-RightPalm).sqrMagnitude)<.65f*.65f)return true;}return false;}
 void AdjustHandFit(InputDevice l,InputDevice r){
  r.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 move);l.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 angle);
  if(move.magnitude>.2f){controllerHandPosition.y=Mathf.Clamp(controllerHandPosition.y+move.y*Time.unscaledDeltaTime*.025f,-.08f,.08f);if(l.TryGetFeatureValue(CommonUsages.triggerButton,out bool width)&&width)controllerHandPosition.x=Mathf.Clamp(controllerHandPosition.x+move.x*Time.unscaledDeltaTime*.025f,-.08f,.08f);else controllerHandPosition.z=Mathf.Clamp(controllerHandPosition.z+move.x*Time.unscaledDeltaTime*.025f,-.08f,.08f);}
  if(angle.magnitude>.2f){controllerHandRotation.x=Mathf.Clamp(controllerHandRotation.x+angle.y*Time.unscaledDeltaTime*15,-45,45);if(r.TryGetFeatureValue(CommonUsages.triggerButton,out bool roll)&&roll)controllerHandRotation.z=Mathf.Clamp(controllerHandRotation.z+angle.x*Time.unscaledDeltaTime*15,-45,45);else controllerHandRotation.y=Mathf.Clamp(controllerHandRotation.y+angle.x*Time.unscaledDeltaTime*15,-30,30);}
  ApplyHandFit();
 }
 void ApplyHandFit(){
  leftGlove.SetControllerFit(controllerHandPosition,controllerHandRotation,true);rightGlove.SetControllerFit(controllerHandPosition,controllerHandRotation,false);
 }
 void AnimateGlove(ScubaGlove glove,InputDevice device,bool xr){device.TryGetFeatureValue(CommonUsages.trigger,out float trigger);device.TryGetFeatureValue(CommonUsages.grip,out float grip);if(!xr&&Input.GetMouseButton(0)){trigger=1;grip=1;}var fish=glove==rightGlove?rightGrab.fish:leftGrab.fish;glove.Animate(trigger,grip,Time.deltaTime,fish);}

 public void UpdateGrab(bool pressed,Transform hand,SeaLife[] candidates){UpdateHandGrab(rightGrab,pressed,hand,candidates);}
 public void UpdateLeftGrab(bool pressed,Transform hand,SeaLife[] candidates){UpdateHandGrab(leftGrab,pressed,hand,candidates);}
 void UpdateHandGrab(GrabState state,bool pressed,Transform hand,SeaLife[] candidates){
  if(!pressed||!hand||!hand.gameObject.activeInHierarchy){ReleaseHand(state);return;}state.down=true;if(state.spent)return;
  float nearest=.04f;SeaLife choice=null;
  foreach(var fish in candidates){
   if(!fish||!fish.isActiveAndEnabled||!fish.grabbable||fish.danger||fish.observationOnly||fish.IsHeld)continue;
   var touch=fish.GetComponent<FishTouchBody>();float distance=touch?touch.PalmDistance(hand.position):Vector3.Distance(fish.transform.position,hand.position);
   if(distance>=nearest)continue;nearest=distance;choice=fish;
  }
  if(choice){choice.Grab(hand);if(choice.IsHeld){state.fish=choice;state.spent=true;}}
 }
 void ReleaseHand(GrabState state){if(state.fish)state.fish.Release();state.fish=null;state.down=false;state.spent=false;}
 void ReleaseGrab(){ReleaseHand(leftGrab);ReleaseHand(rightGrab);}
 void OnEnable(){Application.onBeforeRender+=RefreshTrackedHands;SubsystemManager.GetSubsystems(trackingSystems);foreach(var system in trackingSystems)system.trackingOriginUpdated+=TrackingOriginUpdated;}
 void TrackingOriginUpdated(XRInputSubsystem system){headingAligned=false;}
 void AlignStartingHeading(InputDevice device){if(device.TryGetFeatureValue(CommonUsages.isTracked,out bool tracked)&&!tracked)return;if(!spawnAligned){if(!motor.TryPlaceStartingHead(startingEye))return;spawnAligned=true;velocity=Vector3.zero;}if(!headingAligned)headingAligned=motor.FaceHeading(Vector3.forward);}
 void RefreshTrackedHands(){
  if(!Head||!left||!right)return;var h=InputDevices.GetDeviceAtXRNode(XRNode.Head);if(!h.isValid)return;
  if(h.TryGetFeatureValue(CommonUsages.devicePosition,out Vector3 p))Head.localPosition=p;if(h.TryGetFeatureValue(CommonUsages.deviceRotation,out Quaternion q)){Head.localRotation=q;AlignStartingHeading(h);}
  Track(InputDevices.GetDeviceAtXRNode(XRNode.LeftHand),left);Track(InputDevices.GetDeviceAtXRNode(XRNode.RightHand),right);motor.TrackHead();
  float dt=Mathf.Min(Time.unscaledDeltaTime,.05f);if(leftGrab.fish)leftGrab.fish.StepHeld(dt,Time.time);if(rightGrab.fish)rightGrab.fish.StepHeld(dt,Time.time);
  // Contact vertices are in hand space: refresh after the final tracked pose,
  // not just LateUpdate, otherwise fast turns leave fingers one pose behind.
  leftGlove.ResolveContact();rightGlove.ResolveContact();
  motor.RefreshHeadComfort();
 }
 void OnDisable(){Application.onBeforeRender-=RefreshTrackedHands;foreach(var system in trackingSystems)system.trackingOriginUpdated-=TrackingOriginUpdated;trackingSystems.Clear();ReleaseGrab();} void Track(InputDevice d,Transform t){bool tracked=d.isValid&&(!d.TryGetFeatureValue(CommonUsages.isTracked,out bool isTracked)||isTracked);t.gameObject.SetActive(tracked);if(!tracked)return;if(d.TryGetFeatureValue(CommonUsages.devicePosition,out Vector3 p))t.localPosition=p;if(d.TryGetFeatureValue(CommonUsages.deviceRotation,out Quaternion q))t.localRotation=q;}
 public float DistanceToHands(Vector3 p)=>Mathf.Min(Vector3.Distance(LeftPalm,p),Vector3.Distance(RightPalm,p));
 public void Say(string text,AudioClip clip){caption=text;captionUntil=Time.time+3;if(clip)voice.PlayOneShot(clip);}
 public void NarrateCreature(AudioClip clip){if(clip&&voice)voice.PlayOneShot(clip);}
 public bool TryCaution(string text,AudioClip clip){if(menu||Time.time<nextCaution)return false;nextCaution=Time.time+Mathf.Max(3,clip?clip.length:0);Say(text,clip);return true;}
 public void Hurt(AudioClip clip,bool leftHand=false){if(!consequences||menu||Time.time<nextContact)return;nextContact=Time.time+1;if(voice)voice.Stop();contactFeedback?.Pulse();Say("Whoa.",clip);var device=InputDevices.GetDeviceAtXRNode(leftHand?XRNode.LeftHand:XRNode.RightHand);if(device.TryGetHapticCapabilities(out var capabilities)&&capabilities.supportsImpulse)device.SendHapticImpulse(0,.25f,.12f);}
 void TeleportRay(){if(Physics.Raycast(Head.position,Head.forward,out RaycastHit hit,12)&&hit.collider.GetComponent<TeleportShell>()){if(motor.TryTeleport(hit.point+Vector3.up*.15f)){velocity=Vector3.zero;GetComponent<ReefSoundscape>()?.Cue(true);}else Say("That landing spot is obstructed.",null);}}
 void CreateAmbience(){
  if(!Head.GetComponent<DiverBreathing>())Head.gameObject.AddComponent<DiverBreathing>();
 }
 void OnGUI(){
 if(UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.Head).isValid)return;
 if(Time.time<captionUntil)GUI.Box(new Rect(Screen.width/2-230,Screen.height-95,460,42),caption);
 if(!menu)return;GUILayout.BeginArea(new Rect(24,24,430,650),GUI.skin.box);GUILayout.Label("UNDERWATER EXPLORATION");GUILayout.Label(Namesafe());GUILayout.Space(10);GUILayout.Label("WASD swim • Q / E descend / ascend\nHold right mouse to look • Left mouse: scoop fish / touch moray\nT: gaze at a shell to teleport • Esc: menu\nVR: left stick swim • either grip: hold fish • both grips: paddle\nRight primary button: gaze teleport");if(GUILayout.Button("Back / Continue diving"))SetMenu(false);currentAssist=GUILayout.Toggle(currentAssist,"Gentle current after 20 seconds idle");consequences=GUILayout.Toggle(consequences,"Enable contact consequences");ShowCreatureFacts=GUILayout.Toggle(ShowCreatureFacts,"Optional creature facts and narration");GUILayout.Label("Explore a habitat");for(int i=0;i<8;i++){int zone=i;if(GUILayout.Button(OceanWorld.Names[i])){if(motor.TryTeleport(OceanWorld.Centers[zone])){velocity=Vector3.zero;menu=false;}else Say("That landing spot is obstructed.",null);}}GUILayout.EndArea();}
 string Namesafe()=>OceanWorld.Names[Zone];
}
}

