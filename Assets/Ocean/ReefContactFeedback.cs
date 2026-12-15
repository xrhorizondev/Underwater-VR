using UnityEngine;

namespace Underwater {
public sealed class ReefContactFeedback : MonoBehaviour {
 MeshRenderer overlay;Material material;Mesh mesh;float remaining;
 void Awake(){
  var shader=Shader.Find("Universal Render Pipeline/Unlit");if(!shader)return;
  var template=Resources.Load<Material>("UrpContactFeedback");material=template?new Material(template):new Material(shader);material.enableInstancing=true;ReefUrpMaterials.Surface(material,true,false);material.SetFloat("_Cull",0);
  mesh=new Mesh{name="Stereo caution edge"};
  mesh.vertices=new[]{new Vector3(-1,-1,0),new Vector3(1,-1,0),new Vector3(1,1,0),new Vector3(-1,1,0),new Vector3(-.86f,-.86f,0),new Vector3(.86f,-.86f,0),new Vector3(.86f,.86f,0),new Vector3(-.86f,.86f,0)};
  mesh.triangles=new[]{0,1,5,0,5,4,1,2,6,1,6,5,2,3,7,2,7,6,3,0,4,3,4,7};mesh.bounds=new Bounds(Vector3.zero,Vector3.one*4);
  var quad=new GameObject("Brief contact edge");quad.transform.SetParent(transform,false);quad.transform.localPosition=Vector3.forward*.2f;
  quad.AddComponent<MeshFilter>().sharedMesh=mesh;overlay=quad.AddComponent<MeshRenderer>();overlay.sharedMaterial=material;
  overlay.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;overlay.receiveShadows=false;overlay.enabled=false;
 }
 public void Pulse(){if(overlay){remaining=.22f;material.color=new Color(.9f,.025f,.015f,.32f);overlay.enabled=true;}}
 void LateUpdate(){if(!overlay||remaining<=0)return;remaining=Mathf.Max(0,remaining-Time.unscaledDeltaTime);var camera=GetComponentInParent<Camera>();if(camera){float height=.2f*Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad);overlay.transform.localScale=new Vector3(height*camera.aspect,height,1);}material.color=new Color(.9f,.025f,.015f,remaining/.22f*.32f);if(remaining<=0)overlay.enabled=false;}
 void OnDisable(){remaining=0;if(overlay)overlay.enabled=false;}
 void OnDestroy(){if(mesh)Destroy(mesh);if(material)Destroy(material);}
}
}
