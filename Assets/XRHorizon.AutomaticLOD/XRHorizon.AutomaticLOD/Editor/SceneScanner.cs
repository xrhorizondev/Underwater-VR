using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace XRHorizon.AutomaticLOD.Editor
{
    internal static class SceneScanner
    {
        internal static bool Available => !EditorApplication.isPlayingOrWillChangePlaymode &&
            !EditorApplication.isCompiling && !EditorApplication.isUpdating &&
            StageUtility.GetCurrentStageHandle() == StageUtility.GetMainStageHandle() &&
            SceneManager.GetActiveScene().isLoaded;

        internal static List<Candidate> Scan(LODConfiguration settings)
        {
            if (!Available) throw new InvalidOperationException("Open a regular scene in Edit mode.");
            var result = new List<Candidate>();
            var roots = SceneManager.GetActiveScene().GetRootGameObjects();
            var owned = new Dictionary<Renderer, LODGroup>();
            foreach (var root in roots)
                foreach (var group in root.GetComponentsInChildren<LODGroup>(true))
                    foreach (var level in group.GetLODs())
                        foreach (var renderer in level.renderers)
                        {
                            if (!renderer) continue;
                            if (owned.TryGetValue(renderer, out var previous) && previous != group)
                                owned[renderer] = null;
                            else owned[renderer] = group;
                        }

            foreach (var root in roots)
                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var item = new Candidate { renderer = renderer };
                    try
                    {
                        item.reason = Filter(item, settings, owned) ?? MeshAnalyzer.Inspect(item, settings);
                    }
                    catch (Exception ex) { item.reason = ex.Message; }
                    result.Add(item);
                }
            return result;
        }

        static string Filter(Candidate item, LODConfiguration settings, Dictionary<Renderer, LODGroup> owned)
        {
            var r = item.renderer;
            if (!settings.includeInactive && !r.gameObject.activeInHierarchy) return "Inactive";
            if (!r.enabled || r.forceRenderingOff) return "Disabled renderer";
            if (settings.staticFlagsOnly && !r.gameObject.isStatic) return "No Static flags";
            if (r.GetComponentInParent<Animator>(true) || r.GetComponentInParent<Animation>(true) ||
                r.GetComponentInParent<SkinnedMeshRenderer>(true)) return "Animated hierarchy";
            for (var t = r.transform; t; t = t.parent)
                if (((t.gameObject.hideFlags | r.hideFlags) & (HideFlags.NotEditable | HideFlags.DontSaveInEditor)) != 0)
                    return "Locked or transient";
            var group = r.GetComponentInParent<LODGroup>(true);
            bool assigned = owned.TryGetValue(r, out var owner);
            if (!group && !assigned) return null;
            if (!settings.skipExisting && group && group == owner && group.gameObject == r.gameObject &&
                LODGroupBuilder.CanRefresh(group, r, owned))
            {
                item.replace = group;
                return null;
            }
            return "Existing LOD hierarchy";
        }
    }
}
