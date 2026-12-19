using System;
using UnityEngine;

namespace XRHorizon.AutomaticLOD
{
    [Serializable]
    public sealed class LODConfiguration
    {
        public const int Count = 5;
        public int[] quality = { 100, 60, 30, 15, 5 };
        public float[] heights = { .60f, .35f, .15f, .05f, .01f };
        public bool preserveSeams = true;
        public bool preserveBorders = true;
        public bool preserveMaterials = true;
        public bool generateLightmapUVs;
        public bool saveAssets = true;
        public bool buildGroups = true;
        public bool skipExisting = true;
        public bool includeInactive = true;
        public bool staticFlagsOnly;
        public int minimumTriangles = 1;
        public string output = "Assets/XRHorizon/GeneratedLOD";

        public string Validate()
        {
            if (quality == null || heights == null || quality.Length != Count || heights.Length != Count ||
                quality[0] != 100) return "Five levels are required, with LOD0 at 100%.";
            for (int i = 0; i < Count; i++)
            {
                if (quality[i] < 1 || (i > 0 && quality[i] >= quality[i - 1]))
                    return "Triangle targets must decrease from 100% and stay at or above 1%.";
                if (!(heights[i] >= 0 && heights[i] < (i == 0 ? 1f : heights[i - 1])))
                    return "Screen heights must decrease from below 1 to at least 0.";
            }
            if (minimumTriangles < 1) return "Minimum triangles must be positive.";
            if (!saveAssets && !buildGroups) return "Enable saving assets or building groups.";
            if (saveAssets)
            {
                if (string.IsNullOrEmpty(output) || !output.StartsWith("Assets/", StringComparison.Ordinal))
                    return "Choose a subfolder of Assets.";
                foreach (string segment in output.Split('/'))
                    if (string.IsNullOrWhiteSpace(segment) || segment.Trim() != segment ||
                        segment.StartsWith(".") || segment.EndsWith(".") || segment.EndsWith("~") ||
                        segment.IndexOfAny("\\:*?\"<>|".ToCharArray()) >= 0 ||
                        segment.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0)
                        return "Invalid output folder. Use a project path such as Assets/GeneratedLOD.";
            }
            return null;
        }
    }
}
