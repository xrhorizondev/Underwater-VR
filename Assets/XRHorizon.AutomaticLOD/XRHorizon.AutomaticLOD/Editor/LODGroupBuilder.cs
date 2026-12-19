using UnityEditor;
using UnityEngine;

namespace XRHorizon.AutomaticLOD.Editor
{
    internal static class LODGroupBuilder
    {
        const string Label = "Generate Automatic LODs";
        static string ChildName(int index) => "XR Horizon LOD" + index;

        internal static bool CanRefresh(LODGroup group, MeshRenderer source,
            System.Collections.Generic.Dictionary<Renderer, LODGroup> owners)
        {
            var levels = group.GetLODs();
            if (levels.Length != LODConfiguration.Count || levels[0].renderers.Length != 1 ||
                levels[0].renderers[0] != source) return false;
            for (int i = 1; i < levels.Length; i++)
            {
                var list = levels[i].renderers;
                if (list.Length != 1 || !(list[0] is MeshRenderer r) || !r ||
                    r.transform.parent != source.transform || r.name != ChildName(i) ||
                    !r.GetComponent<MeshFilter>() || r.GetComponents<Component>().Length != 3 ||
                    r.transform.childCount != 0 || !owners.TryGetValue(r, out var owner) || owner != group ||
                    r.transform.localPosition != Vector3.zero || r.transform.localRotation != Quaternion.identity ||
                    r.transform.localScale != Vector3.one) return false;
            }
            return true;
        }

        internal static void Apply(Candidate item, Mesh[] meshes, LODConfiguration settings)
        {
            var source = item.renderer;
            var group = item.replace ? item.replace : Undo.AddComponent<LODGroup>(source.gameObject);
            var previous = group.GetLODs();
            var levels = new LOD[LODConfiguration.Count];
            levels[0] = new LOD(settings.heights[0], new Renderer[] { source });
            for (int i = 1; i < levels.Length; i++)
            {
                MeshRenderer renderer;
                MeshFilter filter;
                if (item.replace)
                {
                    renderer = (MeshRenderer)previous[i].renderers[0];
                    filter = renderer.GetComponent<MeshFilter>();
                    Undo.RegisterCompleteObjectUndo(new Object[] { renderer, filter }, Label);
                }
                else
                {
                    var child = new GameObject(ChildName(i));
                    Undo.RegisterCreatedObjectUndo(child, Label);
                    Undo.SetTransformParent(child.transform, source.transform, Label);
                    Undo.RegisterCompleteObjectUndo(new Object[] { child, child.transform }, Label);
                    child.transform.localPosition = Vector3.zero;
                    child.transform.localRotation = Quaternion.identity;
                    child.transform.localScale = Vector3.one;
                    child.layer = source.gameObject.layer;
                    GameObjectUtility.SetStaticEditorFlags(child,
                        GameObjectUtility.GetStaticEditorFlags(source.gameObject) & StaticEditorFlags.ContributeGI);
                    filter = Undo.AddComponent<MeshFilter>(child);
                    renderer = Undo.AddComponent<MeshRenderer>(child);
                    Undo.RegisterCompleteObjectUndo(new Object[] { renderer, filter }, Label);
                }
                filter.sharedMesh = meshes[i];
                EditorUtility.CopySerialized(source, renderer);
                if (!settings.preserveMaterials)
                    renderer.sharedMaterials = new[] { source.sharedMaterials[0] };
                renderer.lightmapIndex = -1;
                renderer.realtimeLightmapIndex = -1;
                renderer.ResetLocalBounds();
                Record(filter);
                Record(renderer);
                levels[i] = new LOD(settings.heights[i], new Renderer[] { renderer });
            }
            Undo.RegisterCompleteObjectUndo(group, Label);
            group.SetLODs(levels);
            group.RecalculateBounds();
            Record(group);
        }

        static void Record(Object obj)
        {
            EditorUtility.SetDirty(obj);
            if (PrefabUtility.IsPartOfPrefabInstance(obj))
                PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
        }
    }
}
