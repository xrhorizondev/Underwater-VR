# Bottlenose dolphin replacement

Replaces the visible models on all three existing wreck dolphins in `Assets/Scenes/Underwater_Realistic.unity`. Actor placement, patrols, touch colliders, audio and interaction ownership are preserved.

- Source: user-supplied `model-61a-bottlenose-dolphin.zip` (original blend and textures retained here).
- Geometry: 40,208 to 12,062 triangles (70.0% reduction); original 19-bone rig, UVs and two material slots retained. Eye surfaces receive extra reduction protection.
- Fidelity: 31 source animation frames checked in both surface-distance directions. Worst error 0.004967 m at the source's roughly 2.5 m body length (approximately 6.8 mm after matching the existing 3.4 m dolphins). No new boundary/non-manifold edges or degenerate faces; no unweighted exported vertices.
- Animation: original swim, 1.25125-second imported loop; zero measured endpoint seam. Existing ReefSphereBody/patrol owns world travel. ReefImportedAnimation targets actual speed divided by the unchanged cruise speed. Dolphin-only 0.22-second damping smooths transitions to zero/half/full/1.5x playback without resetting cycle phase. Different cycle offsets keep the pod from moving in lockstep.
- Quest asset settings: 1024-pixel mipmapped textures, ASTC 6x6 Android overrides, project marine skin shader, backface culling, four-weight skinning, no mesh/animation compression that could damage deformation, non-readable imported mesh, tight animated culling bounds, no cast/receive shadows.
- Unity 6000.4.5f1 validation exit code 0: all three dolphins travelled 114 m in a 120-second collision-controlled simulation, with no collisions or stops. Direction and vertex containment in culling bounds passed across 61 poses per dolphin.
- Source project was open, so Unity work ran in `.utmp/BottlenoseProject`. Only dolphin-owned scene objects were transferred; 22,524 unrelated original scene objects are unchanged. The pre-existing MarineRefresh Dolphin.fbx.meta edit was preserved.

`optimize.py` reproduces reduction/export; `validate_surface.py` checks full-cycle fidelity and topology; `roundtrip.py` checks FBX import; `render_review.py` renders source/reduced views. The editor utility `BottlenoseDolphinIntegration` installs, validates and captures the asset. `limit_scene_changes.py` limits a generated scene to dolphin-owned objects against the clean Git baseline; do not run it over unrelated unsaved scene work.

Toolkit installation validation passed. Optional Quest profile validation stopped at ACTIVE_TARGET_MISMATCH because the isolated project uses StandaloneWindows64. No platform switch, APK build, headset install or device FPS claim was made.

## Smooth-motion correction — 1 December 2026

Compared both user recordings: `124501` shows the supplied reference and `124435` shows Unity. The source has Bezier motion and volume-preserving skinning. The initial FBX sampled motion at 23.976 Hz; standard Unity skinning also omitted Blender's dual-quaternion deformation.

`SmoothMotion/export_smooth.py` retains the original timing, poses, mesh and rig, retimes the authoring frames to 119.880 Hz and exports 151 samples per loop. Unity keeps those curves without resampling/compression. The source-relative maximum bone-motion error fell from 1.395 degrees to 0.097 degrees across 241 sampled phases.

Ten animated corrective blend shapes reproduce source volume preservation with standard Unity skinning; at most two are active per pose. They add no triangles or bones. The final FBX round-trip differs from the optimized source surface by at most 0.559 mm across 121 phases, compared with up to 2.948 mm without corrections. The FBX is approximately 1.7 MB (previously 0.78 MB); this is a deliberate animation-fidelity tradeoff. Device GPU/memory cost has not been profiled.

`DolphinSmoothMotion.Run` imports/configures the smooth asset, validates transitions, settled stops, morph weights, loop endpoints, skin bounds and 120 seconds of 60 Hz collision-controlled travel. All three dolphins travelled 114 m; maximum successive travel-speed difference after startup was 0.000971 m/s. Unity exited with code 0. Only the three playback smoothing fields changed in the existing scene for this follow-up; patrols and actor poses were retained.

`SmoothMotion/DolphinSmoothUnity.mp4` is a deterministic Unity-rendered motion preview at 60 frames per second, not a measured headset-performance recording. Detailed checks are in `SmoothMotion/UnitySmoothValidation.txt`, `SourceMotionComparison.json` and `VolumeValidation.json`.

## Reduced tail bend — wearer follow-up

The wearer clarified that the remaining problem was excessive tail bending. Play-mode auditing confirmed the intended 119.88 Hz clip and 0.22-second speed filter were running, with no competing bone-animation override detected. The earlier sampling and volume corrections did not address this requested pose change.

`MotionFollowup/export_gentle.py` now exports `Bottlenose_Gentle.blend`. It retains the source's timing and phase, head/jaw/front-fin motion and each tail joint's mean pose, and reduces caudal rotation excursions progressively toward the tail. Volume-preserving correction shapes are regenerated for those gentler poses. This is an intentional motion adaptation, not a claim that the original source has this smaller stroke.

Unity comparison across 151 phases measured tail-axis pitch excursion of 31.91784 degrees before and 23.78049 degrees after (25.5% smaller); head/front-fin bone difference was 0 degrees. The mesh remains 12,062 triangles with 19 bones, and the loop remains 1.25125 seconds. Loop, morph, culling-bound and 120-second patrol checks passed; Unity exited with code 0.

`MotionFollowup/GentlerTailComparison.mp4` shows previous motion on the left and the new gentler motion on the right, rendered from the same camera at matching phases. It is a deterministic comparison, not a headset-performance measurement. No scene placements, patrol settings or source scene text changed in this follow-up.

## Uploaded original selected for the main scene

After comparing the two models, the user requested the NEW uploaded dolphin in the main scene. All three wreck dolphins in `Assets/Scenes/Underwater_Realistic.unity` now use `OriginalReference.fbx` and `Uploaded_Dolphin_Original_Swim`, exactly the model/animation shown on the left in `Dolphin_New_vs_Old.unity`. This selects the full 40,208-triangle original mesh and original source tail motion, rather than the earlier reduced/gentler variation.

Existing actor placement, collision-controlled patrol, touch colliders, materials/audio and interaction ownership are retained. The imported 19-bone source rig is mapped by bone name, and animated clearance/culling bounds were regenerated across 61 poses. Both 120-second patrol checks passed: each dolphin travelled 114 m without collision or stalls; original loop seam was zero. Only dolphin-owned scene objects were applied; 22,524 unrelated scene objects were preserved.

The integration utility is `UploadedDolphinMainScene.Run`. Evidence is under `MainReplacement/`.

## Main-scene travel calibrated to the original animation

The user requested matching movement speed to animation speed. Cruise is now calibrated at one 3.37015 m body length per full 1.25125-second original swim cycle, approximately 2.69343 m/s, with the original animation multiplier at 1x. This body-length-per-stroke ratio is an authoring choice for the in-place source clip, not measured root motion or a biological speed estimate.

Only nine numeric scene fields changed: patrol speed, controller reference speed and animation reference travel speed for each of the three dolphins. The model, source stroke, route, placement and interactions were retained. A 120-second 120 Hz simulation verified 3.37035–3.37047 m travel per animation cycle after settling, with no collisions. Unity exited with code 0. See `TravelSync/Settings.txt` and `TravelSync/Validation.txt`.
