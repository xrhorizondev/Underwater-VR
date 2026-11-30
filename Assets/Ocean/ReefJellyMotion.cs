using UnityEngine;
namespace Underwater {
// All jelly pieces deform around the same local origin and pulse phase.
public sealed class ReefJellyMotion:MonoBehaviour {
 public void Initialize(){var drift=GetComponent<JellyDrift>();if(drift)drift.Initialize();var block=new MaterialPropertyBlock();foreach(var renderer in GetComponentsInChildren<MeshRenderer>()){
  if(!renderer.sharedMaterial||renderer.sharedMaterial.shader.name!="Underwater/Translucent Jelly Tissue")continue;
  renderer.GetPropertyBlock(block);block.SetVector("_TissueOffset",renderer.transform.localPosition);block.SetFloat("_JellyPhase",drift?drift.AnimationPhase*Mathf.PI*2:transform.position.x);block.SetFloat("_JellyRate",drift?drift.AnimationRate:1);renderer.SetPropertyBlock(block);
 }}
 void Start(){Initialize();}
}
}
