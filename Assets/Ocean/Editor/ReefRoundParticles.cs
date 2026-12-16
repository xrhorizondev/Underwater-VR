using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace Underwater.Editor {
// Texture alpha keeps stock URP particle fog/stereo support and removes quad corners.
public static class ReefRoundParticles {
 public static void Apply(){
 const string path="Assets/Ocean/Resources/AmbientBubble.png";
 var texture=new Texture2D(128,128,TextureFormat.RGBA32,false);
 for(int y=0;y<128;y++)for(int x=0;x<128;x++){
 float u=(x+.5f)/64-1,v=(y+.5f)/64-1,r=Mathf.Sqrt(u*u+v*v);
 float edge=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.91f,.99f,r)),rim=Mathf.Exp(-Mathf.Pow((r-.79f)/.10f,2));
 float glint=Mathf.Exp(-((u+.36f)*(u+.36f)+(v-.46f)*(v-.46f))/.018f);
 texture.SetPixel(x,y,new Color(.82f,.95f,1,edge*(.10f+.68f*rim+.22f*glint)));
 }
 texture.Apply();if(texture.GetPixel(3,3).a!=0||texture.GetPixel(113,64).a<.5f||texture.GetPixel(64,64).a>.2f)throw new Exception("Bubble alpha mask invalid");File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
 var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.alphaSource=TextureImporterAlphaSource.FromInput;importer.alphaIsTransparency=true;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;importer.mipmapEnabled=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
 var loaded=AssetDatabase.LoadAssetAtPath<Texture2D>(path);var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/UnderwaterArt/Materials/MarineSnow.mat");if(!material)throw new Exception("Ambient particle material missing");
 material.color=new Color(.7f,.9f,1,.55f);material.SetTexture("_BaseMap",loaded);material.SetTexture("_MainTex",loaded);ReefUrpMaterials.Surface(material,true,false);material.DisableKeyword("_ALPHAPREMULTIPLY_ON");EditorUtility.SetDirty(material);AssetDatabase.SaveAssets();
 // Render the real material against black: corners must be transparent, rim visible.
 var target=RenderTexture.GetTemporary(128,128,24);var old=RenderTexture.active;
 var camera=new GameObject("Circular particle inspection").AddComponent<Camera>();camera.transform.position=new Vector3(1000,0,-2);camera.orthographic=true;camera.orthographicSize=1;camera.aspect=1;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;camera.cullingMask=1<<31;camera.targetTexture=target;
 var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);quad.layer=31;quad.transform.position=new Vector3(1000,0,0);quad.transform.localScale=Vector3.one*2;quad.GetComponent<Renderer>().sharedMaterial=material;
 bool fog=RenderSettings.fog;RenderSettings.fog=false;camera.Render();RenderSettings.fog=fog;RenderTexture.active=target;
 var read=new Texture2D(128,128,TextureFormat.RGB24,false);read.ReadPixels(new Rect(0,0,128,128),0,0);read.Apply();Directory.CreateDirectory("Renders/ContactRevision");File.WriteAllBytes("Renders/ContactRevision/Bubble.png",read.EncodeToPNG());
 if(Mathf.Abs(read.GetPixel(3,3).grayscale-read.GetPixel(124,124).grayscale)>.01f||read.GetPixel(113,64).grayscale-read.GetPixel(3,3).grayscale<.003f)throw new Exception("Circular particle render failed corners="+read.GetPixel(3,3)+" rim="+read.GetPixel(113,64));
 UnityEngine.Object.DestroyImmediate(quad);UnityEngine.Object.DestroyImmediate(camera.gameObject);RenderTexture.active=old;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.DestroyImmediate(read);Debug.Log("ROUND_PARTICLES PASSED: transparent corners and visible circular rim; stock URP shader");
 }
}
}




