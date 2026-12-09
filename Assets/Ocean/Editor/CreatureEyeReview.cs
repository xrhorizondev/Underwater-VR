using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
public static class CreatureEyeReview {
 public const string Output="Renders/CreatureEyes/";
 static string[] Materials()=>AssetDatabase.FindAssets("t:Material",new[]{"Assets/UnderwaterArt"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.EndsWith(".mat")).Distinct().ToArray();
 public static bool FullRenderer(Renderer renderer){var group=renderer.GetComponentInParent<LODGroup>();return !group||group.GetLODs().Length==0||group.GetLODs()[0].renderers.Contains(renderer);}
 public static void Prepare(SeaLife actor){var moray=actor.GetComponent<CurledMorayEncounter>();if(moray)moray.Initialize();}
 public static void Before(){Inventory();Capture("Before");}
 public static void AfterOnly(){Validate();Capture("After");QuestReefBuild.OptimizeScene();Validate();Debug.Log("CREATURE_EYE_CONTROLLED_RENDER_PASSED");}
 public static void ApplyAndVerify(){
  Directory.CreateDirectory(Output);var changed=new StringBuilder();int eyes=0;
  ApplyMorayMask();
  changed.AppendLine("Assets/UnderwaterArt/TripoMoray/TripoMoray.mat | masked eye-only roughness cap; original body atlas retained");
  foreach(string path in Materials()){
   var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m)continue;
   if(CreatureEyeMaterialPolicy.EyeOnly(m)){
    var texture=m.HasProperty("_MainTex")?m.GetTexture("_MainTex"):null;var tint=m.HasProperty("_Color")?m.GetColor("_Color"):Color.white;
    var scale=m.HasProperty("_MainTex")?m.GetTextureScale("_MainTex"):Vector2.one;var offset=m.HasProperty("_MainTex")?m.GetTextureOffset("_MainTex"):Vector2.zero;
    CreatureEyeMaterialPolicy.Apply(m,true);
    if(m.GetTexture("_MainTex")!=texture||m.GetColor("_Color")!=tint||m.GetTextureScale("_MainTex")!=scale||m.GetTextureOffset("_MainTex")!=offset)throw new Exception("Eye identity/UV changed: "+path);
    eyes++;changed.AppendLine(path+" | "+m.shader.name+" | original texture, tint and UV retained");
   }else if(m.HasProperty("_EyeGloss")&&(path.StartsWith("Assets/UnderwaterArt/CreatureCorrections/")||path.StartsWith("Assets/UnderwaterArt/CreatureMotionFollowup/"))){m.SetFloat("_EyeGloss",.12f);EditorUtility.SetDirty(m);changed.AppendLine(path+" | eye-only gloss=0.12; body properties retained");}
   if(path=="Assets/UnderwaterArt/CreatureMotionFollowup/Grouper_0.mat"&&m.name=="Grouper natural skin and eyes"){m.name="Grouper_0";EditorUtility.SetDirty(m);changed.AppendLine(path+" | object name matched to filename; GUID retained");}
  }
  foreach(string path in Materials()){
   var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(!CreatureEyeMaterialPolicy.EyeOnly(material)||!material.HasProperty("_MainTex"))continue;
   var texturePath=AssetDatabase.GetAssetPath(material.GetTexture("_MainTex"));if(AssetImporter.GetAtPath(texturePath) is TextureImporter texture)changed.AppendLine("TEXTURE "+texturePath+" sRGB="+texture.sRGBTexture+" mipmaps="+texture.mipmapEnabled+" type="+texture.textureType+" pixels unchanged");
  }
  AssetDatabase.SaveAssets();File.WriteAllText(Output+"ChangedMaterials.txt",changed.ToString());
  Validate();Capture("After");
  QuestReefBuild.OptimizeScene();Validate();
  Debug.Log("CREATURE_EYES_VERIFIED eyeMaterials="+eyes+" identityPreserved=true sourceAndAndroid=true");
 }
 public static void Validate(){
  foreach(string path in Materials()){
   var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m||!CreatureEyeMaterialPolicy.EyeOnly(m))continue;
   if(ShaderUtil.ShaderHasError(m.shader))throw new Exception("Eye shader compilation failed: "+path);
   if(m.HasProperty("_Glossiness")&&m.GetFloat("_Glossiness")>.36f)throw new Exception("Eye smoothness override: "+path);
   if(m.HasProperty("_Metallic")&&m.GetFloat("_Metallic")!=0)throw new Exception("Metallic eye: "+path);
   if(m.HasProperty("_EmissionColor")&&m.GetColor("_EmissionColor").maxColorComponent>.0001f)throw new Exception("Emissive eye: "+path);
   if(m.HasProperty("_SpecColor")&&m.GetColor("_SpecColor").maxColorComponent>.013f)throw new Exception("Excessive eye specular: "+path);
  }
  var moray=AssetDatabase.LoadAssetAtPath<Material>("Assets/UnderwaterArt/TripoMoray/TripoMoray.mat");if(!moray.GetTexture("_EyeMask")||moray.GetFloat("_EyeSmoothness")>.36f)throw new Exception("Missing moray eye surface mask");
  foreach(string shader in new[]{"Underwater/Marine Eyes","Underwater/Marine Eyes Transparent","Underwater/Living Fish Skin","Underwater/Skinned Grouper","Underwater/Loggerhead Skin","Underwater/Prepared Turtle Eyes","Underwater/Rigged Ray Skin","Underwater/Octopus Skin","Underwater/Instanced Marine","Underwater/Tripo Moray PBR"})if(ShaderUtil.ShaderHasError(Shader.Find(shader)))throw new Exception("Eye-mask shader failed: "+shader);
 }
 public static void ApplyMorayMask(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");var actor=UnityEngine.Object.FindFirstObjectByType<CurledMorayEncounter>();if(!actor)throw new Exception("Missing atlas-eye moray");actor.Initialize();var skin=actor.skin;var mesh=skin.sharedMesh;var uv=mesh.uv;var weights=mesh.boneWeights;var triangles=mesh.GetTriangles(Array.FindIndex(skin.sharedMaterials,m=>m.shader.name=="Underwater/Tripo Moray PBR"));const int size=1024;
  var head=new bool[size*size];var material=skin.sharedMaterials.First(m=>m.shader.name=="Underwater/Tripo Moray PBR");var texture=new Texture2D(2,2,TextureFormat.RGBA32,false,true);texture.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(material.GetTexture("_MainTex"))));var pixels=texture.GetPixels32();
  var headBone=skin.bones.First(b=>b.name=="Head");var world=OctopusRepairValidation.Points(skin);
  bool HeadWeight(int vertex){var weight=weights[vertex];return weight.weight0>.25f&&skin.bones[weight.boneIndex0].name=="Head";}
  float headReach=Enumerable.Range(0,world.Length).Where(HeadWeight).Max(i=>(world[i]-headBone.position).sqrMagnitude);
  bool Head(int vertex)=>HeadWeight(vertex)&&(world[vertex]-headBone.position).sqrMagnitude>headReach*.3f;
  float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
  for(int t=0;t<triangles.Length;t+=3){int ia=triangles[t],ib=triangles[t+1],ic=triangles[t+2];if(!Head(ia)||!Head(ib)||!Head(ic))continue;var a=uv[ia]*size;var b=uv[ib]*size;var c=uv[ic]*size;float area=Cross(b-a,c-a);if(Mathf.Abs(area)<.001f)continue;
   int x0=Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x,b.x,c.x)),0,size-1),x1=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x,b.x,c.x)),0,size-1),y0=Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.y,b.y,c.y)),0,size-1),y1=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y,b.y,c.y)),0,size-1);
   for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){var p=new Vector2(x+.5f,y+.5f);float u=Cross(b-p,c-p)/area,v=Cross(c-p,a-p)/area,w=1-u-v;if(u>=0&&v>=0&&w>=0)head[y*size+x]=true;}
  }
  var mask=new Color32[size*size];int selected=0;
  for(int y=0;y<size;y++)for(int x=0;x<size;x++){int id=y*size+x;if(!head[id])continue;var color=pixels[Mathf.Clamp(y*texture.height/size,0,texture.height-1)*texture.width+Mathf.Clamp(x*texture.width/size,0,texture.width-1)];float luminance=(color.r*.2126f+color.g*.7152f+color.b*.0722f)/255;byte value=(byte)(255*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.025f,.065f,luminance))));mask[id]=new Color32(value,value,value,255);if(value>127)selected++;}
  if(selected<10||selected>size*size*.02f)throw new Exception("Moray eye mask coverage unexpected: "+selected);
  // A small guard band keeps the eye cap stable through mipmapping.
  var expanded=(Color32[])mask.Clone();for(int y=2;y<size-2;y++)for(int x=2;x<size-2;x++){byte value=0;for(int oy=-2;oy<=2;oy++)for(int ox=-2;ox<=2;ox++)value=Math.Max(value,mask[(y+oy)*size+x+ox].r);expanded[y*size+x]=new Color32(value,value,value,255);}
  var output=new Texture2D(size,size,TextureFormat.RGBA32,true,true);output.SetPixels32(expanded);output.Apply();const string path="Assets/UnderwaterArt/TripoMoray/EyeSurfaceMask.png";File.WriteAllBytes(path,output.EncodeToPNG());AssetDatabase.ImportAsset(path);
  var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.sRGBTexture=false;importer.mipmapEnabled=true;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Trilinear;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();material.SetTexture("_EyeMask",AssetDatabase.LoadAssetAtPath<Texture2D>(path));material.SetFloat("_EyeSmoothness",.35f);EditorUtility.SetDirty(material);AssetDatabase.SaveAssets();
  UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(output);Debug.Log("MORAY_EYE_MASK_VERIFIED headOnly=true originalAtlasUnchanged=true selectedPixels="+selected);
 }
 public static void VerifyMorayMask(){ApplyMorayMask();Validate();CheckMorayAtlas();}
 public static void CheckMorayAtlas(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");var moray=UnityEngine.Object.FindFirstObjectByType<CurledMorayEncounter>();moray.Initialize();var actor=moray.GetComponent<SeaLife>();foreach(var t in actor.GetComponentsInChildren<Transform>())t.gameObject.layer=31;
  foreach(var r in actor.GetComponentsInChildren<Renderer>().Where(r=>r.enabled))Debug.Log("MORAY_REVIEW_RENDERER "+r.name+" / "+string.Join(",",r.sharedMaterials.Select(m=>m.name+" ["+m.shader.name+"]")));
  var head=moray.skin.bones.First(t=>t.name=="Head");var camera=new GameObject("Moray eye atlas review").AddComponent<Camera>();camera.enabled=false;camera.cullingMask=1<<31;camera.nearClipPlane=.005f;camera.fieldOfView=40;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.02f,.04f,.05f);var focus=head.position+actor.transform.up*.12f;
  var light=new GameObject("Atlas review key").AddComponent<Light>();light.type=LightType.Directional;light.transform.rotation=actor.transform.rotation*Quaternion.Euler(25,35,0);light.intensity=1;RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.08f,.15f,.18f);
  for(int side=-1;side<=1;side++){var view=actor.transform.right*side+actor.transform.forward*.8f+Vector3.up*.2f;camera.transform.position=focus+view.normalized*1.4f;camera.transform.LookAt(focus);Save(camera,Output+"MorayWide_"+side+".png",900,700);}
  var diagnostic=new Material(Shader.Find("Unlit/Texture"));diagnostic.mainTexture=moray.skin.sharedMaterials[0].GetTexture("_EyeMask");moray.skin.sharedMaterials=moray.skin.sharedMaterials.Select(m=>diagnostic).ToArray();camera.transform.position=focus+(actor.transform.right+actor.transform.forward*.8f+Vector3.up*.2f).normalized*1.4f;camera.transform.LookAt(focus);Save(camera,Output+"MorayMask.png",900,700);
  Debug.Log("MORAY_ATLAS_REVIEW_CAPTURED");
 }
 static void Capture(string label){
  Directory.CreateDirectory(Output+label);EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  var sun=RenderSettings.sun;var lights=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);foreach(var light in lights)light.enabled=false;
  var key=new GameObject("Temporary eye review light").AddComponent<Light>();key.type=LightType.Directional;key.shadows=LightShadows.None;
  var camera=new GameObject("Temporary eye review camera").AddComponent<Camera>();camera.enabled=false;camera.cullingMask=1<<31;camera.nearClipPlane=.005f;camera.farClipPlane=150;camera.fieldOfView=35;camera.clearFlags=CameraClearFlags.SolidColor;camera.allowHDR=false;
  var cases=Materials().Select(AssetDatabase.LoadAssetAtPath<Material>).Where(CreatureEyeMaterialPolicy.EyeOnly).ToArray();
  var sphere=GameObject.CreatePrimitive(PrimitiveType.Sphere);sphere.layer=31;var sphereRenderer=sphere.GetComponent<Renderer>();
  for(int i=0;i<cases.Length;i++)for(int state=0;state<4;state++){
   sphereRenderer.sharedMaterial=cases[i];RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.reflectionIntensity=state==3?0:.8f;
   float brightness=state==2?.08f:state==3?0:.35f;RenderSettings.ambientLight=new Color(.2f,.4f,.5f)*brightness;
   key.intensity=state==3?0:state==2?.25f:1;key.color=state==2?new Color(.2f,.55f,.8f):new Color(.7f,.88f,1);key.transform.rotation=Quaternion.Euler(25,state==1?150:35,0);key.enabled=true;
   Shader.SetGlobalFloat("_ReefLight",state==3?0:state==2?.1f:1);camera.backgroundColor=new Color(.015f,.04f,.055f);camera.transform.position=new Vector3(state==1?.9f:0,0,state==2?-4:-2);camera.transform.LookAt(Vector3.zero);
   Save(camera,Output+label+"/Material_"+i.ToString("00")+"_"+state+".png",384,384);
  }
  UnityEngine.Object.DestroyImmediate(sphere);
  var actors=UnityEngine.Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None).Where(a=>new[]{"Blue tang","Grouper","Lumen","Dolphin","Reef shark","Turtle","Octopus","Stingray","Moray","Lionfish"}.Contains(a.kind)).OrderBy(a=>a.name).GroupBy(a=>a.kind).Select(g=>g.First()).ToArray();
  foreach(var actor in actors){
   Prepare(actor);
   var transforms=actor.GetComponentsInChildren<Transform>();var layers=transforms.Select(t=>t.gameObject.layer).ToArray();foreach(var t in transforms)t.gameObject.layer=31;
   var renderers=actor.GetComponentsInChildren<Renderer>().Where(r=>r.enabled&&FullRenderer(r)&&!(r is ParticleSystemRenderer)&&r.sharedMaterials.All(m=>m&&m.shader.name!="Underwater/Hazard Glow")).ToArray();if(renderers.Length==0)continue;
   var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);var focus=Focus(actor,renderers,bounds);float size=Mathf.Clamp(bounds.size.magnitude*.16f,.09f,1.4f);
   for(int state=0;state<4;state++){
    key.intensity=state==2?.18f:state==3?0:1;key.color=new Color(.65f,.85f,1);key.transform.rotation=actor.transform.rotation*Quaternion.Euler(25,state==1?150:35,0);RenderSettings.ambientLight=state==3?Color.black:new Color(.05f,.11f,.14f)*(state==2?.2f:1);RenderSettings.reflectionIntensity=state==3?0:.8f;
    Shader.SetGlobalFloat("_ReefLight",state==3?0:state==2?.1f:1);var view=actor.transform.right+actor.transform.forward*(state==1?.9f:.2f)+Vector3.up*.15f;camera.transform.position=focus+view.normalized*size*(state==2?2:1);camera.transform.LookAt(focus);
    Save(camera,Output+label+"/Creature_"+actor.kind.Replace(' ','_')+"_"+state+".png",768,576);
   }
   for(int i=0;i<transforms.Length;i++)transforms[i].gameObject.layer=layers[i];
  }
  UnityEngine.Object.DestroyImmediate(key.gameObject);UnityEngine.Object.DestroyImmediate(camera.gameObject);EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
 }
 public static Vector3 Focus(SeaLife actor,Renderer[] renderers,Bounds bounds){
  foreach(var renderer in renderers){
   Mesh mesh;Vector3[] world;
   if(renderer is SkinnedMeshRenderer skin){mesh=skin.sharedMesh;world=OctopusRepairValidation.Points(skin);}else{var filter=renderer.GetComponent<MeshFilter>();mesh=filter?filter.sharedMesh:null;world=mesh?mesh.vertices.Select(renderer.transform.TransformPoint).ToArray():null;}if(!mesh)continue;
   var vertices=mesh.vertices;var materials=renderer.sharedMaterials;
   for(int sub=0;sub<Math.Min(mesh.subMeshCount,materials.Length);sub++)if(CreatureEyeMaterialPolicy.EyeOnly(materials[sub])){
    var indices=mesh.GetTriangles(sub);if(indices.Length==0)continue;Vector3 sum=Vector3.zero;int count=0;
    foreach(int i in indices){var point=world[i];if(Vector3.Dot(point-actor.transform.position,actor.transform.right)<0)continue;sum+=point;count++;}
    if(count>0)return sum/count;
   }
   if(materials.Any(m=>m&&(m.shader.name=="Underwater/Rigged Ray Skin"||m.shader.name=="Underwater/Loggerhead Skin"||m.shader.name=="Underwater/Octopus Skin"))){var tags=mesh.uv2;if(tags.Length==vertices.Length){Vector3 sum=Vector3.zero;int count=0;for(int i=0;i<tags.Length;i++)if(tags[i].x>.5f&&tags[i].x<2.5f&&Vector3.Dot(world[i]-actor.transform.position,actor.transform.right)>0){sum+=world[i];count++;}if(count>0)return sum/count;}}
   for(int sub=0;sub<materials.Length;sub++){var material=materials[sub];if(!material||!material.HasProperty("_SurfaceEyes")||material.GetFloat("_SurfaceEyes")<.5f)continue;
    var parameters=material.GetVector("_EyeParams");var uv=new System.Collections.Generic.List<Vector4>();mesh.GetUVs(2,uv);float best=float.PositiveInfinity;int selected=0;
    for(int i=0;i<vertices.Length;i++){var p=vertices[i];if(material.shader.name=="Underwater/Skinned Grouper"&&uv.Count==vertices.Length){p.y=uv[i].y;p.z=uv[i].x;}if(p.x<0)continue;float score=Mathf.Pow((p.z-parameters.x)/Mathf.Max(.001f,parameters.z),2)+Mathf.Pow((p.y-parameters.y)/Mathf.Max(.001f,parameters.w),2);if(score<best){best=score;selected=i;}}
    return world[selected];
   }
  }
  var moray=actor.GetComponent<CurledMorayEncounter>();if(moray){var actualHead=moray.skin.bones.FirstOrDefault(t=>t.name=="Head");if(actualHead)return actualHead.position;}
  var bones=actor.GetComponentsInChildren<Transform>();var eye=bones.FirstOrDefault(t=>t.name.ToLowerInvariant().Contains("eye")&&Vector3.Dot(t.position-actor.transform.position,actor.transform.right)>0);if(eye)return eye.position;
  var head=bones.FirstOrDefault(t=>t.name.ToLowerInvariant()=="head"||t.name=="head_01"||t.name=="C_Neck_jnt");return head?head.position:bounds.center;
 }
 static void Save(Camera camera,string path,int width,int height){
  var rt=new RenderTexture(width,height,24){antiAliasing=4};var previous=RenderTexture.active;
  try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(width,height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);}
  finally{camera.targetTexture=null;RenderTexture.active=previous;rt.Release();UnityEngine.Object.DestroyImmediate(rt);}
 }
 public static void Inventory(){
  Directory.CreateDirectory(Output);EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");var report=new StringBuilder();
  foreach(var path in AssetDatabase.FindAssets("t:Material",new[]{"Assets/UnderwaterArt"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.EndsWith(".mat"))){var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m||!m.name.ToLowerInvariant().Contains("eye"))continue;
   report.Append(path+" | "+m.shader.name);foreach(string key in new[]{"_Glossiness","_SmoothnessScale","_BodyGloss","_EyeGloss","_Metallic","_PreparedMesh","_SurfaceEyes"})if(m.HasProperty(key))report.Append(" "+key+"="+m.GetFloat(key));if(m.HasProperty("_MainTex"))report.Append(" texture="+AssetDatabase.GetAssetPath(m.GetTexture("_MainTex")));report.AppendLine();
  }
  foreach(var group in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(r=>r.GetComponentInParent<SeaLife>()||r.GetComponentInParent<SquidSwimmer>()).GroupBy(r=>r.GetComponentInParent<SeaLife>()?(r.GetComponentInParent<SeaLife>().kind):"Squid")){
   report.AppendLine("SPECIES "+group.Key+" | "+string.Join("; ",group.SelectMany(r=>r.sharedMaterials).Where(m=>m).Distinct().Select(m=>m.name+" ["+m.shader.name+"]")));
  }
  File.WriteAllText(Output+"Inventory.txt",report.ToString());Debug.Log("CREATURE_EYE_INVENTORY_COMPLETE");
 }
}
}
