using System;
using UnityEngine;
namespace Underwater.Editor {
public static class LumenMovementValidation {
 public static void Run(){
  CompanionFlowValidation.RunMotionOnly();
  foreach(float dt in new[]{1f/30,1f/72}){
   var anchor=new Vector3(1000,-20,1000);
   var fish=new GameObject("Lumen steering regression");
   var obstacles=new GameObject[3];
   var walls=new GameObject[2];
   try{
    fish.transform.position=anchor-Vector3.forward*2.2f;
    fish.AddComponent<ReefSphereBody>().radius=.2f;
    var space=fish.AddComponent<ReefAnimalSpace>();space.envelope=new Bounds(Vector3.zero,new Vector3(.4f,.4f,.8f));
    var follower=fish.AddComponent<ReefFishFollower>();
    for(float t=0;t<35;t+=dt)follower.Step(dt,anchor+Vector3.right*(Mathf.Sin(t*3)*.08f),Vector3.forward,anchor);
    if(Vector3.Dot(fish.transform.position-anchor,Vector3.forward)<1.3f)throw new Exception("Head sway front hover failed: offset="+(fish.transform.position-anchor)+" forward="+fish.transform.forward);
    for(float t=0;t<16;t+=dt)follower.Step(dt,anchor,Quaternion.Euler(0,t*22.5f,0)*Vector3.forward,anchor);
    for(float t=0;t<25;t+=dt)follower.Step(dt,anchor,Vector3.forward,anchor);
    if(Vector3.Dot(fish.transform.position-anchor,Vector3.forward)<1.3f)throw new Exception("Full stationary head turn failed to settle");
    for(int cycle=0;cycle<8;cycle++){
     for(float t=0;t<2;t+=dt){anchor+=Vector3.forward*.65f*dt;follower.Step(dt,anchor,Vector3.forward,anchor);}
     for(float t=0;t<2;t+=dt)follower.Step(dt,anchor,Vector3.forward,anchor);
    }
    foreach(var direction in new[]{Vector3.back,Vector3.left,Vector3.right,Vector3.forward}){
     foreach(float speed in new[]{.25f,1.4f}){
      for(float t=0;t<35;t+=dt){anchor+=direction*speed*dt;follower.Step(dt,anchor,Vector3.forward,anchor);}
      if(Vector3.Dot(fish.transform.position-anchor,direction)>-.7f||Vector3.Distance(fish.transform.position,anchor)>6)throw new Exception("Directional follow failed: "+direction+" speed="+speed+" offset="+(fish.transform.position-anchor));
      for(float t=0;t<25;t+=dt)follower.Step(dt,anchor,Vector3.forward,anchor);
     }
    }
    // Return to the fixture origin without moving the actor instantaneously.
    anchor=new Vector3(1000,-20,1000);
    for(float t=0;t<300;t+=dt)follower.Step(dt,anchor,Vector3.forward,anchor);
    // Block the direct return path with several moving jelly-sized envelopes.
    for(int i=0;i<3;i++){
     obstacles[i]=new GameObject("Moving jelly envelope "+i);
     obstacles[i].transform.position=anchor+new Vector3((i-1)*1.1f,0,4);
     obstacles[i].AddComponent<ReefAnimalSpace>().envelope=new Bounds(Vector3.zero,new Vector3(.8f,1.4f,.8f));
    }
    for(int i=0;i<2;i++){
     walls[i]=GameObject.CreatePrimitive(PrimitiveType.Cube);walls[i].name="Narrow reef passage";walls[i].layer=8;
     walls[i].transform.position=anchor+new Vector3(i==0?-1.2f:1.2f,0,16);walls[i].transform.localScale=new Vector3(.2f,4,14);
    }
    Physics.SyncTransforms();
    float stalled=0,longestStall=0,travel=0;
    for(float t=0;t<75;t+=dt){
     anchor+=Vector3.forward*.45f*dt;
     for(int i=0;i<3;i++){var p=obstacles[i].transform.position;p.x=1000+(i-1)*1.1f+Mathf.Sin(t*.3f)*.25f;obstacles[i].transform.position=p;obstacles[i].GetComponent<ReefAnimalSpace>().RefreshPose();}
     var before=fish.transform.position;follower.Step(dt,anchor,Vector3.forward,anchor);
     float step=Vector3.Distance(before,fish.transform.position);travel+=step;
     stalled=step<.01f*dt?stalled+dt:0;longestStall=Mathf.Max(longestStall,stalled);
     if(step>1.5f*dt+.0002f)throw new Exception("Escape exceeded travel budget");
     if(!fish.GetComponent<ReefSphereBody>().Clear(fish.transform.position))throw new Exception("Narrow passage scenery overlap");
    }
    if(travel<20||longestStall>5||Vector3.Distance(fish.transform.position,anchor)>6)throw new Exception("Moving jelly recovery failed: travel="+travel+" stall="+longestStall+" gap="+Vector3.Distance(fish.transform.position,anchor));
    Debug.Log("LUMEN_MOVEMENT_VALIDATED hz="+1/dt+" headSway=true movingJellyEnvelopes=3 travel="+travel+" longestStall="+longestStall);
   }finally{foreach(var item in obstacles)if(item)UnityEngine.Object.DestroyImmediate(item);foreach(var item in walls)if(item)UnityEngine.Object.DestroyImmediate(item);UnityEngine.Object.DestroyImmediate(fish);}
  }
 }
}
}
