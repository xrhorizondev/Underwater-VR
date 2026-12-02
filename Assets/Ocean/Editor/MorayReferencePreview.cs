using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Underwater.Editor {
public static class MorayReferencePreview {
    const string Scene = "Assets/Scenes/Moray_Reference_Preview.unity";
    [MenuItem("Underwater/Open reference moray preview")]
    public static void Open() {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(Scene);
    }
    public static void Create() {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var wrapper = new GameObject("Reference moray - preview only");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UnderwaterArt/TripoMoray/TripoMoray.fbx"));
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.transform.SetParent(wrapper.transform, false);
        var transforms = model.GetComponentsInChildren<Transform>();
        var head = transforms.Single(t => t.name == "Head");
        var tail = transforms.Single(t => t.name == "Spine11");
        var jaw = transforms.Single(t => t.name == "Jaw");
        wrapper.transform.rotation = Quaternion.Inverse(Quaternion.LookRotation(head.position - tail.position,
            Vector3.up));
        foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>()) {
            var repaired = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/UnderwaterArt/ReferenceMatchedMoray/MoraySeamSafeMain.asset");
            if (repaired) skin.sharedMesh = repaired;
            skin.quality = SkinQuality.Bone4;
            skin.sharedMaterials = Enumerable.Range(0, skin.sharedMesh.subMeshCount).Select(i => AssetDatabase.LoadAssetAtPath<Material>("Assets/UnderwaterArt/TripoMoray/" + (i == 0 ? "TripoMoray.mat" : "MouthLining.mat"))).ToArray();
            skin.updateWhenOffscreen = true;
        }
        var motion = model.AddComponent<MorayReferenceMotion>();
        motion.Sample(0);
        var skins = model.GetComponentsInChildren<SkinnedMeshRenderer>();
        var bounds = new Bounds(head.position, Vector3.zero);
        foreach (var skin in skins) {
            var mesh = skin.sharedMesh; var weights = mesh.boneWeights; var vertices = mesh.vertices;
            var matrices = skin.bones.Select((b,i) => b.localToWorldMatrix * mesh.bindposes[i]).ToArray();
            for (int i = 0; i < vertices.Length; i++) {
                var w = weights[i]; var p = vertices[i];
                bounds.Encapsulate(matrices[w.boneIndex0].MultiplyPoint3x4(p)*w.weight0 + matrices[w.boneIndex1].MultiplyPoint3x4(p)*w.weight1 + matrices[w.boneIndex2].MultiplyPoint3x4(p)*w.weight2 + matrices[w.boneIndex3].MultiplyPoint3x4(p)*w.weight3);
            }
        }
        float fit = 2.5f / bounds.size.magnitude;
        wrapper.transform.localScale *= fit;
        bounds.center *= fit; bounds.size *= fit;
        var camera = new GameObject("Preview camera").AddComponent<Camera>(); camera.tag = "MainCamera";
        camera.transform.position = bounds.center + new Vector3(bounds.size.magnitude * .85f, bounds.size.magnitude * .24f, bounds.size.magnitude * .25f);
        camera.transform.LookAt(bounds.center); camera.nearClipPlane = .01f; camera.farClipPlane = 100;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.018f, .055f, .075f);
        RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.gray;
        var light = new GameObject("Soft key").AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.2f; light.transform.rotation = Quaternion.Euler(40, -50, 0);
        motion.ResetPose();
        EditorSceneManager.SaveScene(scene, Scene);
        motion.Sample(0);
        Directory.CreateDirectory("Renders/MorayReference");
        var bonePositions = transforms.Select(t => t.localPosition).ToArray();
        var boneScales = transforms.Select(t => t.localScale).ToArray();
        foreach (bool resting in new[] { false, true }) {
            motion.resting = resting; motion.Sample(0); var start = transforms.Select(t => t.localRotation).ToArray();
            float moved = 0;
            for (int f = 0; f <= 240; f++) {
                motion.Sample(f / 60f);
                for (int i = 0; i < transforms.Length; i++) {
                    if (Vector3.Distance(transforms[i].localPosition, bonePositions[i]) > .00001f || Vector3.Distance(transforms[i].localScale, boneScales[i]) > .00001f) throw new Exception("Bone stretched");
                    moved = Mathf.Max(moved, Quaternion.Angle(start[i], transforms[i].localRotation));
                }
                if (f < 240) Capture(camera, "Renders/MorayReference/" + (resting ? "Rest" : "Swim") + f.ToString("D3") + ".png");
            }
            float seam = transforms.Select((t,i) => Quaternion.Angle(start[i], t.localRotation)).Max();
            if (moved < (resting ? 3 : 10) || seam > .05f) throw new Exception("Frozen motion or loop seam: " + moved + "/" + seam);
            Debug.Log("MORAY_REFERENCE_PASS resting=" + resting + " rotationDegrees=" + moved + " seamDegrees=" + seam + " boneLengthsAndScalesPreserved=true");
        }
        motion.resting = false; motion.Sample(0);
        File.WriteAllText("Renders/MorayReference/Validation.txt", "PASS: swim and resting modes sampled at 60 Hz over 4 seconds; loop seam < 0.05 degrees; visible rotation; all bone positions and scales preserved.\n");
        Debug.Log("MORAY_REFERENCE_PREVIEW_CREATED " + Scene);
    }
    static void Capture(Camera camera, string path) {
        // Batch rendering has no player loop between samples. Bake current world
        // vertices explicitly so every captured frame reflects its sampled pose.
        var skins = UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None);
        var temporary = new System.Collections.Generic.List<GameObject>();
        foreach (var skin in skins) {
            var mesh = UnityEngine.Object.Instantiate(skin.sharedMesh);
            var weights = mesh.boneWeights; var vertices = mesh.vertices;
            var matrices = skin.bones.Select((b,i) => b.localToWorldMatrix * mesh.bindposes[i]).ToArray();
            for (int i = 0; i < vertices.Length; i++) {
                var w = weights[i]; var p = vertices[i];
                vertices[i] = matrices[w.boneIndex0].MultiplyPoint3x4(p)*w.weight0 + matrices[w.boneIndex1].MultiplyPoint3x4(p)*w.weight1 + matrices[w.boneIndex2].MultiplyPoint3x4(p)*w.weight2 + matrices[w.boneIndex3].MultiplyPoint3x4(p)*w.weight3;
            }
            mesh.vertices = vertices; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var copy = new GameObject("Sampled render"); copy.AddComponent<MeshFilter>().sharedMesh = mesh;
            copy.AddComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
            skin.enabled = false; temporary.Add(copy);
        }
        var rt = new RenderTexture(960, 600, 24); camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt;
        var image = new Texture2D(960, 600, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, 960, 600), 0, 0); image.Apply();
        File.WriteAllBytes(path, image.EncodeToPNG()); camera.targetTexture = null; RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(image); UnityEngine.Object.DestroyImmediate(rt);
        foreach (var copy in temporary) { UnityEngine.Object.DestroyImmediate(copy.GetComponent<MeshFilter>().sharedMesh); UnityEngine.Object.DestroyImmediate(copy); }
        foreach (var skin in skins) skin.enabled = true;
    }
}
}
