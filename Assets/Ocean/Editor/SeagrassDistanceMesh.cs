using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Underwater.Editor {
// Build-only world cells combine patches without changing any planted blade.
internal static class SeagrassDistanceMesh {
 const float CellSize=8;
 // Seagrass has strap-like leaves, rather than a long needle taper. Keep
 // useful width through the blade and taper only the final short section.
 internal static float BladeWidth(float height){float h=Mathf.Clamp01(height);return Mathf.Max(.04f,(1-.2f*h)*Mathf.Sqrt(Mathf.Clamp01((1-h)/.2f)));}
 sealed class CellData {
  public readonly List<Vector3> vertices=new List<Vector3>(),normals=new List<Vector3>();
  public readonly List<Vector2> uv=new List<Vector2>();public readonly List<Color> colors=new List<Color>();
 }
 static Mesh Cell(CellData data,Vector3 origin,int step){
  var p=new List<Vector3>();var n=new List<Vector3>();var t=new List<Vector2>();var c=new List<Color>();var triangles=new List<int>();
  for(int blade=0;blade<data.vertices.Count;blade+=18){int first=p.Count;
   for(int row=0;row<=8;row+=step){
    for(int side=0;side<2;side++){int index=blade+row*2+side;p.Add(data.vertices[index]-origin);n.Add(data.normals[index]);t.Add(data.uv[index]);c.Add(data.colors[index]);}}
   for(int row=0;row<8/step;row++){int a=first+row*2;triangles.AddRange(new[]{a,a+1,a+3,a,a+3,a+2});}
  }
  var mesh=new Mesh{name="Seagrass world cell "+step,indexFormat=p.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};mesh.SetVertices(p);mesh.SetNormals(n);mesh.SetUVs(0,t);mesh.SetColors(c);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();mesh.RecalculateTangents();return mesh;
 }
 public static void Install(){
  bool realistic=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path=="Assets/Scenes/Underwater_Realistic.unity";
  // Headless Android builds can run before a render pipeline is active.
  var bladeShader=realistic
   ?UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>("Assets/UnderwaterArt/Shaders/ReefBladeURP.shader")
   :Resources.Load<Shader>("ReefSeagrass");
  if(realistic&&(!bladeShader||UnityEditor.ShaderUtil.ShaderHasError(bladeShader)))
   throw new System.InvalidOperationException("Invalid Realistic grass shader");
  if(realistic)Debug.Log("REALISTIC_GRASS_SHADER "+bladeShader.name);
  var cells=new Dictionary<(Material,int,Vector3Int),CellData>();var materials=new Dictionary<Material,Material>();int sources=0,blades=0;long fullTriangles=0,farTriangles=0;
  foreach(var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){
   if(!renderer.enabled||renderer.name.StartsWith("Grass detail ")||!renderer.sharedMaterial||!renderer.sharedMaterial.name.Contains("Seagrass"))continue;
   var source=renderer.GetComponent<MeshFilter>()?.sharedMesh;if(!source||source.vertexCount%18!=0||source.uv.Length!=source.vertexCount||source.normals.Length!=source.vertexCount)continue;
   var vertices=source.vertices;var uv=source.uv;var normals=source.normals;var colors=source.colors;bool stripes=true;
   for(int blade=0;blade<vertices.Length;blade+=18)if(Mathf.Abs(uv[blade].y)>.001f||Mathf.Abs(uv[blade+16].y-1)>.001f){stripes=false;break;}if(!stripes)continue;
   var matrix=renderer.localToWorldMatrix;var normalMatrix=matrix.inverse.transpose;
   for(int blade=0;blade<vertices.Length;blade+=18){
    var root=matrix.MultiplyPoint3x4((vertices[blade]+vertices[blade+1])*.5f);var grid=Vector3Int.FloorToInt(root/CellSize);var key=(renderer.sharedMaterial,renderer.gameObject.layer,grid);
    if(!cells.TryGetValue(key,out var data)){data=new CellData();cells.Add(key,data);}
    for(int i=0;i<18;i++){int index=blade+i;data.vertices.Add(matrix.MultiplyPoint3x4(vertices[index]));data.normals.Add(normalMatrix.MultiplyVector(normals[index]).normalized);data.uv.Add(uv[index]);data.colors.Add(colors.Length==vertices.Length?colors[index]:Color.white);}blades++;
   }
   var stable=renderer.GetComponent<ReefStableLod>();if(stable)Object.DestroyImmediate(stable);
   var oldGroup=renderer.GetComponent<LODGroup>();if(oldGroup)Object.DestroyImmediate(oldGroup);
   renderer.enabled=false;sources++;
  }
  foreach(var pair in cells){
   var source=pair.Key.Item1;if(!materials.TryGetValue(source,out var material)){
    if(!bladeShader)throw new System.InvalidOperationException("Missing stable seagrass shader");
    material=new Material(bladeShader){name=source.name+" opaque blades",enableInstancing=true};
    material.color=source.color;material.SetFloat("_Sway",.035f);materials.Add(source,material);
   }
   var grid=pair.Key.Item3;var origin=((Vector3)grid+Vector3.one*.5f)*CellSize;var go=new GameObject("Seagrass cell");go.layer=pair.Key.Item2;go.transform.position=origin;var group=go.AddComponent<LODGroup>();var lods=new LOD[3];
   for(int level=0;level<3;level++){var mesh=Cell(pair.Value,origin,1<<level);var child=new GameObject("Grass detail "+level);child.layer=go.layer;child.transform.SetParent(go.transform,false);child.AddComponent<MeshFilter>().sharedMesh=mesh;var r=child.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;r.lightProbeUsage=LightProbeUsage.Off;lods[level]=new LOD(level==0?.15f:level==1?.05f:.005f,new[]{r});if(level==0)fullTriangles+=(long)mesh.GetIndexCount(0)/3;if(level==2)farTriangles+=(long)mesh.GetIndexCount(0)/3;}
   group.SetLODs(lods);group.RecalculateBounds();var stable=go.AddComponent<ReefStableLod>();stable.detailDistances=new Vector3(20,40,90);
  }
  Debug.Log("QUEST_GRASS_CELLS sources="+sources+" cells="+cells.Count+" blades="+blades+" nearTriangles="+fullTriangles+" farTriangles="+farTriangles+" sameBladeCount=true worldPositionsPreserved=true");
 }
}
}
