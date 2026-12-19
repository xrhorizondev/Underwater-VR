# Generate LODs for the active scene

1. Open the scene in Edit mode and exit Prefab Mode. When multiple scenes are loaded, make the intended scene active.
2. Open Tools → XR Horizon → Automatic LOD Generator and select Scan active scene. Review eligible objects, unique meshes, targets and skipped reasons. Click a name to locate it. Preview renders a temporary mesh at the chosen level without writing assets.
3. Adjust the settings and scan again. Raise Minimum triangles to avoid making four extra levels for simple props. Enable Require Static flags to restrict the scan to objects marked static. By default static mesh means a MeshFilter with a MeshRenderer, even if the Static checkbox is off.
4. Click Generate LODs and confirm the asset count. Cancel stops between objects and retains completed work. A failed object is rolled back and logged to the Console. Check the last run for actual counts and fallback levels.
5. Inspect transitions in Scene view using the LOD Group inspector. Check shadows and materials at several distances. Rebuild baked lighting if needed. Save the scene when satisfied.

## Defaults

| Level | Target triangles relative to original | Lower screen height |
| --- | ---: | ---: |
| LOD0 | 100% | 0.60 |
| LOD1 | 60% | 0.35 |
| LOD2 | 30% | 0.15 |
| LOD3 | 15% | 0.05 |
| LOD4 | 5% | 0.01 |

Under the last threshold the group is culled. The editable 1% cutoff gives LOD4 a range below 5%. Set the last height to 0 to keep it visible at smaller sizes. Check your target quality settings for LOD bias.

Seams, borders, material slots, saving assets, group creation, inactive objects and skipping existing groups are enabled. Generating secondary lightmap UVs is off. The original mesh and renderer remain at LOD0. LOD1–4 use new child renderers with the same local origin. Scripted changes to the original renderer, layer, material or visibility are not synchronized. Generated children inherit the source layer and Contribute GI flag at creation. Lightmap indices are cleared for rebaking.

The four meshes for each unique source are shared within a run. Statistics count each instance. Reduction targets are approximate. Preserving borders or seams can limit reduction. A level that loses all faces, loses a populated material slot with preservation enabled, or exceeds the previous triangle count uses a copy of the last valid level. Disabling material preservation flattens reduced levels to the first material.

## Output and recovery

- Saved meshes go to Assets/XRHorizon/GeneratedLOD by default. Each run uses unique paths. Disable Add LOD Groups for asset-only export. Disable Save separate assets to serialize meshes in the scene.
- Undo restores scene changes as a batch. Separate asset files remain so Redo and other references keep working. Only remove unused assets after checking references. Repeated refreshes create additional files.
- Disable Skip existing LOD Groups to update matching XR Horizon groups. The tool checks the source renderer, five levels, child names, ownership, transforms and components. Custom groups and other renderers beneath existing groups remain protected. Refresh replaces generated renderer settings and meshes.
- Scope excludes disabled renderers, animated hierarchies, skinned or deformable meshes, incompatible topology, additional vertex streams and material property blocks. A script-driven moving object without an Animator can still qualify. Use Static flags to narrow the scan. The tool does not combine objects, change importer settings, save the scene or apply overrides to prefab assets.

## Optional automated check

In a disposable project whose path includes XRHorizonLOD_, install the dependency and extension under Assets or as local packages. Copy Tests~/LODSmoke.cs into the generator's Editor folder for that disposable copy only. Run Unity with the following arguments, supplying a project path and log path. The check creates temporary objects, assets and a test scene. Look for LOD PASS in the log.

    -batchmode -nographics -quit -projectPath "<test project>" -executeMethod XRHorizon.AutomaticLOD.Editor.LODSmoke.Run -logFile "<log path>"
