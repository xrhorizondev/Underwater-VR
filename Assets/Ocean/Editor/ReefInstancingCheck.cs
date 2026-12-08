using System;using System.IO;using System.Linq;using UnityEngine;using UnityEngine.Rendering;using UnityEditor;using UnityEditor.SceneManagement;
namespace Underwater.Editor {
public static class ReefInstancingCheck {
 public static void Run(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");var fish=UnityEngine.Object.FindObjectsByType<FishAgent>(FindObjectsSortMode.None).First(f=>f.GetComponent<MeshFilter>());var mesh=fish.GetComponent<MeshFilter>().sharedMesh;
  EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=Color.white;Shader.SetGlobalFloat("_ReefLight",1);
  var shader=Shader.Find("Underwater/Living Fish Skin");if(ShaderUtil.ShaderHasError(shader))throw new Exception("Instancing shader failed");var material=new Material(shader){enableInstancing=true};
  var camera=new GameObject("Instanced fish camera").AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=1.2f;camera.aspect=1;camera.transform.position=new Vector3(0,3,0);camera.transform.LookAt(Vector3.zero,Vector3.forward);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;camera.allowHDR=false;camera.allowMSAA=true;
  var rt=new RenderTexture(256,256,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear){antiAliasing=4};camera.targetTexture=rt;var texture=new Texture2D(256,256,TextureFormat.RGB24,false,true);
  var commands=new CommandBuffer{name="Independent swim phases"};camera.AddCommandBuffer(CameraEvent.BeforeForwardOpaque,commands);var properties=new MaterialPropertyBlock();properties.SetFloatArray("_TailAmplitude",new[]{.18f,.18f});properties.SetFloatArray("_TurnBend",new[]{0f,0f});var matrices=new[]{Matrix4x4.TRS(new Vector3(-.6f,0,0),Quaternion.identity,Vector3.one),Matrix4x4.TRS(new Vector3(.6f,0,0),Quaternion.identity,Vector3.one)};
  int same=Render(0),different=Render(Mathf.PI*.5f);if(different<same+24)throw new Exception("Instanced fish did not retain independent swim phases: "+same+" / "+different);
  Directory.CreateDirectory("Renders/LodReview");File.WriteAllBytes("Renders/LodReview/Instancing.png",texture.EncodeToPNG());File.WriteAllText("Renders/LodReview/Instancing.txt",$"PASS actual GPU-instanced draw, same shared mesh/material. Identical-phase silhouette difference={same} pixels; independent-phase difference={different} pixels. Swim properties remain independent within one instanced draw.\n");Debug.Log("LOD_INSTANCING_RENDER_PASS same="+same+" independent="+different);
  int Render(float phase){properties.SetFloatArray("_TailPhase",new[]{0f,phase});commands.Clear();commands.DrawMeshInstanced(mesh,0,material,0,matrices,2,properties);camera.Render();var old=RenderTexture.active;RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,256,256),0,0);texture.Apply();RenderTexture.active=old;int difference=0;var pixels=texture.GetPixels();for(int y=0;y<256;y++)for(int x=0;x<128;x++){Color a=pixels[y*256+x],b=pixels[y*256+x+128];if((a.maxColorComponent>.02f)!=(b.maxColorComponent>.02f))difference++;}return difference;}
 }
}
}
