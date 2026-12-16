using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
public static class ReefContactRevision {
 public static void Run(){ReefRoundParticles.Apply();ReefCoralGrounding.Run();Debug.Log("CONTACT_REVISION PASSED");}
 public static void Diagnose(){
 EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");Directory.CreateDirectory("Renders/ContactRevision");
 var roots=UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(f=>f.sharedMesh).Select(f=>PrefabUtility.GetNearestPrefabInstanceRoot(f.gameObject)).Where(g=>g&&PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(g).StartsWith("Assets/UnderwaterArt/upated Models/Corals/")).Distinct().GroupBy(g=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(g));
 var camera=Camera.main;camera.stereoTargetEye=StereoTargetEyeMask.None;camera.farClipPlane=40;camera.nearClipPlane=.01f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.1f,.2f,.25f);RenderSettings.fog=false;
 var light=new GameObject("Inspection light").AddComponent<Light>();light.type=LightType.Directional;light.intensity=2;light.transform.rotation=Quaternion.Euler(40,-30,0);
 foreach(var group in roots){var g=UnityEngine.Object.Instantiate(group.First());g.transform.position=new Vector3(1000,0,0);var p=g.GetComponentsInChildren<MeshFilter>().Where(f=>f.sharedMesh).SelectMany(f=>f.sharedMesh.vertices.Select(f.transform.TransformPoint)).ToArray();var b=new Bounds(p[0],Vector3.zero);foreach(var v in p)b.Encapsulate(v);
 string name=Path.GetFileNameWithoutExtension(group.Key);Debug.Log("CONTACT_MODEL "+name+" count="+group.Count()+" size="+b.size);
 for(int i=0;i<6;i++){float y=b.min.y+b.size.y*i*.1f;var band=p.Where(v=>v.y>=y&&v.y<y+b.size.y*.1f).ToArray();if(band.Length>0)Debug.Log("CONTACT_SLICE "+name+" fraction="+(i*.1f)+" width="+(band.Max(v=>v.x)-band.Min(v=>v.x))+" depth="+(band.Max(v=>v.z)-band.Min(v=>v.z)));}
 camera.transform.position=b.center+new Vector3(0,b.size.y*.15f,-b.size.magnitude*1.1f);camera.transform.LookAt(b.center);ReefCorrectionAudit.Capture(camera,"Renders/ContactRevision/"+name+".png");UnityEngine.Object.DestroyImmediate(g);}
 foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.name.StartsWith("Rocks_")).Take(5))foreach(var m in r.sharedMaterials)Debug.Log("CONTACT_ROCK "+r.name+" material="+AssetDatabase.GetAssetPath(m)+" texture="+AssetDatabase.GetAssetPath(m.mainTexture));
 Debug.Log("CONTACT_DIAGNOSE PASSED");
 }
}
}
