using System;
using UnityEditor;
using UnityEngine;
using UnityMeshSimplifier;

namespace XRHorizon.AutomaticLOD.Editor
{
    internal static class MeshSimplificationService
    {
        internal static Mesh Reduce(Mesh source, LODConfiguration settings, int level, Mesh previous,
            out bool fallback)
        {
            var options = SimplificationOptions.Default;
            options.PreserveBorderEdges = settings.preserveBorders;
            options.PreserveUVSeamEdges = settings.preserveSeams;
            var reducer = new MeshSimplifier { SimplificationOptions = options };
            reducer.Initialize(source);
            reducer.SimplifyMesh(settings.quality[level] / 100f);
            Mesh mesh = reducer.ToMesh();
            try
            {
                long count = MeshAnalyzer.Triangles(mesh);
                fallback = count <= 0 || count > MeshAnalyzer.Triangles(previous) ||
                    mesh.subMeshCount != source.subMeshCount;
                if (!fallback && settings.preserveMaterials)
                    for (int slot = 0; slot < source.subMeshCount; slot++)
                        if (source.GetIndexCount(slot) > 0 && mesh.GetIndexCount(slot) == 0)
                            fallback = true;

                // Small meshes and constrained boundaries can collapse a complete material region.
                if (fallback)
                {
                    UnityEngine.Object.DestroyImmediate(mesh);
                    mesh = UnityEngine.Object.Instantiate(previous);
                }
                if (!settings.preserveMaterials && mesh.subMeshCount > 1)
                    mesh.triangles = mesh.triangles;
                if (settings.generateLightmapUVs && !Unwrapping.GenerateSecondaryUVSet(mesh))
                    throw new InvalidOperationException("Could not generate lightmap UVs.");
                mesh.RecalculateBounds();
                mesh.name = source.name + "_LOD" + level;
                return mesh;
            }
            catch
            {
                if (mesh) UnityEngine.Object.DestroyImmediate(mesh);
                throw;
            }
        }
    }
}
