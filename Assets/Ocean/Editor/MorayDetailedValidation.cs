using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
public static class MorayDetailedValidation {
 const string Output="Renders/ReferenceMatchedMoray";
 public static void Run(){
  Directory.CreateDirectory(Output);
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  var actor=UnityEngine.Object.FindObjectsByType<CurledMorayEncounter>(FindObjectsSortMode.None).Single();
  var motion=actor.referenceMotion;var skin=actor.skin;
  if(!motion)throw new Exception("Main moray has no reference animation");
  var before=EditorJsonUtility.ToJson(actor.transform);
  var originalQuality=skin.quality;
  skin.quality=SkinQuality.Bone4;
  RepairWeights(skin);
  motion.ResetPose();
  var report=Check(skin,t=>motion.Sample(t),4,"Main");
  motion.ResetPose();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  if(before!=EditorJsonUtility.ToJson(actor.transform))throw new Exception("Encounter placement changed");
  // The authored scene has already been saved. Temporary studio lighting and
  // renderer visibility below are discarded when opening the preview scene.
  foreach(var renderer in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))if(renderer!=skin)renderer.enabled=false;
  RenderSettings.fog=false;RenderSettings.ambientLight=Color.gray;RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
  var light=new GameObject("Temporary moray studio light").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1;light.transform.rotation=Quaternion.Euler(40,-30,0);
  Capture(skin,t=>motion.Sample(t),2,"Main");
  EditorSceneManager.OpenScene("Assets/Scenes/Moray_Reference_Preview.unity");
  motion=UnityEngine.Object.FindFirstObjectByType<MorayReferenceMotion>();skin=motion.GetComponentInChildren<SkinnedMeshRenderer>();
  RepairWeights(skin);skin.quality=SkinQuality.Bone4;
  report+="\n"+Check(skin,t=>motion.Sample(t),2,"ProceduralPreview");
  var swimBounds=skin.localBounds;motion.resting=true;
  report+="\n"+Check(skin,t=>motion.Sample(t),2,"RestingPreview");
  var restingBounds=skin.localBounds;swimBounds.Encapsulate(restingBounds.min);swimBounds.Encapsulate(restingBounds.max);skin.localBounds=swimBounds;
  motion.resting=false;motion.ResetPose();EditorSceneManager.MarkSceneDirty(motion.gameObject.scene);EditorSceneManager.SaveScene(motion.gameObject.scene);
  ReferenceMatchedMorayScene.Create();
  var model=UnityEngine.Object.FindObjectsByType<Animation>(FindObjectsSortMode.None).Single();
  skin=model.GetComponentInChildren<SkinnedMeshRenderer>();skin.quality=SkinQuality.Bone4;
  report+="\n"+Check(skin,t=>model.clip.SampleAnimation(model.gameObject,t),model.clip.length,"FBX");
  model.clip.SampleAnimation(model.gameObject,0);EditorSceneManager.SaveScene(model.gameObject.scene);
  File.WriteAllText(Output+"/DetailedUnityValidation.txt","PASS\nPrevious main renderer quality="+originalQuality+"; repaired=Bone4\n"+report);
  Debug.Log("MORAY_DETAIL_PASS "+report);
 }
 static void RepairWeights(SkinnedMeshRenderer skin){
  const string path="Assets/UnderwaterArt/ReferenceMatchedMoray/MoraySeamSafeMain.asset";
  var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UnderwaterArt/TripoMoray/TripoMoray.fbx").GetComponentInChildren<SkinnedMeshRenderer>();
  if(!source.bones.Select(b=>b.name).SequenceEqual(skin.bones.Select(b=>b.name)))throw new Exception("Moray source bone order changed");
  var original=source.sharedMesh;var mesh=UnityEngine.Object.Instantiate(original);mesh.name="Moray continuous seam weights";
  var vertices=mesh.vertices;var weights=mesh.boneWeights;
  int head=Array.FindIndex(skin.bones,b=>b.name=="Head"),jaw=Array.FindIndex(skin.bones,b=>b.name=="Jaw");
  var adjacency=Enumerable.Range(0,vertices.Length).Select(_=>new HashSet<int>()).ToArray();var triangles=mesh.triangles;
  for(int i=0;i<triangles.Length;i+=3)for(int j=0;j<3;j++){int a=triangles[i+j],b=triangles[i+(j+1)%3];adjacency[a].Add(b);adjacency[b].Add(a);}
  var coincident=Enumerable.Range(0,vertices.Length).GroupBy(i=>new Vector3Int(Mathf.RoundToInt(vertices[i].x*10000000),Mathf.RoundToInt(vertices[i].y*10000000),Mathf.RoundToInt(vertices[i].z*10000000))).Select(g=>g.ToArray()).ToArray();
  foreach(var indices in coincident)foreach(int i in indices)foreach(int j in indices)if(i!=j)adjacency[i].Add(j);
  Func<BoneWeight,int,float> amount=(w,b)=>(w.boneIndex0==b?w.weight0:0)+(w.boneIndex1==b?w.weight1:0)+(w.boneIndex2==b?w.weight2:0)+(w.boneIndex3==b?w.weight3:0);
  var headTotals=weights.Select(w=>amount(w,head)+amount(w,jaw)).ToArray();var jaws=weights.Select(w=>amount(w,jaw)).ToArray();
  for(int pass=0;pass<8;pass++){var next=(float[])jaws.Clone();for(int i=0;i<weights.Length;i++){var adjacent=adjacency[i].Where(j=>headTotals[j]>.95f).ToArray();if(headTotals[i]>.95f&&adjacent.Length>0)next[i]=.5f*jaws[i]+.5f*adjacent.Average(j=>jaws[j]/headTotals[j])*headTotals[i];}foreach(var indices in coincident){var eligible=indices.Where(i=>headTotals[i]>.95f).ToArray();if(eligible.Length>1){float average=eligible.Average(i=>next[i]/headTotals[i]);foreach(int i in eligible)next[i]=average*headTotals[i];}}jaws=next;}
  for(int i=0;i<weights.Length;i++)if(headTotals[i]>.95f){var w=weights[i];var map=new Dictionary<int,float>();int[] ids={w.boneIndex0,w.boneIndex1,w.boneIndex2,w.boneIndex3};float[] values={w.weight0,w.weight1,w.weight2,w.weight3};for(int j=0;j<4;j++)if(ids[j]!=head&&ids[j]!=jaw&&values[j]>0)map[ids[j]]=values[j];map[head]=headTotals[i]-jaws[i];map[jaw]=jaws[i];var order=map.OrderByDescending(p=>p.Value).Take(4).ToArray();weights[i]=Weight(order,order.Sum(p=>p.Value));}
  // Rebuild only the spine share as a smooth longitudinal distribution. Head
  // and jaw contributions retain their authored ownership and total weight.
  var spine=Enumerable.Range(0,skin.bones.Length).Where(i=>skin.bones[i].name.StartsWith("Spine")).OrderBy(i=>skin.bones[i].name).ToArray();
  var origins=spine.Select(i=>mesh.bindposes[i].inverse.MultiplyPoint3x4(Vector3.zero)).ToArray();
  var span=origins.Last()-origins.First();int axis=Mathf.Abs(span.x)>Mathf.Abs(span.y)?0:1;if(Mathf.Abs(span.z)>Mathf.Abs(span[axis]))axis=2;
  float first=origins.First()[axis],last=origins.Last()[axis];
  for(int i=0;i<weights.Length;i++){
   var w=weights[i];int[] ids={w.boneIndex0,w.boneIndex1,w.boneIndex2,w.boneIndex3};float[] ws={w.weight0,w.weight1,w.weight2,w.weight3};float share=0;var influence=new Dictionary<int,float>();
   for(int j=0;j<4;j++)if(spine.Contains(ids[j]))share+=ws[j];else if(ws[j]>0)influence[ids[j]]=ws[j];
   if(share<.00001f)continue;
   float t=Mathf.Clamp01((vertices[i][axis]-first)/(last-first))*(spine.Length-1);
   var nearest=Enumerable.Range(0,spine.Length).OrderBy(n=>Mathf.Abs(n-t)).Take(4).ToArray();float norm=nearest.Sum(n=>Mathf.Exp(-.5f*Mathf.Pow((n-t)/.65f,2)));
   foreach(int n in nearest)influence[spine[n]]=share*Mathf.Exp(-.5f*Mathf.Pow((n-t)/.65f,2))/norm;
   var ordered=influence.OrderByDescending(p=>p.Value).Take(4).ToArray();float total=ordered.Sum(p=>p.Value);weights[i]=Weight(ordered,total);
  }
  var groups=Enumerable.Range(0,vertices.Length).GroupBy(i=>new Vector3Int(Mathf.RoundToInt(vertices[i].x*10000000),Mathf.RoundToInt(vertices[i].y*10000000),Mathf.RoundToInt(vertices[i].z*10000000)));
  foreach(var group in groups){
   var indices=group.ToArray();if(indices.Length<2)continue;
   var totals=new Dictionary<int,float>();
   foreach(int i in indices){var w=weights[i];int[] bones={w.boneIndex0,w.boneIndex1,w.boneIndex2,w.boneIndex3};float[] values={w.weight0,w.weight1,w.weight2,w.weight3};for(int j=0;j<4;j++){if(!totals.ContainsKey(bones[j]))totals[bones[j]]=0;totals[bones[j]]+=values[j];}}
   var ordered=totals.OrderByDescending(p=>p.Value).Take(4).ToArray();float sum=ordered.Sum(p=>p.Value);var fixedWeight=new BoneWeight();
   for(int j=0;j<ordered.Length;j++){int bone=ordered[j].Key;float w=ordered[j].Value/sum;switch(j){case 0:fixedWeight.boneIndex0=bone;fixedWeight.weight0=w;break;case 1:fixedWeight.boneIndex1=bone;fixedWeight.weight1=w;break;case 2:fixedWeight.boneIndex2=bone;fixedWeight.weight2=w;break;case 3:fixedWeight.boneIndex3=bone;fixedWeight.weight3=w;break;}}
   foreach(int i in indices)weights[i]=fixedWeight;
  }
  mesh.boneWeights=weights;var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
  if(existing){EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);mesh=existing;EditorUtility.SetDirty(existing);}else AssetDatabase.CreateAsset(mesh,path);
  // Updating a serialized Mesh alone can leave its native skin-weight buffer
  // cached. Use the Mesh API on the saved instance before sampling/rendering.
  mesh.boneWeights=weights;
  skin.sharedMesh=mesh;AssetDatabase.SaveAssets();
 }
 static BoneWeight Weight(KeyValuePair<int,float>[] ordered,float sum){
  var result=new BoneWeight();for(int j=0;j<ordered.Length;j++){int bone=ordered[j].Key;float w=ordered[j].Value/sum;switch(j){case 0:result.boneIndex0=bone;result.weight0=w;break;case 1:result.boneIndex1=bone;result.weight1=w;break;case 2:result.boneIndex2=bone;result.weight2=w;break;case 3:result.boneIndex3=bone;result.weight3=w;break;}}return result;
 }
 static string Describe(BoneWeight w,SkinnedMeshRenderer s)=>s.bones[w.boneIndex0].name+":"+w.weight0+","+s.bones[w.boneIndex1].name+":"+w.weight1+","+s.bones[w.boneIndex2].name+":"+w.weight2+","+s.bones[w.boneIndex3].name+":"+w.weight3;
 static string Check(SkinnedMeshRenderer skin,Action<float> sample,float duration,string label){
  var mesh=skin.sharedMesh;var vertices=mesh.vertices;var weights=mesh.boneWeights;
  if(skin.bones.Any(b=>!b)||mesh.bindposes.Length!=skin.bones.Length)throw new Exception(label+" missing bind bone");
  float weightError=weights.Max(w=>Mathf.Abs(1-w.weight0-w.weight1-w.weight2-w.weight3));
  if(weightError>.001f)throw new Exception("Unnormalized weights "+weightError);
  var seamGroups=Enumerable.Range(0,vertices.Length).GroupBy(i=>new Vector3Int(Mathf.RoundToInt(vertices[i].x*10000000),Mathf.RoundToInt(vertices[i].y*10000000),Mathf.RoundToInt(vertices[i].z*10000000))).Where(g=>g.Count()>1).Select(g=>g.ToArray()).ToArray();
  var head=skin.bones.Single(b=>b.name=="Head");var jaw=skin.bones.Single(b=>b.name=="Jaw");
  sample(0);var start=OctopusRepairValidation.Points(skin);var headStart=head.localRotation;var jawStart=jaw.localRotation;
  var localPositions=skin.bones.Select(b=>b.localPosition).ToArray();var localScales=skin.bones.Select(b=>b.localScale).ToArray();
  var envelope=new Bounds((skin.rootBone?skin.rootBone:skin.transform).InverseTransformPoint(start[0]),Vector3.zero);
  var previous=start;float seamGap=0,maxStep=0,headMotion=0,jawMotion=0,maxEdgeRatio=0;Vector3[] end=start;string worstEdge="";
  var edges=new HashSet<(int,int)>();var tris=mesh.triangles;for(int i=0;i<tris.Length;i+=3)for(int k=0;k<3;k++){int a=tris[i+k],b=tris[i+(k+1)%3];edges.Add((Math.Min(a,b),Math.Max(a,b)));}
  for(int f=0;f<=120;f++){
   sample(duration*f/120);var points=OctopusRepairValidation.Points(skin);end=points;
   headMotion=Mathf.Max(headMotion,Quaternion.Angle(headStart,head.localRotation));jawMotion=Mathf.Max(jawMotion,Quaternion.Angle(jawStart,jaw.localRotation));
   for(int i=0;i<points.Length;i++){
    if(!float.IsFinite(points[i].x)||!float.IsFinite(points[i].y)||!float.IsFinite(points[i].z))throw new Exception("Invalid vertex");
    envelope.Encapsulate((skin.rootBone?skin.rootBone:skin.transform).InverseTransformPoint(points[i]));maxStep=Mathf.Max(maxStep,Vector3.Distance(previous[i],points[i]));
   }
   foreach(var g in seamGroups)foreach(int i in g)seamGap=Mathf.Max(seamGap,Vector3.Distance(points[g[0]],points[i]));
   foreach(var e in edges){float neutral=skin.transform.TransformVector(vertices[e.Item1]-vertices[e.Item2]).magnitude;if(neutral>.001f){float ratio=Vector3.Distance(points[e.Item1],points[e.Item2])/neutral;if(ratio>maxEdgeRatio){maxEdgeRatio=ratio;worstEdge=e+" bind="+vertices[e.Item1].ToString("F7")+" / "+vertices[e.Item2].ToString("F7")+" weights="+Describe(weights[e.Item1],skin)+" / "+Describe(weights[e.Item2],skin)+" worldLength="+neutral;}}}
   for(int i=0;i<skin.bones.Length;i++)if(Vector3.Distance(localPositions[i],skin.bones[i].localPosition)>.0001f||Vector3.Distance(localScales[i],skin.bones[i].localScale)>.0001f)throw new Exception("Bone translation/scale changed "+skin.bones[i].name);
   previous=points;
  }
  float loop=start.Zip(end,(a,b)=>Vector3.Distance(a,b)).Max();
  if(loop>.001f||headMotion<(label=="RestingPreview"?.5f:2)||jawMotion<1)throw new Exception(label+" loop/head/jaw failed "+loop+"/"+headMotion+"/"+jawMotion);
  envelope.Expand(Mathf.Max(.0001f,envelope.size.magnitude*.05f));skin.localBounds=envelope;skin.updateWhenOffscreen=false;
  for(int f=0;f<=60;f++){
   sample(duration*f/60);var visible=skin.bounds;visible.Expand(.001f);
   foreach(var p in OctopusRepairValidation.Points(skin))if(!visible.Contains(p))throw new Exception(label+" animated mesh outside bounds: "+visible+" point="+p);
  }
  sample(0);
  if(seamGap>.0002f)throw new Exception(label+" split vertices separate: "+seamGap);
  if(label=="FBX")Capture(skin,sample,duration);
  return label+": samples=121; loop="+loop+"m; coincidentVertexGap="+seamGap+"m; maxVertexStep="+maxStep+"m; maxEdgeStretch="+maxEdgeRatio+"; head="+headMotion+"deg; jaw="+jawMotion+"deg; normalizedWeights="+weightError+"; worstEdge="+worstEdge;
 }
 static void Capture(SkinnedMeshRenderer skin,Action<float> sample,float duration,string prefix="FBX"){
  var camera=Camera.main;if(!camera)camera=new GameObject("Validation camera").AddComponent<Camera>();var original=camera.transform.position;
  camera.orthographic=true;camera.nearClipPlane=.001f;camera.farClipPlane=2000;
  var framing=new Bounds();bool first=true;
  for(int f=0;f<=12;f++){sample(duration*f/12);var baked=new Mesh();skin.BakeMesh(baked);foreach(var v in baked.vertices){var p=skin.transform.TransformPoint(v);if(first){framing=new Bounds(p,Vector3.zero);first=false;}else framing.Encapsulate(p);}UnityEngine.Object.DestroyImmediate(baked);}
  sample(0);var forward=(skin.bones.Single(b=>b.name=="Head").position-skin.bones.Single(b=>b.name=="Spine11").position).normalized;var right=Vector3.Cross(Vector3.up,forward).normalized;
  foreach(string view in new[]{"Side","Front","Opposite"})for(int f=0,count=view=="Side"?60:4;f<count;f++){
   sample(duration*f/count);var mesh=new Mesh();skin.BakeMesh(mesh);mesh.RecalculateBounds();
   // BakeMesh is the actual Unity deformation, rendered as a static proxy to
   // avoid stale batch-mode skin buffers between explicit clip samples.
   var go=new GameObject("Unity sampled skin");go.transform.SetPositionAndRotation(skin.transform.position,skin.transform.rotation);go.transform.localScale=skin.transform.lossyScale;
   go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterials=skin.sharedMaterials;skin.enabled=false;
   var target=framing.center;float size=framing.size.magnitude;camera.transform.position=target+(view=="Side"?right*1.5f+Vector3.up*.4f:view=="Front"?forward*1.5f+Vector3.up*.25f:-right*1.5f+Vector3.up*.4f)*size;camera.transform.LookAt(target);camera.orthographicSize=size*.37f;
   var rt=new RenderTexture(960,540,24);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(960,540,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,960,540),0,0);image.Apply();File.WriteAllBytes(Output+"/Unity"+prefix+view+f+".png",image.EncodeToPNG());camera.targetTexture=null;RenderTexture.active=null;
   UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(go);UnityEngine.Object.DestroyImmediate(mesh);skin.enabled=true;
  }
  camera.transform.position=original;
 }
}
}







