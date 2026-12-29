using System.Linq;
using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;
namespace Underwater.Editor {
[BuildCallbackVersion(41)]
public class QuestReefBuild : IProcessSceneWithReport {
 // Identify authored meshes before Unity combines static renderers and loses asset paths.
 public int callbackOrder=>-100;
 public void OnProcessScene(Scene scene,BuildReport report){if(report!=null&&report.summary.platform==BuildTarget.Android){OptimizeScene();ReefOcclusion.ConfigureQuest(scene);PrepareOpaqueReef(scene);}}

 // Specialize only plain opaque URP Lit scenery. Preserve material assets and texture references.
 static void PrepareOpaqueReef(Scene scene){
  var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/UnderwaterArt/Shaders/QuestOpaqueReef.shader");
  var colonies=new System.Collections.Generic.Dictionary<Material,Material>();
  if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Quest reef shader unavailable");
  var variants=new System.Collections.Generic.Dictionary<Material,Material>();
  int count=0;
  foreach(var root in scene.GetRootGameObjects())
  foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true)){
   if(!r.enabled||r.forceRenderingOff||!r.gameObject.activeInHierarchy||r.GetComponentInParent<SeaLife>()||r.GetComponentInParent<FishAgent>())continue;
   if(QuestCoralDetail.IsColony(r)){
    // Keep the editor lighting model, including indirect specular and probes.
    var slots=r.sharedMaterials;
    for(int slot=0;slot<slots.Length;slot++){
     var mat=slots[slot];
     if(!mat||!mat.shader||!mat.shader.isSupported)Debug.LogWarning("CORAL_SHADER_CHECK "+r.name);
     else if(mat.HasProperty("_BaseColor")&&mat.GetColor("_BaseColor").maxColorComponent<0.001f)Debug.LogWarning("CORAL_BLACK_TINT "+mat.name);
     if(!mat||mat.shader.name!="Universal Render Pipeline/Lit")continue;
     if(!colonies.TryGetValue(mat,out var shared)){
      shared=new Material(mat){enableInstancing=true};
      colonies.Add(mat,shared);
     }
     slots[slot]=shared;
    }
    r.sharedMaterials=slots;
    continue;
   }
   if(r.gameObject.layer!=8)continue;
   var materials=r.sharedMaterials;bool changed=false;
   for(int i=0;i<materials.Length;i++){
    var m=materials[i];
    if(!m||m.shader.name!="Universal Render Pipeline/Lit"||m.renderQueue>2500||
       m.GetFloat("_Surface")!=0||m.GetFloat("_AlphaClip")!=0||m.GetFloat("_WorkflowMode")!=1||
       m.shaderKeywords.Any(k=>k!="_NORMALMAP"&&k!="_ENVIRONMENTREFLECTIONS_OFF"))continue;
    if(!variants.TryGetValue(m,out var fast)){
     fast=new Material(m){shader=shader,name=m.name+" (Quest opaque)"};
     if(m.IsKeywordEnabled("_NORMALMAP"))fast.EnableKeyword("_NORMALMAP");
     foreach(var property in new[]{"_BaseMap","_BumpMap"})
      if(fast.GetTexture(property)!=m.GetTexture(property))throw new Exception("Lost reef texture "+m.name);
     variants.Add(m,fast);
    }
    materials[i]=fast;changed=true;
   }
   if(changed){r.sharedMaterials=materials;count++;}
  }
  Debug.Log($"REEF_OPAQUE_FAST coralLit={colonies.Count} renderers={count} materials={variants.Count}");
 }
 [MenuItem("Underwater/Quest 3/Configure Android optimization")]
 public static void Configure(){
  OceanBuild.ConfigureXR();
  Directory.CreateDirectory("Assets/Ocean/Resources");if(!AssetDatabase.LoadAssetAtPath<Material>("Assets/Ocean/Resources/QuestRuntimeStandard.mat"))AssetDatabase.CreateAsset(new Material(ReefUrpMaterials.Lit),"Assets/Ocean/Resources/QuestRuntimeStandard.mat");
  var graphics=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);var included=graphics.FindProperty("m_AlwaysIncludedShaders");for(int i=included.arraySize-1;i>=0;i--){var sh=included.GetArrayElementAtIndex(i).objectReferenceValue as Shader;if(sh&&sh.name=="Standard"){included.GetArrayElementAtIndex(i).objectReferenceValue=null;included.DeleteArrayElementAtIndex(i);}}graphics.ApplyModifiedProperties();
  PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel32;PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevelAuto;
  PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.Vulkan});PlayerSettings.colorSpace=ColorSpace.Linear;
  var xr=OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);if(!xr)throw new Exception("Missing Android OpenXR settings");xr.renderMode=OpenXRSettings.RenderMode.SinglePassInstanced;var meta=xr.GetFeature<MetaQuestFeature>();if(!meta)throw new Exception("Missing Meta Quest feature");meta.enabled=true;EditorUtility.SetDirty(meta);EditorUtility.SetDirty(xr);
  foreach(string guid in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/UnderwaterArt"})){string path=AssetDatabase.GUIDToAssetPath(guid);if(AssetImporter.GetAtPath(path) is TextureImporter imp){var platform=imp.GetPlatformTextureSettings("Android");platform.name="Android";platform.overridden=true;bool coral=path.Contains("Secale_scan")||path.Contains("LivingCoral_")||path.Contains("BrainCoral_");platform.maxTextureSize=2048;platform.format=TextureImporterFormat.Automatic;platform.textureCompression=TextureImporterCompression.Uncompressed;imp.SetPlatformTextureSettings(platform);imp.mipmapEnabled=true;imp.streamingMipmaps=!coral;imp.filterMode=FilterMode.Trilinear;imp.anisoLevel=Mathf.Max(4,imp.anisoLevel);imp.SaveAndReimport();}}
  AssetDatabase.SaveAssets();Debug.Log("QUEST_CONFIGURED ARM64 IL2CPP Vulkan multiview uncompressed textures");
 }
 // Static proxies follow the original mesh transform even under nonuniform parents.
 // Keep each disconnected patch open and never make an entire garden a convex wall.
 public static void SaveContacts(){
  const string path="Assets/Scenes/Underwater_Realistic.unity";
  const string arch="Assets/prefab/Rock arch_v004.prefab";
  var obj=PrefabUtility.LoadPrefabContents(arch);
  try{
   var filter=obj.GetComponent<MeshFilter>();
   if(!obj.GetComponent<Collider>())obj.AddComponent<MeshCollider>().sharedMesh=filter.sharedMesh;
   obj.layer=8;
   if(!PrefabUtility.SaveAsPrefabAsset(obj,arch))throw new Exception("Arch save failed");
  }finally{PrefabUtility.UnloadPrefabContents(obj);}
  var scene=EditorSceneManager.OpenScene(path);
  AuditSolidGeometry();
  AddSceneryCollision(true);
  AssetDatabase.SaveAssets();
  if(!EditorSceneManager.SaveScene(scene))throw new Exception("Contact save failed");
  EditorSceneManager.OpenScene(path);
  AddSceneryCollision(false,true);
  AuditSolidGeometry();
  var a=GameObject.Find("Rock arch_v004").GetComponent<MeshCollider>();
  if(!a||a.convex||a.sharedMesh!=a.GetComponent<MeshFilter>().sharedMesh)throw new Exception("Arch mismatch");
  var bounds=a.bounds;
  bool hit=false;
  for(int axis=0;axis<3&&!hit;axis++)for(int i=1;i<16&&!hit;i++)for(int j=1;j<16&&!hit;j++){
   var origin=bounds.min;
   origin[(axis+1)%3]+=bounds.size[(axis+1)%3]*i/16;
   origin[(axis+2)%3]+=bounds.size[(axis+2)%3]*j/16;
   var direction=Vector3.zero;direction[axis]=1;
   hit=a.Raycast(new Ray(origin-direction,direction),out _,bounds.size[axis]+2);
  }
  if(!hit)throw new Exception("Arch failed raycast");
  Debug.Log("ARCH_RAYCAST_PASSED");
  var bodies=UnityEngine.Object.FindObjectsByType<ReefSphereBody>(FindObjectsSortMode.None);
  var overlaps=bodies.Where(b=>Physics.CheckSphere(b.WorldCenter,b.radius,ReefSphereBody.SolidMask,QueryTriggerInteraction.Ignore)).ToArray();
  Debug.Log($"CONTACT_ANIMALS bodies={bodies.Length} overlaps={overlaps.Length} lumen={bodies.Count(b=>b.name=="Lumen")} blocked="+string.Join(",",overlaps.Select(b=>b.name).Distinct()));
  foreach(var animal in UnityEngine.Object.FindObjectsByType<AnimalHeadCollision>(FindObjectsSortMode.None))
   if(animal.surfaces.Any(c=>!c||c is MeshCollider m&&!m.sharedMesh))throw new Exception("Missing head contact "+animal.name);
  ReefCollisionValidation.Run();
  LumenMovementValidation.Run();
  Debug.Log("CONTACTS_RELOADED");
 }
 static void AuditSolidGeometry(){
  int matched=0,boxes=0;
  var exceptions=new System.Collections.Generic.List<string>();
  foreach(var c in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)){
   if(!c.enabled||c.isTrigger||c.gameObject.layer!=8)continue;
   if(c is BoxCollider){boxes++;continue;}
   if(c is MeshCollider m&&!m.convex&&m.sharedMesh&&m.TryGetComponent<MeshFilter>(out var f)&&f.sharedMesh==m.sharedMesh)
    matched++;
   else exceptions.Add(c.name);
  }
  Debug.Log($"CONTACT_GEOMETRY matched={matched} boxes={boxes} other={string.Join(",",exceptions.Distinct())}");
 }
 static void AddSceneryCollision(bool save=false,bool verify=false){
  foreach(var box in UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None)){
   if(box.gameObject.layer!=8||box.isTrigger)continue;
   if(box.name.StartsWith("Weathered supplied anchor - ")||box.name=="Broken hull plank"||
      box.transform.Find("User coral replacements")){
    if(verify)throw new Exception("Redundant scenery box "+box.name);
    UnityEngine.Object.DestroyImmediate(box);
   }
  }
  int rocks=0,corals=0,plants=0,checkedCount=0;
  var other=new System.Collections.Generic.HashSet<string>();
  var anemone=GameObject.Find("Day 3 reef anemone");
  if(anemone&&!anemone.GetComponent<Collider>()){
   if(verify)throw new Exception("Missing anemone trigger");
   var trigger=anemone.AddComponent<SphereCollider>();
   trigger.isTrigger=true;trigger.center=Vector3.up*.08f;trigger.radius=.36f;
  }
  foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)){
   var mesh=f.sharedMesh;
   if(!mesh||!f.TryGetComponent<MeshRenderer>(out var r)||!r.enabled||r.forceRenderingOff)continue;
   bool plant=f.name.StartsWith("Plants_")||f.name=="Batched gap seagrass"||f.name=="Seagrass patch";
   bool rock=f.name.StartsWith("Rocks_")||f.name=="Porous reef outcrop"||f.name=="Grounded gap limestone"||f.name=="Reef foundation stone";
   rock|=f.name.StartsWith("Rock arch_v004")||f.name=="Eroded arch voussoir"||f.name.StartsWith("Continuous seabed")||f.name.EndsWith("stitched sand")||f.name=="Broken hull plank"||f.name=="Exposed hull rib"||f.name.Contains("weathered reef bed")||AssetDatabase.GetAssetPath(mesh).StartsWith("Assets/UnderwaterArt/upated Models/Stone/");
   bool coral=AssetDatabase.GetAssetPath(mesh).StartsWith("Assets/UnderwaterArt/upated Models/Corals/",StringComparison.Ordinal);
   rock|=f.name=="Supplied ship on trench floor"||
    (f.transform.parent&&f.transform.parent.name.StartsWith("Weathered supplied anchor - "));
   if(f.GetComponentInParent<Rigidbody>())continue;
   var group=f.GetComponentInParent<LODGroup>();
   if(group&&group.lodCount>0&&!Array.Exists(group.GetLODs()[0].renderers,item=>item==r))continue;
   if(!(rock||plant||coral)){
    if(verify&&!f.GetComponentInParent<Collider>()&&!f.GetComponentInParent<SeaLife>())other.Add(f.name);
    continue;
   }
   checkedCount++;
   var child=f.gameObject;
   var collider=f.GetComponent<MeshCollider>();
   // OctopusRestRepair pairs the extended seabed safety margin with a raised sand patch.
   if(f.name.StartsWith("Continuous seabed")&&f.transform.Find("Octopus resting sand support") is Transform patch){
    var support=patch.GetComponent<MeshCollider>();
    if(!collider||!collider.sharedMesh||!support||!support.sharedMesh||!support.enabled||
       !collider.enabled||collider.isTrigger||support.isTrigger||child.layer!=8||patch.gameObject.layer!=8)
     throw new Exception("Invalid resting sand contacts");
    continue;
   }
   if(verify){
    if(!collider||!collider.enabled||collider.isTrigger||collider.convex||collider.sharedMesh!=mesh||
       (plant?child.layer==8:child.layer!=8)||f.GetComponents<Collider>().Length!=1)
     throw new Exception("Invalid scenery contact "+f.name);
    continue;
   }
   if(!plant&&child.layer!=8)child.layer=8;
   if(!collider)collider=child.AddComponent<MeshCollider>();
   // Flexible blades support explicit spatial queries without stopping swimmers.
   if(plant)collider.excludeLayers=~0;
   // Keep one shared LOD0 surface on the mesh transform through every visual LOD.
   if(collider.sharedMesh!=mesh)collider.sharedMesh=mesh;
   if(save&&PrefabUtility.IsPartOfPrefabInstance(child))PrefabUtility.RecordPrefabInstancePropertyModifications(child);
   if(plant)plants++;else if(rock)rocks++;else corals++;
  }
  Physics.SyncTransforms();
  if(verify){File.WriteAllLines("OtherRenderers.txt",other);Debug.Log("CONTACT_CHECKED "+checkedCount);}
  if(!verify)Debug.Log($"REEF_CONTACT rocks={rocks} coralMeshes={corals} plantPatches={plants}");
 }
 internal static void OptimizeScene(){
  AddSceneryCollision();
  foreach(var optics in UnityEngine.Object.FindObjectsByType<ReefOptics>(FindObjectsSortMode.None))UnityEngine.Object.DestroyImmediate(optics);
  foreach(var camera in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))camera.depthTextureMode=DepthTextureMode.None;
  // Creature LODs are selected after mobile materials have been prepared.
  long before=Triangles();int colonies=0;
  colonies=UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Length;
  // Preserve authored near rock geometry; scenery LODs own distance meshes.
  var distanceMeshes=new System.Collections.Generic.Dictionary<Mesh,Mesh>();
  long fullTriangles=0,distanceTriangles=0;
  foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){
   // Replaced corals retain disabled renderers for gameplay and collision roots.
   if(!r.enabled||r.forceRenderingOff)continue;
   // Small procedural colonies otherwise submit their full mesh across the whole 82 m vista.
   if(r.name.StartsWith("Living coral |") || r.name=="Seagrass patch" || r.name=="Trailing tentacle"){
    var detail=r.GetComponent<LODGroup>();if(!detail)detail=r.gameObject.AddComponent<LODGroup>();
    float cutoff=Mathf.Clamp(r.bounds.size.magnitude/90f,.0002f,.016f);
    detail.SetLODs(new[]{new LOD(cutoff,new Renderer[]{r})});
    detail.RecalculateBounds();
    if(r.name.StartsWith("Living coral |")){
     var full=r.GetComponent<MeshFilter>().sharedMesh;
     if(!distanceMeshes.TryGetValue(full,out var low)){
      low=CoralDistanceMesh.Create(full,16);distanceMeshes.Add(full,low);
     }
     var child=new GameObject("Distant colony");
     child.transform.SetParent(r.transform,false);
     child.AddComponent<MeshFilter>().sharedMesh=low;
     var distant=child.AddComponent<MeshRenderer>();distant.sharedMaterial=r.sharedMaterial;
     distant.shadowCastingMode=ShadowCastingMode.Off;distant.reflectionProbeUsage=ReflectionProbeUsage.Off;
     float visibleSize=detail.size*Mathf.Max(Mathf.Abs(r.transform.lossyScale.x),Mathf.Abs(r.transform.lossyScale.z));
     // Keep touch-distance detail; use the same colony envelope sooner at mid range.
     detail.SetLODs(new[]{new LOD(.09f,new Renderer[]{r}),new LOD(Mathf.Min(.025f,visibleSize*.005f),new Renderer[]{distant})});
     detail.RecalculateBounds();
     fullTriangles+=(long)full.GetIndexCount(0)/3;distanceTriangles+=(long)low.GetIndexCount(0)/3;
    }
   }   bool reefShadow=r.name.StartsWith("Porous reef")||r.name.StartsWith("Eroded arch")||r.name.StartsWith("Living coral |")||r.name.StartsWith("Coral_")||r.name.StartsWith("CoralLow_")||r.name.StartsWith("Rocks_")||r.name=="Reef foundation stone"||r.name=="Grounded gap limestone";
   for(var parent=r.transform;parent;parent=parent.parent)if(parent.name.StartsWith("Scanned ")||parent.name.Contains("weathered reef bed"))reefShadow=true;
   r.shadowCastingMode=reefShadow?ShadowCastingMode.On:ShadowCastingMode.Off;r.receiveShadows=true;
   r.reflectionProbeUsage=ReefVisualQuality.IsFish(r)?ReflectionProbeUsage.Simple:ReflectionProbeUsage.Off;r.lightProbeUsage=LightProbeUsage.Off;
   foreach(var m in r.sharedMaterials)if(m)m.enableInstancing=true;
  }
  Debug.Log($"CORAL_DISTANCE_TRIANGLES full={fullTriangles} distant={distanceTriangles}");
  // Serialize the mobile materials in the built scene, preserving source assets.
  var mobileShader=Resources.Load<Shader>("QuestReef");
  if(!mobileShader)throw new Exception("Missing Quest reef shader");
  var mobileMaterials=new System.Collections.Generic.Dictionary<(Material,bool),Material>();
  foreach(var renderer in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)){
   var materials=renderer.sharedMaterials;bool changed=false;
   for(int i=0;i<materials.Length;i++){
    var source=materials[i];if(!source||source.shader.name!="Underwater/Reef Surface")continue;
    bool closed=renderer.name=="Porous reef outcrop"||renderer.name=="Eroded arch voussoir"||renderer.name=="Reef foundation stone"||renderer.name.StartsWith("Continuous seabed");
    for(var parent=renderer.transform;parent;parent=parent.parent)if(parent.name.StartsWith("Scanned ")||parent.name.StartsWith("Photogrammetry | weathered reef bed"))closed=true;
    var key=(source,closed);
    if(!mobileMaterials.TryGetValue(key,out var mobile)){
     mobile=new Material(source){shader=mobileShader,name=source.name+(closed?" Quest solid":" Quest two-sided"),enableInstancing=true};
     mobile.SetFloat("_Cull",closed?2:0);
     if(source.HasProperty("_WorldMapping")&&source.GetFloat("_WorldMapping")>.5f)mobile.EnableKeyword("REEF_WORLD_MAPPING");else mobile.DisableKeyword("REEF_WORLD_MAPPING");
     mobileMaterials.Add(key,mobile);
    }
    materials[i]=mobile;changed=true;
   }
   if(changed)renderer.sharedMaterials=materials;
  }
  Debug.Log("QUEST_MATERIALS_BAKED count="+mobileMaterials.Count);
  ReefVisualQuality.ApplyFishMaterials(false);
  QuestShadowBudget.Apply();
  foreach(var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None)){light.shadows=light==RenderSettings.sun?LightShadows.Soft:LightShadows.None;if(light.type!=LightType.Directional)light.renderMode=LightRenderMode.ForceVertex;}
  // The diver's nearby cloud is already seeded. Do not also fast-forward each
  // 22-second environmental emitter on load or its first visible head turn.
  foreach(var ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)){var main=ps.main;main.prewarm=false;main.cullingMode=ParticleSystemCullingMode.Pause;main.maxParticles=Mathf.Min(main.maxParticles,45);var emission=ps.emission;emission.rateOverTime=2;}
  if(!UnityEngine.Object.FindFirstObjectByType<QuestReefPerformance>())new GameObject("Quest 3 performance profile").AddComponent<QuestReefPerformance>();
  ReefClarityAudit.OptimizeGeometry();
  QuestSceneryBudget.Apply();
  SeagrassDistanceMesh.Install();
  // Scenery simplification can create new coincident faces across UV seams.
  ReefClarityAudit.OptimizeGeometry();
  foreach(var group in UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)){if(!group.enabled)continue;var stable=group.GetComponent<ReefStableLod>();if(!stable)stable=group.gameObject.AddComponent<ReefStableLod>();if(ReefStableLod.IsVegetation(group))stable.detailDistances=new Vector3(5.5f,13,75);else if(stable.boundedScenery)stable.detailDistances=new Vector3(6,18,95);ReefStableLod.ExtendViewingRange(group);}
  QuestCoralDetail.Apply();FishDistanceMesh.Install();ReefLodReview.ApplyGroups();QuestCoralDetail.MarkRigidBatching();
  QuestCoralDetail.PrepareCorals(UnityEngine.Object.FindFirstObjectByType<ReefAtmosphere>());
  AddRockFogLevels();
  ConfigureFogLevels();
  PrepareTransparentAnimals();
  PrepareStreaming();

  // Serialize the fog mode in the build scene so automatic shader stripping
  // retains the native linear-fog variants used at runtime.
  var atmosphere=UnityEngine.Object.FindFirstObjectByType<ReefAtmosphere>();if(atmosphere)atmosphere.Apply(Camera.main);
  Debug.Log($"QUEST_SCENE_OPTIMIZED colonies={colonies} meshTrianglesAllLODsBefore={before} after={Triangles()}");
 }
 static void PrepareStreaming(){
  var profile=UnityEngine.Object.FindFirstObjectByType<QuestReefPerformance>();
  if(!profile)return;
  profile.streamTargets=CollectStreamingTargets();
  Debug.Log("QUEST_STREAM_TEXTURES="+profile.streamTargets.Length);
 }
 internal static QuestReefPerformance.StreamTarget[] CollectStreamingTargets(){
  var users=new System.Collections.Generic.Dictionary<Texture2D,System.Collections.Generic.HashSet<Renderer>>();
  foreach(var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)){
   if(!r.enabled||!(r is MeshRenderer||r is SkinnedMeshRenderer))continue;
   foreach(var mat in r.sharedMaterials){
    if(!mat)continue;
    foreach(int id in mat.GetTexturePropertyNameIDs()){
     if(!(mat.GetTexture(id) is Texture2D tex)||!tex.streamingMipmaps)continue;
     int size=Mathf.Max(tex.width,tex.height);
     if(size<1024||(size==1024&&r.gameObject.layer!=8))continue;
     if(!users.TryGetValue(tex,out var set))users[tex]=set=new();
     set.Add(r);
    }
   }
  }
  var targets=new System.Collections.Generic.List<QuestReefPerformance.StreamTarget>();
  foreach(var item in users){
   var renderers=new Renderer[item.Value.Count];
   item.Value.CopyTo(renderers);
   targets.Add(new(){texture=item.Key,users=renderers});
  }
  return targets.ToArray();
 }
 static long Triangles(){long count=0;foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))if(f.sharedMesh)for(int s=0;s<f.sharedMesh.subMeshCount;s++)count+=(long)f.sharedMesh.GetIndexCount(s)/3;return count;}
 // Keep the source assets and the Clear scene on their authored shaders.
 static void PrepareTransparentAnimals(){
  var scene=SceneManager.GetActiveScene();
  if(scene.path!="Assets/Scenes/Underwater_Realistic.unity")return;
  var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/UnderwaterArt/Shaders/ReefQuestTissue.shader");
  if(!shader||ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("Quest tissue shader unavailable");
  var copies=new System.Collections.Generic.Dictionary<Material,Material>();
  int count=0;
  foreach(var root in scene.GetRootGameObjects())
  foreach(var renderer in root.GetComponentsInChildren<Renderer>(true)){
   var slots=renderer.sharedMaterials;
   bool changed=false;
   for(int i=0;i<slots.Length;i++){
    var source=slots[i];
    if(!source||!source.shader||source.shader.name!="Underwater/Fogged Transparent Lit")continue;
    if(!copies.TryGetValue(source,out var copy)){
     copy=new Material(shader){name=source.name,renderQueue=source.renderQueue,enableInstancing=true};
     copy.SetTexture("_BaseMap",source.GetTexture("_BaseMap"));
     copy.SetTextureScale("_BaseMap",source.GetTextureScale("_BaseMap"));
     copy.SetTextureOffset("_BaseMap",source.GetTextureOffset("_BaseMap"));
     copy.SetColor("_BaseColor",source.GetColor("_BaseColor"));
     copy.SetColor("_EmissionColor",source.GetColor("_EmissionColor"));
     copy.SetFloat("_Cull",source.GetFloat("_Cull"));
     copies.Add(source,copy);
    }
    slots[i]=copy;
    changed=true;
   }
   if(changed){renderer.sharedMaterials=slots;count++;}
  }
  Debug.Log($"QUEST_TISSUE materials={copies.Count} renderers={count}");
 }
 // Some fixed rocks have only a source mesh. Keep that mesh until the
 // shared fog-safe cutoff. Never claim an existing group's renderers.
 static void AddRockFogLevels(){
  var scene=SceneManager.GetActiveScene();
  if(scene.path!="Assets/Scenes/Underwater_Realistic.unity")return;
  var owned=new System.Collections.Generic.HashSet<Renderer>();
  foreach(var group in UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include,FindObjectsSortMode.None))
   foreach(var level in group.GetLODs())foreach(var renderer in level.renderers)owned.Add(renderer);
  int added=0;
  foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){
   if(r.gameObject.scene!=scene||r.gameObject.layer!=8||!r.enabled||r.forceRenderingOff||owned.Contains(r))continue;
   if(r.name!="Grounded gap limestone"&&r.name!="Reef foundation stone"&&r.name!="Rock arch_v004"&&!r.name.StartsWith("Rocks_",StringComparison.Ordinal))continue;
   if(r.GetComponentInParent<LODGroup>()||r.shadowCastingMode==ShadowCastingMode.ShadowsOnly)continue;
   var group=r.gameObject.AddComponent<LODGroup>();
   group.SetLODs(new[]{new LOD(.01f,new Renderer[]{r})});
   r.gameObject.AddComponent<ReefStableLod>();
   added++;
  }
  Debug.Log($"ROCK_FOG_LEVELS added={added}");
 }
 // Keep moving objects on the shared full-detail path.
 // A 120 degree horizontal and vertical field covers a 69 m corner ray
 // at 26 m fog depth. Reserve 80 m plus the entire group radius.
 public static void ConfigureFogLevels(){
  int eligible=0;
  foreach(var stable in UnityEngine.Object.FindObjectsByType<ReefStableLod>(FindObjectsSortMode.None)){
   stable.questFogLevels=false;
   var g=stable.GetComponent<LODGroup>();
   if(!g||!g.enabled||g.lodCount==0)continue;
   ReefStableLod.ConfigureCoral(g);
   if(g.GetComponentInParent<SeaLife>())continue;
   var levels=g.GetLODs();
   if(System.Array.Exists(levels,l=>System.Array.Exists(l.renderers,r=>!(r is MeshRenderer)||!r.enabled||r.forceRenderingOff)))continue;
   stable.questFogLevels=true;
   ReefStableLod.Pin(g);
   eligible++;
  }
  Debug.Log("QUEST_FOG_LEVELS native="+eligible);
 }
 public static void Manta(){RealisticReefBuilder.MantaUpgrade();}
 public static void Performance(){EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");ReefCollisionValidation.Run();FishMotionValidation.Run();var school=UnityEngine.Object.FindFirstObjectByType<FishSchool>();school.Initialize();for(int i=0;i<720;i++)school.Simulate(1f/72);if(school.FlockingPasses>110)throw new Exception("Flocking cadence regression");Debug.Log("PERFORMANCE_VALIDATED flockingPasses="+school.FlockingPasses+" over720Frames noPlayerBuild=true");}
 public static void GloveTravelCheck(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  var motor=UnityEngine.Object.FindFirstObjectByType<DiverCollisionMotor>();motor.Initialize();
  int clear=0;
  foreach(var center in OceanWorld.Centers)if(motor.TryTeleport(center))clear++;
  var camera=Camera.main;
  foreach(bool left in new[]{true,false}){
   var hand=ScubaGlove.Create(camera.transform,left);
   var renderer=hand.GetComponentInChildren<SkinnedMeshRenderer>();
   if(renderer.sharedMesh.blendShapeCount!=48||renderer.sharedMesh.vertexCount<1000)throw new Exception("Incomplete glove mesh");
   hand.Animate(1,0,1);
   if(Mathf.Abs(renderer.GetBlendShapeWeight(0)-100)>.01f||Mathf.Abs(renderer.GetBlendShapeWeight(1)-16)>.01f)throw new Exception("Trigger pose failed");
   hand.Animate(0,1,1);
   if(Mathf.Abs(renderer.GetBlendShapeWeight(0)-10)>.01f||Mathf.Abs(renderer.GetBlendShapeWeight(1)-100)>.01f)throw new Exception("Grip pose failed");
   hand.Animate(0,0,1);
   if(Mathf.Abs(renderer.GetBlendShapeWeight(0)-10)>.01f||Mathf.Abs(renderer.GetBlendShapeWeight(1)-16)>.01f)throw new Exception("Relaxed idle pose failed");
  }
  Debug.Log($"GLOVE_TRAVEL_CHECK two hands passed; clear habitat destinations={clear}/8");
 } public static void GrabCheck(){
  EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");
  var diver=UnityEngine.Object.FindFirstObjectByType<Diver>();
  var hand=new GameObject("Grab test hand").transform;
  var fish=Array.FindAll(UnityEngine.Object.FindObjectsByType<SeaLife>(FindObjectsSortMode.None),f=>f.grabbable&&f.kind=="Clownfish");
  if(fish.Length<2)throw new Exception("Expected scoopable reef fish");
  fish=new[]{fish[0],fish[1]};
  fish=new[]{fish[0],fish[1]};
  for(int i=0;i<fish.Length;i++){fish[i].transform.position=hand.position+Vector3.right*(i==0?.4f:.03f);var touch=fish[i].GetComponent<FishTouchBody>();if(touch)touch.touchCollider.enabled=true;}Physics.SyncTransforms();
  diver.UpdateGrab(true,hand,fish);
  var nearest=fish[fish.Length-1];
  if(!nearest.IsHeld||Array.FindAll(fish,f=>f.IsHeld).Length!=1)throw new Exception("Grip failed to select one nearest fish");
  nearest.Release();diver.UpdateGrab(true,hand,fish);
  if(Array.Exists(fish,f=>f.IsHeld))throw new Exception("Grip reacquired after escape");
  diver.UpdateGrab(false,hand,fish);diver.UpdateGrab(true,hand,fish);diver.UpdateGrab(false,hand,fish);
  if(Array.Exists(fish,f=>f.IsHeld))throw new Exception("Fish still held after release");
  Debug.Log("CLOWNFISH_GRAB_VALIDATED");
 } public static void Immersion(){ImmersionPreview.Run();}
 public static void Validate(){Configure();EditorSceneManager.OpenScene("Assets/Scenes/Underwater_Realistic.unity");OptimizeScene();RealisticReefBuilder.ValidateScene();ReefCollisionValidation.Run();FishMotionValidation.Run();}
 public static void Build(){Configure();Directory.CreateDirectory("Builds/Quest3");var report=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/Underwater_Realistic.unity"},"Builds/Quest3/Underwater-Quest3.apk",BuildTarget.Android,Environment.GetEnvironmentVariable("REEF_CLEAN_BUILD")=="1"?BuildOptions.CleanBuildCache:BuildOptions.None);if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Quest build failed: "+report.summary.result);Debug.Log("QUEST_BUILD_SUCCESS bytes="+report.summary.totalSize);}
}
}
