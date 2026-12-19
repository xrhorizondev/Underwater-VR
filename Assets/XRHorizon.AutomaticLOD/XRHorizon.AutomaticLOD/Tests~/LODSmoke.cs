using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace XRHorizon.AutomaticLOD.Editor
{
    public static class LODSmoke
    {
        static void Check(bool value, string message)
        {
            if (!value) throw new Exception("LOD FAIL " + message);
        }

        public static void Run()
        {
            Check(Application.isBatchMode && Application.dataPath.Contains("XRHorizonLOD_"),
                "Run only in a disposable XRHorizonLOD_ test project");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var a = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            a.name = "Source";
            var b = UnityEngine.Object.Instantiate(a);
            b.SetActive(false);
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.AddComponent<Animator>();
            var d = GameObject.CreatePrimitive(PrimitiveType.Cube);
            d.AddComponent<LODGroup>();
            var config = new LODConfiguration();
            var mesh = a.GetComponent<MeshFilter>().sharedMesh;
            var original = mesh.triangles;
            var material = a.GetComponent<MeshRenderer>().sharedMaterial;
            Check(SceneScanner.Scan(config).Count(x => x.Eligible) == 2, "eligibility");
            var report = LODGenerator.Generate(config, false);
            Check(report.completed == 2 && report.assets == 4 && report.failed == 0, "generation " + report.firstError);
            var levels = a.GetComponent<LODGroup>().GetLODs();
            Check(levels.Length == 5 && levels[0].renderers[0] == a.GetComponent<MeshRenderer>(), "LOD0");
            for (int i = 1; i < levels.Length; i++)
            {
                var r = levels[i].renderers[0];
                var lod = r.GetComponent<MeshFilter>().sharedMesh;
                Check(AssetDatabase.Contains(lod) && r.sharedMaterial == material, "asset and material");
                Check(lod == b.GetComponent<LODGroup>().GetLODs()[i].renderers[0].GetComponent<MeshFilter>().sharedMesh, "sharing");
                Check(r.transform.parent == a.transform && levels[i].screenRelativeTransitionHeight == config.heights[i], "group");
            }
            Check(report.triangles[4] < report.triangles[0] && report.triangles[4] > 0, "reduction");
            Check(original.SequenceEqual(mesh.triangles) && a.GetComponent<MeshFilter>().sharedMesh == mesh, "original");
            Check(SceneScanner.Scan(config).All(x => !x.Eligible), "repeat scan");
            config.skipExisting = false;
            Check(SceneScanner.Scan(config).Count(x => x.Eligible) == 2, "refresh scan");
            Undo.PerformUndo();
            Check(!a.GetComponent<LODGroup>() && a.transform.childCount == 0 && !b.GetComponent<LODGroup>(), "undo");
            Undo.PerformRedo();
            Check(a.GetComponent<LODGroup>() && a.transform.childCount == 4, "redo");
            config.saveAssets = false;
            config.heights[4] = .02f;
            var refreshed = LODGenerator.Generate(config, false);
            Check(refreshed.completed == 2 && a.transform.childCount == 4 &&
                a.GetComponent<LODGroup>().GetLODs()[4].screenRelativeTransitionHeight == .02f, "refresh");
            Undo.PerformUndo();
            Check(a.GetComponent<LODGroup>().GetLODs()[4].screenRelativeTransitionHeight == .01f, "undo refresh");
            var multi = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            multi.name = "Two slots";
            var split = UnityEngine.Object.Instantiate(mesh);
            int half = original.Length / 6 * 3;
            split.subMeshCount = 2;
            split.SetTriangles(original.Take(half).ToArray(), 0);
            split.SetTriangles(original.Skip(half).ToArray(), 1);
            multi.GetComponent<MeshFilter>().sharedMesh = split;
            multi.GetComponent<MeshRenderer>().sharedMaterials = new[] { material, material };
            config.skipExisting = true;
            config.generateLightmapUVs = true;
            var added = LODGenerator.Generate(config, false);
            Check(added.completed == 1 && added.assets == 0, "scene-only " + added.firstError);
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/Check.unity");
            Check(EditorSceneManager.SaveScene(multi.scene, path), "save scene");
            EditorSceneManager.OpenScene(path);
            var loaded = GameObject.Find("Two slots").GetComponent<LODGroup>().GetLODs();
            foreach (var level in loaded.Skip(1))
            {
                var lod = level.renderers[0].GetComponent<MeshFilter>().sharedMesh;
                Check(lod && lod.subMeshCount == 2 && lod.GetIndexCount(1) > 0 &&
                    level.renderers[0].sharedMaterials.Length == 2, "material slots after reload");
                Check(lod.uv2.Length == lod.vertexCount, "lightmap UVs");
            }
            var only = GameObject.CreatePrimitive(PrimitiveType.Cube);
            config.buildGroups = false;
            config.saveAssets = true;
            config.generateLightmapUVs = false;
            var exported = LODGenerator.Generate(config, false);
            Check(exported.assets == 4 && !only.GetComponent<LODGroup>(), "export only");
            config.heights[1] = config.heights[0];
            Check(config.Validate() != null, "reject invalid heights");
            Debug.Log("LOD PASS " + string.Join(", ", report.triangles));
        }
    }
}
