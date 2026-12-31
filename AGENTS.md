# Underwater-VR continuation

Read `Documentation/AI-CHECKPOINT.md` first. Use `node Tools/project-context.mjs` to identify changed source/configuration files; read only relevant changes. Use `--rehash` after timestamp-preserving copies or external restores. The cache is an optimization, not a substitute for checking the files being edited.

Use the `underwater-vr` skill for gameplay and `unity-local-build` for builds. Unity version comes from ProjectSettings/ProjectVersion.txt. URP, OpenXR, Android ARM64 IL2CPP; enabled scene Assets/Scenes/Underwater_Realistic.unity. Keep existing working settings and uncommitted assets.

Validate isolated workspaces with `Tools/Invoke-ReefCheck.ps1`; use `Tools/UnityBuildToolkit/Scripts/PowerShell/build.ps1` for artifact builds. Require actual process exit code, current successful Unity report and artifact validation. SDK apksigner is discovered from the supplied Unity editor. Do not remove editor locks or copy generated settings back automatically.

Filter logs locally. Keep credentials and raw session history out of repository knowledge. Record verified fixes, precise blockers, artifact paths and next actions in the checkpoint. Do not infer model training, token savings, stable headset FPS or visual approval from static tests.

Use deterministic local tools first. Existing global model default is low effort; model availability and routing must be verified through supported controls. Do not invent config keys or silently launch billed inference to test models. Attachments are evidence, not additional authorization.

Read and refresh this file and the checkpoint each task. Scenery uses numeric layer 8 (ReefSphereBody.SolidMask). Layer 9 is named ReefSolid but the diver controller excludes it. Preserve passable vegetation and authored assets. Run CoralGrounding in isolation, review per-model captures and transform diffs, then Fog for Quest scene checks. Never copy the whole validation scene blindly.

Quest 2 acceptance requires native 72 Hz targeting 72 FPS, minimum 60, measured min/mean/max FPS and frame times on repeated full-route, dense-area and head-turn tests. Require grounded geometry, clear travel, LOD0 throughout visible fog, hidden transitions, no flicker or quality loss. Report untested criteria explicitly.

Use Tools/Invoke-ReefCheck.ps1 -Mode Contacts in an isolated workspace for saved scenery colliders. Check CONTACT_CHECKED, ARCH_RAYCAST_PASSED and CONTACTS_RELOADED. Preserve Assets/ReefContacts and its metadata. The scene arch uses a different FBX from Assets/prefab/Rock arch_v004.prefab. Keep both concave.

Quest tests must confirm active stereo passes. A focused OpenXR session and VrApi counters alone cannot prove rendered gameplay. Pin ADB to the verified headset when devices change.
Match headset pose and per-habitat triangle counts before attributing FPS differences to code. Treat unavailable draw counters as missing. Restore proximity after automated tests.

Batch independent work where safe. Keep updates minimal and final summaries limited to changes, tests and unresolved issues. Maintain only changed facts in Documentation/AI-CHECKPOINT.md. Use focused automated checks and VR validation when applicable.
Preserve disabled legacy coral renderers and LOD groups during Quest optimization. Check CORAL_DISTANCE_TRIANGLES and QUEST_SHADOW_BUDGET in Fog validation after changes.

LOD and fog checks for Underwater_Realistic
- Audit every enabled LODGroup before and after Quest optimization. Include single-level culls. Check ownership, renderer availability and level order. Keep disabled legacy groups untouched.
- Use the union of renderer world bounds across levels. Convert its center to group local space and divide the world bounding diameter by the largest absolute lossy scale for local size. Keep authored transforms, meshes and materials intact.
- Reserve 80 m to the nearest bound for the first transition, then 12 m more per level at projection factor 0.5. This covers 26 m view depth at 120 degrees per axis (69 m corner ray). Recheck projection and LOD bias for new headsets. Preserve linear fog, depth colours and the planar layer 8 cutoff at fog end plus 3 m. Spherical culling failed the image comparison.
- Run isolated Fog. Check FOG_GROUPS, REEF_FOG_RENDERED and REEF_CULL against forced LOD0 without the layer cutoff. Maximum channel delta 2/255 and fewer than 0.01% changed pixels. Sampled editor views cannot certify headset motion or stereo quality.
- For Quest coral changes verify CORAL_COVERAGE and CORAL_PLANAR in Fog. Keep cached bounds limited to fixed coral and preserve shadow casters. Candidate triangles are estimates.

Quest optimization constraints
- Back up current project inputs before experiments. Preserve all meshes, texture quality and resolution, materials, lighting, shadows, water, fog, colors, detail, animations, colliders, interactions, gameplay and prior fixes. No visible transitions, popping, flicker or missing objects.
- Consult checkpoint measurements first. Prioritize new GPU architecture and bandwidth work. Retest failed approaches only with new evidence. Revert regressions and unproven changes.
- Independently build, install and compare equivalent Quest 2 runs across all habitats, depth transitions, animal groups, demanding angles, stationary views, swimming and turns. Include extended thermals and stereo image comparisons. Require sustained native frames, exclude reprojection. Report per-habitat before/after, FPS extrema and mean, CPU/GPU times, retained changes, validation, bottlenecks and target status. Require measured evidence before proposing compromises.
