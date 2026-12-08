using UnityEngine;
namespace Underwater {
// Render-only levels share the actor, skeleton, animation clock and material.
// Unity selects at most two adjacent meshes, only inside a spatial fade band.
[DefaultExecutionOrder(11000)]
public sealed class ReefFishDetail:MonoBehaviour {
 public Mesh full,medium,distant;public float closeDistance=8;
 public Renderer[] renderLevels;public LODGroup Group{get;private set;}
 Renderer source;SkinnedMeshRenderer skin;MaterialPropertyBlock block;int shapeCount;
 public void ConfigureRenderers(){
  source=GetComponent<Renderer>();skin=source as SkinnedMeshRenderer;
  if(!source||!full||!medium||!distant)return;
  if(renderLevels==null||renderLevels.Length!=3){renderLevels=new Renderer[3];renderLevels[0]=source;for(int i=1;i<3;i++){
   var child=new GameObject("Marine LOD "+i);child.layer=gameObject.layer;child.transform.SetParent(transform,false);Mesh mesh=i==1?medium:distant;
   Renderer renderer;if(skin){var s=child.AddComponent<SkinnedMeshRenderer>();s.sharedMesh=mesh;s.bones=skin.bones;s.rootBone=skin.rootBone;s.localBounds=skin.localBounds;s.quality=skin.quality;s.updateWhenOffscreen=false;renderer=s;}else{child.AddComponent<MeshFilter>().sharedMesh=mesh;renderer=child.AddComponent<MeshRenderer>();}
   renderer.sharedMaterials=source.sharedMaterials;renderer.shadowCastingMode=source.shadowCastingMode;renderer.receiveShadows=source.receiveShadows;renderer.lightProbeUsage=source.lightProbeUsage;renderer.reflectionProbeUsage=source.reflectionProbeUsage;renderer.allowOcclusionWhenDynamic=source.allowOcclusionWhenDynamic;renderLevels[i]=renderer;
  }}
  Group=GetComponent<LODGroup>();if(!Group)Group=gameObject.AddComponent<LODGroup>();Group.SetLODs(new[]{new LOD(.2f,new[]{renderLevels[0]}),new LOD(.08f,new[]{renderLevels[1]}),new LOD(.005f,new[]{renderLevels[2]})});Group.RecalculateBounds();
  var stable=GetComponent<ReefStableLod>();if(!stable)stable=gameObject.AddComponent<ReefStableLod>();stable.detailDistances=new Vector3(closeDistance,closeDistance*2.5f,Mathf.Max(65,closeDistance*5));ReefStableLod.ConfigureCoral(Group);
 }
 void Awake(){if(renderLevels==null||renderLevels.Length!=3)ConfigureRenderers();source=GetComponent<Renderer>();skin=source as SkinnedMeshRenderer;Group=GetComponent<LODGroup>();block=new MaterialPropertyBlock();shapeCount=skin&&skin.sharedMesh?skin.sharedMesh.blendShapeCount:0;}
 void LateUpdate(){if(!source||renderLevels==null)return;
  // Swim phase/property blocks are written on the original renderer. Copy them
  // after animation without creating an Animator or sampling a second clock.
  source.GetPropertyBlock(block);for(int i=1;i<renderLevels.Length;i++){var r=renderLevels[i];if(!r)continue;r.SetPropertyBlock(block);if(skin&&r is SkinnedMeshRenderer s)for(int shape=0;shape<shapeCount;shape++)s.SetBlendShapeWeight(shape,skin.GetBlendShapeWeight(shape));}
 }
 // Editor captures can request full detail. Runtime never swaps sharedMesh.
 public void Select(Vector3 viewer,bool held=false){if(!Group)Group=GetComponent<LODGroup>();if(Group&&!Application.isPlaying)Group.ForceLOD(held?0:-1);}
}
}
