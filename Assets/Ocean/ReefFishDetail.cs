using UnityEngine;
namespace Underwater {
// Android build-only geometry levels. The renderer, material blocks and colliders stay intact.
public sealed class ReefFishDetail:MonoBehaviour {
 public Mesh full,medium,distant;public float closeDistance=2.2f;MeshFilter filter;SkinnedMeshRenderer skin;SeaLife life;float nextCheck;int level=-1;bool ready;
 public void Select(Vector3 viewer,bool held=false){if(!ready){ready=true;filter=GetComponent<MeshFilter>();skin=GetComponent<SkinnedMeshRenderer>();life=GetComponentInParent<SeaLife>();}float distance=Vector3.Distance(viewer,transform.position);int wanted=held||distance<closeDistance?0:distance<closeDistance*3?1:2;if(!held&&level>=0&&wanted!=level){float boundary=closeDistance*(Mathf.Min(wanted,level)==0?1:3);if(wanted>level&&distance<boundary*1.1f||wanted<level&&distance>boundary*.9f)return;}level=wanted;var target=level==0?full:level==1?medium:distant;if(filter&&filter.sharedMesh!=target)filter.sharedMesh=target;else if(skin&&skin.sharedMesh!=target)skin.sharedMesh=target;}
 void Update(){var d=Diver.Instance;if(!d||!d.Head)return;bool held=life&&life.IsHeld;if(!held&&Time.time<nextCheck)return;nextCheck=Time.time+.18f;Select(d.Head.position,held);}
}
}
