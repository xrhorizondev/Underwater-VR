using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace XRHorizon.AutomaticLOD.Editor
{
    internal sealed class GenerationReport
    {
        public int completed, failed, assets, sets, fallbacks, unchanged;
        public bool cancelled;
        public long[] triangles = new long[LODConfiguration.Count];
        public string firstError;
    }

    internal static class LODGenerator
    {
        internal static GenerationReport Generate(LODConfiguration settings, bool showProgress = true)
        {
            string error = settings.Validate();
            if (error != null) throw new ArgumentException(error);
            var items = SceneScanner.Scan(settings);
            items.RemoveAll(item => !item.Eligible);
            var report = new GenerationReport();
            if (items.Count == 0) return report;
            if (settings.saveAssets) LODAssetManager.EnsureFolder(settings.output);
            var cache = new Dictionary<Mesh, Mesh[]>();
            Undo.IncrementCurrentGroup();
            int batch = Undo.GetCurrentGroup();
            const string label = "Generate Automatic LODs";
            Undo.SetCurrentGroupName(label);
            try
            {
                for (int index = 0; index < items.Count; index++)
                {
                    Candidate item = items[index];
                    if (showProgress && EditorUtility.DisplayCancelableProgressBar(label,
                        $"{index + 1} / {items.Count}    {item.renderer.name}", (float)index / items.Count))
                    {
                        report.cancelled = true;
                        break;
                    }
                    Undo.IncrementCurrentGroup();
                    int step = Undo.GetCurrentGroup();
                    Undo.SetCurrentGroupName(label);
                    bool create = !cache.TryGetValue(item.mesh, out var meshes);
                    int fallbacks = 0;
                    try
                    {
                        if (create)
                        {
                            meshes = new Mesh[LODConfiguration.Count];
                            meshes[0] = item.mesh;
                            for (int level = 1; level < meshes.Length; level++)
                            {
                                meshes[level] = MeshSimplificationService.Reduce(item.mesh, settings,
                                    level, meshes[level - 1], out bool fallback);
                                if (fallback) fallbacks++;
                            }
                            for (int level = 1; level < meshes.Length; level++)
                                if (settings.saveAssets) LODAssetManager.Save(meshes[level], settings.output);
                                else Undo.RegisterCreatedObjectUndo(meshes[level], label);
                        }

                        if (settings.buildGroups) LODGroupBuilder.Apply(item, meshes, settings);
                        if (create)
                        {
                            cache.Add(item.mesh, meshes);
                            report.sets++;
                            report.fallbacks += fallbacks;
                            if (settings.saveAssets) report.assets += meshes.Length - 1;
                            if (MeshAnalyzer.Triangles(meshes[4]) == item.triangles) report.unchanged++;
                        }
                        for (int level = 0; level < meshes.Length; level++)
                            report.triangles[level] += MeshAnalyzer.Triangles(meshes[level]);
                        report.completed++;
                    }
                    catch (Exception ex)
                    {
                        Undo.RevertAllDownToGroup(step);
                        if (create && meshes != null) LODAssetManager.Discard(meshes);
                        report.failed++;
                        report.firstError ??= item.renderer.name + " — " + ex.Message;
                        Debug.LogException(ex, item.renderer);
                    }
                }
            }
            finally
            {
                if (showProgress) EditorUtility.ClearProgressBar();
                Undo.CollapseUndoOperations(batch);
                Undo.IncrementCurrentGroup();
            }
            return report;
        }
    }
}
