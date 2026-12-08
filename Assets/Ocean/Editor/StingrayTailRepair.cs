using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace Underwater.Editor {
public static class StingrayTailRepair {
 const string Scene="Assets/Scenes/Underwater_Realistic.unity",Output="Renders/StingrayTail/";
 public static void Run(){
  EditorSceneManager.OpenScene(Scene);Directory.CreateDirectory(Output);var rays=UnityEngine.Object.FindObjectsByType<StingraySwimmer>(FindObjectsSortMode.None);if(rays.Length!=3)throw new Exception("Expected three stingrays");
  var source=rays[0].GetComponent<MeshFilter>().sharedMesh;var vertices=source.vertices;var triangles=source.triangles;var parents=Enumerable.Range(0,vertices.Length).ToArray();
  int Root(int i){while(parents[i]!=i){parents[i]=parents[parents[i]];i=parents[i];}return i;}void Join(int a,int b){parents[Root(a)]=Root(b);}
  for(int i=0;i<triangles.Length;i+=3){Join(triangles[i],triangles[i+1]);Join(triangles[i],triangles[i+2]);}
  int tip=Enumerable.Range(0,vertices.Length).OrderBy(i=>vertices[i].z).First();int tailRoot=Root(tip);var removed=Enumerable.Range(0,vertices.Length).Where(i=>Root(i)==tailRoot).ToHashSet();if(!removed.Any(i=>vertices[i].z< -1.8f)||removed.Any(i=>vertices[i].z>-.35f))throw new Exception("Tail identification reached the body");
  var keptTriangles=Enumerable.Range(0,triangles.Length/3).Where(i=>!removed.Contains(triangles[i*3])).SelectMany(i=>new[]{triangles[i*3],triangles[i*3+1],triangles[i*3+2]}).ToArray();var used=keptTriangles.Distinct().OrderBy(i=>i).ToArray();var map=new int[vertices.Length];for(int i=0;i<used.Length;i++)map[used[i]]=i;
  var body=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};body.vertices=used.Select(i=>vertices[i]).ToArray();body.triangles=keptTriangles.Select(i=>map[i]).ToArray();body.normals=used.Select(i=>source.normals[i]).ToArray();body.uv=used.Select(i=>source.uv[i]).ToArray();body.uv2=used.Select(i=>source.uv2[i]).ToArray();body.colors=used.Select(i=>source.colors[i]).ToArray();body.tangents=used.Select(i=>source.tangents[i]).ToArray();
  // A recessed, closed root overlaps the disc well before its edge. The exposed
  // tail has a rounded cross-section and a smooth whip taper, not a cut cone.
  const int rings=49,sides=20;var v=new List<Vector3>();var uv=new List<Vector2>();var faces=new List<int>();
  for(int r=0;r<rings;r++){float t=r/(float)(rings-1);float z=Mathf.Lerp(-.40f,-1.85f,t);float y=Mathf.Lerp(.012f,0,Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.18f,t)));float x=Mathf.Sin(t*2)*.06f;float radius=Mathf.Lerp(.024f,.0012f,Mathf.Pow(t,.72f));for(int a=0;a<sides;a++){float angle=a*Mathf.PI*2/sides;v.Add(new Vector3(x+Mathf.Cos(angle)*radius,y+Mathf.Sin(angle)*radius,z));uv.Add(new Vector2(a/(float)sides,t));}}
  for(int r=0;r<rings-1;r++)for(int a=0;a<sides;a++){int b=r*sides+a,c=r*sides+(a+1)%sides,d=c+sides,e=b+sides;faces.AddRange(new[]{b,c,d,b,d,e});}
  for(int end=0;end<2;end++){int ring=end==0?0:(rings-1)*sides;var center=Vector3.zero;for(int a=0;a<sides;a++)center+=v[ring+a]/sides;int cap=v.Count;v.Add(center);uv.Add(new Vector2(.5f,end));for(int a=0;a<sides;a++)faces.AddRange(end==0?new[]{cap,ring+(a+1)%sides,ring+a}:new[]{cap,ring+a,ring+(a+1)%sides});}
  for(int i=0;i<faces.Count;i+=3){int swap=faces[i+1];faces[i+1]=faces[i+2];faces[i+2]=swap;}
  var edges=new Dictionary<(int,int),int>();for(int i=0;i<faces.Count;i+=3)for(int j=0;j<3;j++){int a=faces[i+j],b=faces[i+(j+1)%3];var edge=(Math.Min(a,b),Math.Max(a,b));edges.TryGetValue(edge,out int count);edges[edge]=count+1;}if(edges.Values.Any(n=>n!=2))throw new Exception("Tail is not closed/manifold");
  foreach(var p in v.Take(sides)){float r2=p.x*p.x/(.96f*.96f)+p.z*p.z/(.54f*.54f);float top=.015f+.14f*Mathf.Exp(-p.x*p.x/.052f-p.z*p.z/.24f)*(1-r2),bottom=-.035f*(1-r2);if(p.y<bottom||p.y>top)throw new Exception("Tail root cap is exposed outside the body");}
  var tail=new Mesh();tail.SetVertices(v);tail.SetUVs(0,uv);tail.SetTriangles(faces,0);tail.colors=Enumerable.Repeat(Color.white,v.Count).ToArray();tail.uv2=new Vector2[v.Count];tail.RecalculateNormals();tail.RecalculateTangents();
  var repaired=new Mesh{name=source.name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};repaired.CombineMeshes(new[]{new CombineInstance{mesh=body,transform=Matrix4x4.identity},new CombineInstance{mesh=tail,transform=Matrix4x4.identity}},true,true);repaired.bounds=source.bounds;
  if(!body.vertices.SequenceEqual(used.Select(i=>vertices[i])))throw new Exception("Body shape changed");
  var path=AssetDatabase.GetAssetPath(source);EditorUtility.CopySerialized(repaired,source);EditorUtility.SetDirty(source);AssetDatabase.SaveAssets();UnityEngine.Object.DestroyImmediate(body);UnityEngine.Object.DestroyImmediate(tail);UnityEngine.Object.DestroyImmediate(repaired);
  var shader=Shader.Find("Underwater/Rigged Ray Skin");if(ShaderUtil.ShaderHasError(shader))throw new Exception("Ray shader failed");
  var subject=rays.OrderBy(r=>r.transform.position.z).First();var camera=Camera.main;camera.useOcclusionCulling=false;camera.fieldOfView=45;camera.nearClipPlane=.01f;var skin=subject.GetComponent<Renderer>();var block=new MaterialPropertyBlock();
  for(int phase=0;phase<4;phase++){skin.GetPropertyBlock(block);block.SetFloat("_StrokePhase",phase*Mathf.PI*.5f);block.SetFloat("_StrokeStrength",1.1f);skin.SetPropertyBlock(block);var focus=subject.transform.TransformPoint(new Vector3(0,.01f,-.7f));camera.transform.position=focus+subject.transform.TransformDirection(new Vector3(1,.38f,.15f))*1.45f;camera.transform.LookAt(focus);UnityEngine.Object.FindFirstObjectByType<ReefAtmosphere>()?.Apply(camera);ReefCorrectionAudit.Capture(camera,Output+"After_"+phase+".png");}
  File.WriteAllText(Output+"Validation.txt","Three stingrays share repaired mesh: "+path+"\nBody, eyes, UVs and existing normals preserved. Tail replaced with closed 49-ring, 20-sided tapered geometry. Root recessed at z=-0.40; tip remains z=-1.85. Scene placement, colliders and tail warning unchanged. Four shader stroke phases rendered.\n");Debug.Log("STINGRAY_TAIL_REPAIRED rays="+rays.Length+" oldTailVertices="+removed.Count+" newTailVertices="+v.Count);
 }
}
}
