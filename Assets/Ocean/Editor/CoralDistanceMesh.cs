using System.Collections.Generic;
using UnityEngine;
namespace Underwater.Editor {
// Cluster only within the same texture chart. Keep every material submesh.
internal static class CoralDistanceMesh {
 public static Mesh Create(Mesh source,int resolution=24){
  var p=source.vertices;var uv=source.uv;var color=source.colors;var normals=source.normals;float cell=Mathf.Max(.001f,source.bounds.size.magnitude/Mathf.Max(3,resolution));
  var bins=new Dictionary<(Vector3Int,int,int),int>();var points=new List<Vector3>();var texcoords=new List<Vector2>();var tints=new List<Color>();var normalSums=new List<Vector3>();var counts=new List<int>();var map=new int[p.Length];
  for(int i=0;i<p.Length;i++){var tex=uv.Length==p.Length?uv[i]:Vector2.zero;var key=(Vector3Int.FloorToInt((p[i]-source.bounds.min)/cell),Mathf.FloorToInt(tex.x*8),Mathf.FloorToInt(tex.y*8));if(!bins.TryGetValue(key,out int id)){id=points.Count;bins.Add(key,id);points.Add(Vector3.zero);texcoords.Add(Vector2.zero);tints.Add(Color.clear);normalSums.Add(Vector3.zero);counts.Add(0);}map[i]=id;points[id]+=p[i];texcoords[id]+=tex;tints[id]+=color.Length==p.Length?color[i]:Color.white;normalSums[id]+=normals.Length==p.Length?normals[i]:Vector3.up;counts[id]++;}
  for(int i=0;i<points.Count;i++){points[i]/=counts[i];texcoords[i]/=counts[i];tints[i]/=counts[i];normalSums[i]=normalSums[i].normalized;}
  var levels=new List<int[]>();int total=0,original=0;for(int sub=0;sub<source.subMeshCount;sub++){var triangles=source.GetTriangles(sub);original+=triangles.Length;var faces=new List<int>();var unique=new HashSet<(int,int,int)>();for(int i=0;i<triangles.Length;i+=3){int a=map[triangles[i]],b=map[triangles[i+1]],c=map[triangles[i+2]];if(a==b||a==c||b==c||Vector3.Cross(points[b]-points[a],points[c]-points[a]).sqrMagnitude<1e-16f)continue;int lo=Mathf.Min(a,Mathf.Min(b,c)),hi=Mathf.Max(a,Mathf.Max(b,c));if(!unique.Add((lo,a+b+c-lo-hi,hi)))continue;faces.Add(a);faces.Add(b);faces.Add(c);}total+=faces.Count;levels.Add(faces.ToArray());}
  if(total==0||total>=original)return source;
  var result=new Mesh{name=source.name+" chart-preserving distance",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};result.SetVertices(points);for(int channel=2;channel<8;channel++){var input=new List<Vector4>();source.GetUVs(channel,input);if(input.Count!=p.Length)continue;var output=new Vector4[points.Count];for(int i=0;i<p.Length;i++)output[map[i]]+=input[i]/counts[map[i]];result.SetUVs(channel,new List<Vector4>(output));}result.SetUVs(0,texcoords);result.SetColors(tints);result.SetNormals(normalSums);result.subMeshCount=levels.Count;for(int i=0;i<levels.Count;i++)result.SetTriangles(levels[i],i);result.RecalculateTangents();result.bounds=source.bounds;return result;
 }
}
}
