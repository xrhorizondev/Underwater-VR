using UnityEngine;

namespace XRHorizon.AutomaticLOD.Editor
{
    internal sealed class Candidate
    {
        public MeshRenderer renderer;
        public Mesh mesh;
        public int vertices, submeshes, materials;
        public long triangles;
        public string reason;
        public LODGroup replace;
        public bool Eligible => reason == null;
    }

    internal static class MeshAnalyzer
    {
        internal static long Triangles(Mesh mesh)
        {
            long total = 0;
            for (int i = 0; i < mesh.subMeshCount; i++)
            {
                if (mesh.GetTopology(i) != MeshTopology.Triangles) return -1;
                total += mesh.GetIndexCount(i) / 3;
            }
            return total;
        }

        internal static string Inspect(Candidate item, LODConfiguration settings)
        {
            var renderer = item.renderer;
            var filter = renderer.GetComponent<MeshFilter>();
            if (!filter || !filter.sharedMesh) return "No source mesh";
            Mesh mesh = item.mesh = filter.sharedMesh;
            item.vertices = mesh.vertexCount;
            item.submeshes = mesh.subMeshCount;
            item.materials = renderer.sharedMaterials.Length;
            item.triangles = Triangles(mesh);
            if (item.triangles < 0) return "Non-triangle topology";
            if (item.triangles < settings.minimumTriangles || item.vertices < 3) return "Below triangle minimum";
            if (mesh.blendShapeCount != 0 || mesh.bindposeCount != 0) return "Deformable mesh";
            if (renderer.additionalVertexStreams) return "Additional vertex streams";
            if (renderer.HasPropertyBlock()) return "Custom material property block";
            if (item.materials == 0) return "No material slots";
            return null;
        }
    }
}
