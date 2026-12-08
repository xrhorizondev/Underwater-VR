using System;
using System.Collections.Generic;
using UnityEngine;

namespace Underwater {
// Read-only triangle queries for hand posing. No gameplay colliders are added.
public sealed class FishGripSurface {
 struct Triangle {public Vector3 a,b,c,centre;}
 struct Node {public Bounds bounds;public int start,count,left,right;}
 readonly Triangle[] triangles;readonly Node[] nodes;
 static readonly Vector3[] insideDirections={new Vector3(1,.271f,.139f).normalized,new Vector3(-.173f,1,.347f).normalized,new Vector3(.239f,-.311f,1).normalized};
 static readonly Dictionary<(string,Mesh),FishGripSurface> cache=new();
 public static FishGripSurface For(SeaLife fish){
  MeshFilter source=null;Mesh mesh=null;
  foreach(var filter in fish.GetComponentsInChildren<MeshFilter>()){
   var detail=filter.GetComponent<ReefFishDetail>();
   var parentDetail=filter.GetComponentInParent<ReefFishDetail>();
   if(parentDetail&&parentDetail.transform!=filter.transform)continue;
   var candidate=detail&&detail.full?detail.full:filter.sharedMesh;
   if(candidate&&candidate.isReadable&&(!mesh||candidate.vertexCount>mesh.vertexCount)){source=filter;mesh=candidate;}
  }
  if(!source)return null;
  var key=(fish.kind??"",mesh);if(cache.TryGetValue(key,out var found))return found;
  var transform=fish.transform.worldToLocalMatrix*source.transform.localToWorldMatrix;
  var vertices=mesh.vertices;for(int i=0;i<vertices.Length;i++)vertices[i]=transform.MultiplyPoint3x4(vertices[i]);
  return cache[key]=new FishGripSurface(vertices,mesh.triangles);
 }
 FishGripSurface(Vector3[] vertices,int[] indices){
  triangles=new Triangle[indices.Length/3];
  for(int i=0;i<triangles.Length;i++){var a=vertices[indices[i*3]];var b=vertices[indices[i*3+1]];var c=vertices[indices[i*3+2]];triangles[i]=new Triangle{a=a,b=b,c=c,centre=(a+b+c)/3};}
  var list=new List<Node>();Build(list,0,triangles.Length);nodes=list.ToArray();
 }
 int Build(List<Node> list,int start,int count){
  int index=list.Count;list.Add(default);var bounds=new Bounds(triangles[start].a,Vector3.zero);var centres=new Bounds(triangles[start].centre,Vector3.zero);
  for(int i=start;i<start+count;i++){bounds.Encapsulate(triangles[i].a);bounds.Encapsulate(triangles[i].b);bounds.Encapsulate(triangles[i].c);centres.Encapsulate(triangles[i].centre);}
  var node=new Node{bounds=bounds,start=start,count=count,left=-1,right=-1};
  if(count>8){var size=centres.size;int axis=size.x>size.y?(size.x>size.z?0:2):(size.y>size.z?1:2);Array.Sort(triangles,start,count,Comparer<Triangle>.Create((a,b)=>a.centre[axis].CompareTo(b.centre[axis])));int half=count/2;node.left=Build(list,start,half);node.right=Build(list,start+half,count-half);node.count=0;}
  list[index]=node;return index;
 }
 public bool Raycast(Vector3 from,Vector3 to,out float fraction){
  fraction=1;var normal=Vector3.zero;return Visit(0,from,to-from,ref fraction,ref normal);
 }
 public bool Raycast(Vector3 from,Vector3 to,out float fraction,out Vector3 normal){fraction=1;normal=Vector3.zero;return Visit(0,from,to-from,ref fraction,ref normal);}
 public Vector3 NormalAt(Vector3 point,Vector3 outward){
  if(!Raycast(point+outward*.01f,point-outward*.01f,out _,out var normal)||normal.sqrMagnitude<1e-12f)return outward;
  normal.Normalize();return Vector3.Dot(normal,outward)<0?-normal:normal;
 }
 public Vector3 ClosestPoint(Vector3 point){float distance=float.PositiveInfinity;var closest=point;Nearest(0,point,ref distance,ref closest);return closest;}
 void Nearest(int index,Vector3 point,ref float distance,ref Vector3 closest){
  var node=nodes[index];if(node.bounds.SqrDistance(point)>distance)return;
  if(node.left>=0){float left=nodes[node.left].bounds.SqrDistance(point),right=nodes[node.right].bounds.SqrDistance(point);if(left<right){Nearest(node.left,point,ref distance,ref closest);Nearest(node.right,point,ref distance,ref closest);}else{Nearest(node.right,point,ref distance,ref closest);Nearest(node.left,point,ref distance,ref closest);}return;}
  for(int i=node.start;i<node.start+node.count;i++){var t=triangles[i];if(Vector3.Cross(t.b-t.a,t.c-t.a).sqrMagnitude<1e-20f)continue;var q=OnTriangle(point,t.a,t.b,t.c);float d=(q-point).sqrMagnitude;if(d<distance){distance=d;closest=q;}}
 }
 static Vector3 OnTriangle(Vector3 p,Vector3 a,Vector3 b,Vector3 c){
  var ab=b-a;var ac=c-a;var ap=p-a;float d1=Vector3.Dot(ab,ap),d2=Vector3.Dot(ac,ap);if(d1<=0&&d2<=0)return a;
  var bp=p-b;float d3=Vector3.Dot(ab,bp),d4=Vector3.Dot(ac,bp);if(d3>=0&&d4<=d3)return b;
  float vc=d1*d4-d3*d2;if(vc<=0&&d1>=0&&d3<=0)return a+ab*(d1/(d1-d3));
  var cp=p-c;float d5=Vector3.Dot(ab,cp),d6=Vector3.Dot(ac,cp);if(d6>=0&&d5<=d6)return c;
  float vb=d5*d2-d1*d6;if(vb<=0&&d2>=0&&d6<=0)return a+ac*(d2/(d2-d6));
  float va=d3*d6-d5*d4;if(va<=0&&d4-d3>=0&&d5-d6>=0)return b+(c-b)*((d4-d3)/(d4-d3+d5-d6));
  float inverse=1/(va+vb+vc);return a+ab*(vb*inverse)+ac*(vc*inverse);
 }
 public bool Contains(Vector3 point){
  if(!nodes[0].bounds.Contains(point))return false;float reach=nodes[0].bounds.size.magnitude*3;
  foreach(var direction in insideDirections){float t=1;var normal=Vector3.zero;if(!Visit(0,point,direction*reach,ref t,ref normal)||Vector3.Dot(normal,direction)<=0)return false;}
  return true;
 }
 bool Visit(int index,Vector3 origin,Vector3 direction,ref float closest,ref Vector3 normal){
  var node=nodes[index];if(!Intersects(node.bounds,origin,direction,closest))return false;
  if(node.left>=0){bool hit=Visit(node.left,origin,direction,ref closest,ref normal);return Visit(node.right,origin,direction,ref closest,ref normal)||hit;}
  bool found=false;
  for(int i=node.start;i<node.start+node.count;i++){
   var triangle=triangles[i];var e1=triangle.b-triangle.a;var e2=triangle.c-triangle.a;var h=Vector3.Cross(direction,e2);float det=Vector3.Dot(e1,h);if(Mathf.Abs(det)<1e-12f)continue;
   float inverse=1/det;var offset=origin-triangle.a;float u=Vector3.Dot(offset,h)*inverse;if(u<0||u>1)continue;
   var q=Vector3.Cross(offset,e1);float v=Vector3.Dot(direction,q)*inverse;if(v<0||u+v>1)continue;
   float t=Vector3.Dot(e2,q)*inverse;if(t>=0&&t<closest){closest=t;normal=Vector3.Cross(e1,e2);found=true;}
  }
  return found;
 }
 static bool Intersects(Bounds bounds,Vector3 origin,Vector3 direction,float limit){
  float low=0,high=limit;var min=bounds.min;var max=bounds.max;
  for(int axis=0;axis<3;axis++){
   if(Mathf.Abs(direction[axis])<1e-10f){if(origin[axis]<min[axis]||origin[axis]>max[axis])return false;continue;}
   float a=(min[axis]-origin[axis])/direction[axis],b=(max[axis]-origin[axis])/direction[axis];if(a>b){float swap=a;a=b;b=swap;}low=Mathf.Max(low,a);high=Mathf.Min(high,b);if(low>high)return false;
  }
  return true;
 }
}
}
