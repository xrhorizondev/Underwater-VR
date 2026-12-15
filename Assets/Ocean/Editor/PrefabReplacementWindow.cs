using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Underwater.Editor
{
    public sealed class PrefabReplacementWindow : EditorWindow
    {
        [Serializable]
        private sealed class Pair
        {
            public GameObject oldObject;
            public GameObject replacement;
        }

        [SerializeField] private List<Pair> pairs = new List<Pair>();
        [SerializeField] private GameObject area;
        [SerializeField] private bool keepNames = true;
        private Vector2 scroll;

        [MenuItem("Tools/Underwater/Replace Prefabs In Area")]
        public static void Open() => GetWindow<PrefabReplacementWindow>("Replace Prefabs");

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("Pair each old prefab/object with its replacement prefab. Area limits the search to that scene object and its children; leave empty for all loaded scenes (including inactive objects).", MessageType.Info);
            area = (GameObject)EditorGUILayout.ObjectField("Area / parent (optional)", area, typeof(GameObject), true);
            keepNames = EditorGUILayout.Toggle("Keep old object names", keepNames);
            EditorGUILayout.HelpBox("Prefab sources match their instances. Non-prefab scene objects match by exact name. Position, rotation, scale, parent, sibling order and active state are kept. Old components, overrides and children are removed; references to old objects are not transferred. Nested matches inside a replaced object are skipped.", MessageType.Warning);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            for (int i = 0; i < pairs.Count; i++)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField("Replacement " + (i + 1), EditorStyles.boldLabel);
                bool remove = GUILayout.Button("Remove", GUILayout.Width(70));
                EditorGUILayout.EndHorizontal();
                pairs[i].oldObject = (GameObject)EditorGUILayout.ObjectField("Object to replace", pairs[i].oldObject, typeof(GameObject), true);
                pairs[i].replacement = (GameObject)EditorGUILayout.ObjectField("New prefab", pairs[i].replacement, typeof(GameObject), false);
                EditorGUILayout.EndVertical();
                if (remove) { pairs.RemoveAt(i); i--; }
            }
            EditorGUILayout.EndScrollView();
            if (GUILayout.Button("Add replacement pair")) pairs.Add(new Pair());
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("Preview matches (select objects)")) Preview();
                if (GUILayout.Button("Replace matching objects")) Replace();
            }
        }

        private Dictionary<GameObject, GameObject> FindMatches()
        {
            if (PrefabStageUtility.GetCurrentPrefabStage() != null)
                throw new InvalidOperationException("Exit Prefab Mode before replacing scene objects.");
            if (area && (EditorUtility.IsPersistent(area) || !area.scene.IsValid()))
                throw new InvalidOperationException("Area must be an object in a loaded scene.");
            var sources = new HashSet<GameObject>();
            foreach (var pair in pairs)
            {
                if (!pair.oldObject || !pair.replacement)
                    throw new InvalidOperationException("Fill both fields in every pair, or remove the empty pair.");
                if (!PrefabUtility.IsPartOfPrefabAsset(pair.replacement) || pair.replacement.transform.parent != null)
                    throw new InvalidOperationException("New prefab must be a prefab asset root from the Project window.");
                if (!sources.Add(Source(pair.oldObject)))
                    throw new InvalidOperationException("Each old object/prefab may appear only once.");
            }
            var result = new Dictionary<GameObject, GameObject>();
            for (int s = 0; s < SceneManager.sceneCount; s++)
            {
                var scene = SceneManager.GetSceneAt(s);
                if (!scene.isLoaded || (area && area.scene != scene)) continue;
                foreach (var root in scene.GetRootGameObjects())
                foreach (var candidate in root.GetComponentsInChildren<Transform>(true))
                {
                    if (area && candidate != area.transform && !candidate.IsChildOf(area.transform)) continue;
                    foreach (var pair in pairs)
                    {
                        var source = Source(pair.oldObject);
                        bool prefab = PrefabUtility.IsPartOfPrefabAsset(source);
                        bool match = prefab ? Source(candidate.gameObject) == source : candidate.name == pair.oldObject.name;
                        if (!match) continue;
                        if (result.ContainsKey(candidate.gameObject))
                            throw new InvalidOperationException("Overlapping pairs match " + candidate.name + ". Remove the ambiguous pair.");
                        result.Add(candidate.gameObject, pair.replacement);
                    }
                }
            }
            var nested = new List<GameObject>();
            foreach (var match in result)
                for (var parent = match.Key.transform.parent; parent; parent = parent.parent)
                    if (result.ContainsKey(parent.gameObject)) { nested.Add(match.Key); break; }
            foreach (var child in nested) result.Remove(child);
            foreach (var match in result)
            {
                if (PrefabUtility.IsPartOfPrefabInstance(match.Key) && !PrefabUtility.IsOutermostPrefabInstanceRoot(match.Key))
                    throw new InvalidOperationException("Cannot replace a child inside a prefab instance: " + match.Key.name + ". Unpack its containing prefab first, or choose the whole prefab root.");
            }
            return result;
        }

        private static GameObject Source(GameObject obj)
        {
            if (EditorUtility.IsPersistent(obj)) return obj;
            return PrefabUtility.GetCorrespondingObjectFromSource(obj) ?? obj;
        }

        private void Preview()
        {
            try
            {
                var matches = FindMatches();
                Selection.objects = new List<GameObject>(matches.Keys).ToArray();
                ShowNotification(new GUIContent(matches.Count + " objects matched"));
            }
            catch (Exception ex) { EditorUtility.DisplayDialog("Replacement setup", ex.Message, "OK"); }
        }

        private void Replace()
        {
            Dictionary<GameObject, GameObject> matches;
            try { matches = FindMatches(); }
            catch (Exception ex) { EditorUtility.DisplayDialog("Replacement setup", ex.Message, "OK"); return; }
            if (matches.Count == 0) { ShowNotification(new GUIContent("No matching objects")); return; }
            if (!EditorUtility.DisplayDialog("Replace scene objects?", "Replace " + matches.Count + " objects? Old components and children will be removed. References are not transferred. You can undo this operation. Scenes will remain unsaved.", "Replace", "Cancel")) return;
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Replace scene prefabs");
            var created = new List<GameObject>();
            try
            {
                foreach (var match in matches)
                {
                    var old = match.Key;
                    var transform = old.transform;
                    var replacement = (GameObject)PrefabUtility.InstantiatePrefab(match.Value, old.scene);
                    Undo.RegisterCreatedObjectUndo(replacement, "Create replacement");
                    replacement.transform.SetParent(transform.parent, false);
                    replacement.transform.localPosition = transform.localPosition;
                    replacement.transform.localRotation = transform.localRotation;
                    replacement.transform.localScale = transform.localScale;
                    replacement.transform.SetSiblingIndex(transform.GetSiblingIndex());
                    replacement.SetActive(old.activeSelf);
                    if (keepNames) replacement.name = old.name;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(replacement.transform);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(replacement);
                    Undo.DestroyObjectImmediate(old);
                    EditorSceneManager.MarkSceneDirty(replacement.scene);
                    created.Add(replacement);
                }
                Undo.CollapseUndoOperations(group);
                Selection.objects = created.ToArray();
                ShowNotification(new GUIContent(created.Count + " objects replaced"));
            }
            catch (Exception ex)
            {
                Undo.RevertAllDownToGroup(group);
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Replacement failed", "The operation was rolled back. " + ex.Message, "OK");
            }
        }
    }
}
