using System;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace XRHorizon.AutomaticLOD.Editor
{
    internal static class LODAssetManager
    {
        internal static void EnsureFolder(string path)
        {
            string parent = "Assets";
            foreach (string segment in path.Substring(7).Split('/'))
            {
                string next = parent + "/" + segment;
                if (!AssetDatabase.IsValidFolder(next))
                {
                    string guid = AssetDatabase.CreateFolder(parent, segment);
                    if (string.IsNullOrEmpty(guid) || AssetDatabase.GUIDToAssetPath(guid) != next)
                        throw new InvalidOperationException("Cannot create " + next);
                }
                parent = next;
            }
        }

        internal static void Save(Mesh mesh, string folder)
        {
            var name = new StringBuilder();
            foreach (char c in mesh.name)
                name.Append(char.IsLetterOrDigit(c) || c == '-' ? c : '_');
            if (name.Length > 80) name.Remove(65, name.Length - 80);
            string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/" + name + ".asset");
            if (string.IsNullOrEmpty(path) || System.IO.File.Exists(path))
                throw new InvalidOperationException("Cannot reserve a new asset path for " + mesh.name);
            AssetDatabase.CreateAsset(mesh, path);
            if (AssetDatabase.GetAssetPath(mesh) != path)
                throw new InvalidOperationException("Mesh was not saved to " + path);
        }

        // Only called for a new, unshared set that failed before its first successful assignment.
        internal static void Discard(Mesh[] meshes)
        {
            for (int i = 1; i < meshes.Length; i++)
            {
                var mesh = meshes[i];
                if (!mesh) continue;
                string path = AssetDatabase.GetAssetPath(mesh);
                if (string.IsNullOrEmpty(path)) UnityEngine.Object.DestroyImmediate(mesh);
                else if (!AssetDatabase.DeleteAsset(path))
                    Debug.LogWarning("Could not remove incomplete LOD asset " + path);
            }
        }
    }
}
