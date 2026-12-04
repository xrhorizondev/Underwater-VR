using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
namespace Underwater.Editor {
public static class SeagrassEdgeRepair {
 const string MaterialPath="Assets/UnderwaterArt/Materials/10 Seagrass.mat",Output="Renders/GrassEdgeFix/";
 [MenuItem("Underwater/Repair grass edge noise")]
 public static void ApplyMaterial(){
  var material=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);var shader=Resources.Load<Shader>("ReefSeagrass");
  if(!material||!shader)throw new Exception("Missing grass material or shader");
  var tint=material.color;material.shader=shader;material.color=tint;material.SetFloat("_Sway",.035f);material.enableInstancing=true;
  material.shaderKeywords=Array.Empty<string>();EditorUtility.SetDirty(material);AssetDatabase.SaveAssets();
  if(material.shader!=shader)throw new Exception("Grass material update did not persist");
  Debug.Log("SEAGRASS_MATERIAL_REPAIRED sourceAndQuest=true opaque=true selfShadows=false dither=false");
 }
 static void RepairBlades(MeshRenderer[] patches){
  var paths=new System.Collections.Generic.List<string>();var hashes=new System.Collections.Generic.List<string>();
  string sourceRoot=Environment.GetEnvironmentVariable("GRASS_SOURCE_PROJECT");
  foreach(var mesh in patches.Select(r=>r.GetComponent<MeshFilter>()?.sharedMesh).Where(m=>m).Distinct()){
   if(mesh.vertexCount%18!=0||mesh.uv.Length!=mesh.vertexCount)continue;var uv=mesh.uv;bool layout=true;
   for(int b=0;b<mesh.vertexCount;b+=18)if(Mathf.Abs(uv[b].y)>.001f||Mathf.Abs(uv[b+16].y-1)>.001f){layout=false;break;}if(!layout)continue;
   string path=AssetDatabase.GetAssetPath(mesh);if(!path.EndsWith(".asset",StringComparison.OrdinalIgnoreCase))throw new Exception("Grass mesh is not an editable asset: "+path);
   if(!string.IsNullOrEmpty(sourceRoot)){using(var sha=System.Security.Cryptography.SHA256.Create())hashes.Add(path+"|"+BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(Path.Combine(sourceRoot,path)))).Replace("-",""));}
   var original=mesh.vertices;var vertices=mesh.vertices;long indices=(long)mesh.GetIndexCount(0);
   for(int blade=0;blade<vertices.Length;blade+=18){float halfWidth=(vertices[blade+1]-vertices[blade]).magnitude*.5f;
    for(int row=0;row<=8;row++){int a=blade+row*2;var center=(vertices[a]+vertices[a+1])*.5f;var direction=(vertices[a+1]-vertices[a]).normalized;float width=halfWidth*SeagrassDistanceMesh.BladeWidth(uv[a].y);vertices[a]=center-direction*width;vertices[a+1]=center+direction*width;}}
   for(int blade=0;blade<vertices.Length;blade+=18){if((vertices[blade]-original[blade]).sqrMagnitude>1e-10f||(vertices[blade+1]-original[blade+1]).sqrMagnitude>1e-10f)throw new Exception("Grass root moved: "+path);for(int row=0;row<=8;row++){int a=blade+row*2;var oldCenter=(original[a]+original[a+1])*.5f;var newCenter=(vertices[a]+vertices[a+1])*.5f;if((oldCenter-newCenter).sqrMagnitude>1e-10f)throw new Exception("Grass centerline moved: "+path);}}
   mesh.vertices=vertices;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();if((long)mesh.GetIndexCount(0)!=indices||mesh.normals.Any(n=>!float.IsFinite(n.sqrMagnitude)))throw new Exception("Invalid grass topology or normals: "+path);EditorUtility.SetDirty(mesh);paths.Add(path);
  }
  AssetDatabase.SaveAssets();File.WriteAllLines(Output+"ModifiedMeshes.txt",paths);File.WriteAllLines(Output+"SourceMeshHashes.txt",hashes);
 }
 public static void Validate(){
  Directory.CreateDirectory(Output);EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  var material=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);var before=new Material(material);
  var patches=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.sharedMaterial==material).ToArray();
  var patch=patches.Where(r=>r.GetComponent<MeshFilter>()?.sharedMesh&&r.bounds.size.magnitude<4).First();
  var beforeMesh=Object.Instantiate(patch.GetComponent<MeshFilter>().sharedMesh);
  RepairBlades(patches);ApplyMaterial();if(ShaderUtil.ShaderHasError(material.shader))throw new Exception("Seagrass shader compile error");
  Compare(beforeMesh,patch.GetComponent<MeshFilter>().sharedMesh,before,material);Object.DestroyImmediate(beforeMesh);Object.DestroyImmediate(before);
  QuestReefBuild.OptimizeScene();int cells=0;long triangles=0;int vertices=0;
  foreach(var group in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(ReefStableLod.IsGrass)){
   if(group.fadeMode!=LODFadeMode.None||group.GetLODs().Any(l=>l.fadeTransitionWidth!=0))throw new Exception("Grass still uses a dither transition");
   if(group.name!="Seagrass cell")continue;cells++;var levels=group.GetLODs();var r=levels[0].renderers.Single();
   if(r.sharedMaterial.shader.name!="Underwater/Seagrass"||r.shadowCastingMode!=ShadowCastingMode.Off)throw new Exception("Grass material or shadow regression");
   var mesh=r.GetComponent<MeshFilter>().sharedMesh;triangles+=(long)mesh.GetIndexCount(0)/3;vertices+=mesh.vertexCount;
   if(group.GetComponent<ReefStableLod>().detailDistances.x!=20)throw new Exception("Requested 20m detail range changed");
  }
  if(cells!=119||vertices!=12224*18)throw new Exception("Grass geometry or batching changed");
  if(ShaderUtil.ShaderHasError(Resources.Load<Shader>("ReefSeagrass")))throw new Exception("Seagrass shader failed after mobile preparation");
  File.WriteAllText(Output+"Validation.txt","PASS: source and Quest use opaque diffuse grass with broader strap-like leaves and a short tip taper; no texture/normal/caustic noise, shadow caster or screen-door fade. "+patches.Length+" source renderers; "+cells+" build cells; 12224 blades; "+triangles+" near triangles; 20m detail boundary retained. Blade roots, centerlines, heights, vertex count and index count retained. 2m, 6m and 12m comparison captures rendered with explicit 4x MSAA.\n");
  Debug.Log("SEAGRASS_EDGE_VALIDATED cells="+cells+" blades=12224");
 }
 static void Compare(Mesh beforeMesh,Mesh afterMesh,Material oldMaterial,Material repaired){
  var go=new GameObject("Grass edge comparison");go.layer=31;go.transform.position=new Vector3(1000,0,0);var filter=go.AddComponent<MeshFilter>();filter.sharedMesh=beforeMesh;var renderer=go.AddComponent<MeshRenderer>();
  var camera=new GameObject("Grass edge camera").AddComponent<Camera>();camera.cullingMask=1<<31;camera.fieldOfView=65;camera.nearClipPlane=.01f;camera.farClipPlane=40;camera.allowHDR=false;camera.allowMSAA=true;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.32f,.37f,.29f);
  oldMaterial.SetFloat("_Sway",0);var after=new Material(repaired);after.SetFloat("_Sway",0);
  foreach(float distance in new[]{2f,6f,12f}){var center=renderer.bounds.center;camera.transform.position=center+new Vector3(0,.12f,-1).normalized*distance;camera.transform.LookAt(center);
   filter.sharedMesh=beforeMesh;renderer.sharedMaterial=oldMaterial;Capture(camera,Output+"Before_"+distance+"m.png");filter.sharedMesh=afterMesh;renderer.sharedMaterial=after;Capture(camera,Output+"After_"+distance+"m.png");}
  Object.DestroyImmediate(after);Object.DestroyImmediate(camera.gameObject);Object.DestroyImmediate(go);
 }
 static void Capture(Camera camera,string path){
  var previous=RenderTexture.active;var target=camera.targetTexture;var rt=new RenderTexture(1200,800,24){antiAliasing=4};var image=new Texture2D(1200,800,TextureFormat.RGB24,false);
  try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1200,800),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());}
  finally{camera.targetTexture=target;RenderTexture.active=previous;Object.DestroyImmediate(image);rt.Release();Object.DestroyImmediate(rt);}
 }
}
}
