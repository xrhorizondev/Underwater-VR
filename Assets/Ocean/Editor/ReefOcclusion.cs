using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Underwater.Editor {
// Re-run after changing reef geometry or its placement.
public static class ReefOcclusion {
 const string ScenePath = "Assets/Scenes/Underwater_Realistic.unity";
 const string AreaName = "Reef occlusion viewing volume";
 const StaticEditorFlags Mask = StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;

 static bool Animal(Renderer r) =>
  r.GetComponentInParent<SeaLife>(true) || r.GetComponentInParent<FishAgent>(true) ||
  r.GetComponentInParent<FishSchool>(true) || r.GetComponentInParent<AnimalHeadCollision>(true);

 // Include renderers generated during Android scene processing.
 internal static void ConfigureQuest(UnityEngine.SceneManagement.Scene scene) {
  int animals=0, others=0;
  foreach(var root in scene.GetRootGameObjects()) {
   foreach(var camera in root.GetComponentsInChildren<Camera>(true)) camera.useOcclusionCulling=true;
   foreach(var r in root.GetComponentsInChildren<Renderer>(true)) {
    bool animal=Animal(r);
    r.allowOcclusionWhenDynamic=!animal;
    if(!animal){others++;continue;}
    var flags=GameObjectUtility.GetStaticEditorFlags(r.gameObject);
    if((flags & Mask)!=0) GameObjectUtility.SetStaticEditorFlags(r.gameObject,flags & ~Mask);
    animals++;
   }
  }
  Debug.Log($"REEF_OCCLUSION_QUEST animalRenderersExcluded={animals} otherRenderers={others}");
 }

 [MenuItem("Underwater/Occlusion/Configure and bake reef")]
 public static void Bake() {
  if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
  var scene = EditorSceneManager.OpenScene(ScenePath);
  int occluders = 0, occludees = 0;
  Bounds floor = default;
  bool hasFloor = false;
  foreach (var root in scene.GetRootGameObjects())
   foreach (var renderer in root.GetComponentsInChildren<Renderer>(true)) {
    // Explicit scenery allowlist: creatures, rig, interactive props and shader-
    // animated vegetation must never become baked occluders.
    string n = renderer.name;
    bool solid = n == "Porous reef outcrop" || n == "Eroded arch voussoir" ||
     n == "Reef foundation stone" || n == "Grounded gap limestone" || n.StartsWith("Continuous seabed");
    bool scenery = solid || n.StartsWith("Living coral |") || n == "Seagrass patch" ||
     n == "Broken hull plank";
    bool animal=Animal(renderer);
    if (animal || renderer is SkinnedMeshRenderer || !renderer.enabled || renderer.forceRenderingOff ||
        !renderer.gameObject.activeInHierarchy || renderer is ParticleSystemRenderer) { solid = false; scenery = false; }
    var flags = GameObjectUtility.GetStaticEditorFlags(renderer.gameObject) & ~Mask;
    if (scenery) { flags |= StaticEditorFlags.OccludeeStatic; occludees++; }
    if (solid) { flags |= StaticEditorFlags.OccluderStatic; occluders++; }
    GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, flags);
    renderer.allowOcclusionWhenDynamic = !animal;
    if (n.StartsWith("Continuous seabed")) {
     if (!hasFloor) { floor = renderer.bounds; hasFloor = true; }
     else floor.Encapsulate(renderer.bounds);
    }
   }
  if (!hasFloor || occluders == 0) throw new InvalidOperationException("Reef floor/occluders missing.");
  var volume = GameObject.Find(AreaName);
  if (!volume) volume = new GameObject(AreaName);
  var area = volume.GetComponent<OcclusionArea>();
  if (!area) area = volume.AddComponent<OcclusionArea>();
  // Include the entire legal dive footprint, the seabed and the water ceiling.
  var min = new Vector3(-45, floor.min.y - 2, -17);
  var max = new Vector3(45, 8, 249);
  volume.transform.position = (min + max) * .5f;
  area.center = Vector3.zero;
  area.size = max - min;
  var serializedArea = new SerializedObject(area);
  var viewVolume = serializedArea.FindProperty("m_IsViewVolume");
  if (viewVolume == null) throw new InvalidOperationException("Occlusion view-volume property missing.");
  viewVolume.boolValue = true;
  serializedArea.ApplyModifiedPropertiesWithoutUndo();
  foreach (var root in scene.GetRootGameObjects())
   foreach (var camera in root.GetComponentsInChildren<Camera>(true)) camera.useOcclusionCulling = true;
  StaticOcclusionCulling.smallestOccluder = 2f;
  StaticOcclusionCulling.smallestHole = .25f;
  StaticOcclusionCulling.backfaceThreshold = 100f;
  EditorSceneManager.MarkSceneDirty(scene);
  EditorSceneManager.SaveScene(scene);
  Debug.Log($"REEF_OCCLUSION_CONFIGURED occluders={occluders} occludees={occludees} volume={area.size}");
  if (!StaticOcclusionCulling.Compute()) throw new InvalidOperationException("Occlusion bake failed.");
  EditorApplication.update += FinishBake;
 }
 static void FinishBake() {
  if (StaticOcclusionCulling.isRunning) return;
  EditorApplication.update -= FinishBake;
  EditorSceneManager.SaveOpenScenes();
  AssetDatabase.SaveAssets();
  // umbraDataSize can report zero in batch mode. Verify persisted PVS and
  // the scene reference instead of relying on the editor's statistics cache.
  const string dataPath = "Assets/Scenes/Underwater_Realistic/OcclusionCullingData.asset";
  string data = File.Exists(dataPath) ? File.ReadAllText(dataPath) : "";
  var pvs = Regex.Match(data, @"m_PVSData: ([0-9a-fA-F]+)");
  string guid = AssetDatabase.AssetPathToGUID(dataPath);
  bool valid = pvs.Success && pvs.Groups[1].Length > 256 &&
   File.ReadAllText(ScenePath).Contains("guid: " + guid) &&
   AssetDatabase.LoadMainAssetAtPath(dataPath);
  if (valid) Debug.Log($"REEF_OCCLUSION_BAKED pvsBytes={pvs.Groups[1].Length / 2} assetBytes={new FileInfo(dataPath).Length}");
  else Debug.LogError("Occlusion bake produced no data.");
  if (Application.isBatchMode) EditorApplication.Exit(valid ? 0 : 1);
 }
}
}
