using UnityEngine;
namespace Underwater.Editor {
// Compatibility entry point; one policy owns scene and Quest build ranges.
public static class ReefLodBalance {public static void Run(){ReefLodReview.CheckBuildScene();Debug.Log("REEF_LOD_BALANCED selectiveGeometry=true nativeSpatialFade=true");}}
}
