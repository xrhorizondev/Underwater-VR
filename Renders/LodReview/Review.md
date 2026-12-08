# Selective underwater LOD review

Date: 7 December 2026. Target: Meta Quest 3. Connected test hardware: Meta Quest 2.

## LOD implementation

The saved scene now has 896 useful LOD groups. The Quest build has 1,863 groups after its scenery and vegetation processing. The authored-scene pass removed 118 groups with negligible geometry benefit; the mobile pass also prunes redundant groups created by earlier build stages (541 in the final validation).

Marine eligibility uses mesh triangle count, repeated-instance count, material/shader compatibility and actual generated-mesh savings. An isolated mesh below 8,000 triangles normally keeps its original model. Schools can qualify when at least 16 instances collectively exceed 60,000 triangles; meshes below 2,000 triangles are skipped. A generated distant mesh must save at least 35% and 1,000 triangles. These are conservative geometry-cost rules, not a claim that each creature has been separately GPU-profiled.

There are 255 retained marine render sets. Large repeated schools remain optimized; isolated lightweight fish, eyes, claws and small appendages retain their existing models. High-cost shark, dolphin, octopus, ray, lionfish, moray and comb-jelly meshes receive useful levels where the shader and savings checks pass. Full-detail source meshes are retained.

Environmental groups also need useful savings: normally at least 1,200 near-level triangles, a 20% reduction, and 500 triangles saved. Combined vegetation keeps useful distance culling. Coral lower levels are replaced only where a derived stage saves at least 30% and 500 triangles; the final Quest pass improved 714 lower stages, saving 3,173,939 triangles across those levels. This total is not a per-frame GPU draw count.

## Distances and transitions

Size-aware distance budgets before the bounds allowance are:

| Asset | LOD0 transition | Middle transition | Distant/cull budget |
| --- | --- | --- | --- |
| Corals | 9–16 m | 22–36 m | 76–90 m |
| Rocks and other scenery | 12–28 m | 28–52 m | 85–100 m |
| Retained marine meshes | 7–18 m | 2.5 times near distance | 65–90 m |
| Combined grass | 10 m | 24 m | 70 m |

The number of available stages is preserved. Four-level assets also retain their additional distant level. A bounds allowance keeps large formations detailed before their centre gets close; native selection scale is capped to prevent threshold clamping. Projection/quality changes are compensated rather than silently shortening the ranges.

Retained groups use Unity LODGroup spatial cross-fades with 20% distance bands. Approach and retreat traverse the same gradual band, with no timed fade restart at a boundary. Runtime no longer forces a single coral level, toggles fade mode while moving, or swaps fish sharedMesh instantly. Only adjacent levels overlap during the band. Quest reef and grass use complementary four-sample coverage; surface and transparent creature shaders have appropriate native fade variants. No animated random fade noise is introduced.

XR projection is read from a valid XR render pass and cached through sleep/tracking loss. The code no longer queries an unset stereo projection matrix. Native spatial-band behavior follows [Unity's LODGroup documentation](https://docs.unity.com/en-us/engine/6000.0/manual/analysis/graphics-performance-profiling/simplifying-distant-meshes-with-level-of-detail-lod/class-lodgroup).

## Animation, materials and rendering

Marine levels share the original actor, bones, root bone, materials and animation clock. The late render synchronization copies swim shader properties and blend-shape weights after animation. No additional Animator/Animation controller is created; swimming behavior, travel speed, transforms, grabs and colliders are preserved.

Generated stages retain material submesh slots and auxiliary UV channels, including comb-row coordinates. School-fish swim phase, amplitude and turn bend are now instanced shader properties, preserving independent animation while allowing supported shared-mesh/material GPU batches. Skinned meshes use batched GPU deformation. Rigid scenery retains the existing build batching path. Diagnostic recorders run only for explicitly requested diagnostic intents during normal deployment.

## Checks completed

- Complete authored/build mesh inventory: triangles, vertices, material slots, shaders, skinning, active/enabled states and LOD ownership in the CSV files in this folder.
- All 3,838 original collider blocks unchanged. All 7,069 original transforms checked unchanged; subsequent authoring only added LOD render children.
- Native four-sample coverage: 31 complementary fade phases and 24 native transition positions passed without dark gaps.
- Live Play mode: 255 marine render sets, 90 checks and 19,402 advancing swim phases. Original near meshes stayed in place; shader phases and blend-shape poses matched across levels during approach/retreat rendering.
- Actual GPU-instanced fish draw: equal-phase silhouettes matched exactly; independent phases differed by 585 pixels, confirming separate swim poses within one instanced draw.
- Appearance audit: zero flagged material mismatches, centre shifts above 5%, or bounds-size differences above 20% across retained levels. This is an automated bounds/material check, not an exhaustive visual inspection of every mesh surface.
- Sixty-four habitat camera views: estimated geometry reduced by 81.3% versus all full-detail models, including both meshes inside fade bands. This single-camera frustum estimate excludes shadows/occlusion and is not measured headset FPS.
- Unity 6000.4.5f1 Quest ARM64 IL2CPP build passed. APK signature verified with apksigner. No shader compilation failure in the completed build; existing Unity API deprecation warnings remain.

## Hardware performance and remaining verification

The first wider-range prototype measured 24.86 FPS in active Sunlit Reef on Quest 2. Tightening only the expensive lower coral levels improved the corresponding sample to 27.91 FPS and reduced submitted geometry from approximately 2.1 million to 1.7 million triangles. This sample preceded the final school-instancing and XR-readiness changes.

| Balanced diagnostic phase | FPS |
| --- | ---: |
| Active baseline | 27.91 |
| Shadows disabled temporarily | 29.21 |
| Fish school simulation paused temporarily | 27.68 |
| Animal rendering disabled temporarily | 35.89 |
| Viewport scale reduced temporarily | 31.36 |
| View distance shortened temporarily | 32.57 |

All temporary diagnostic switches were restored. Quest rendering confirmed four MSAA samples in the eye render target. Draw-call counters were unavailable, so no measured draw-call reduction is claimed.

A later sweep returned apparent 63–72 FPS while triangles and the submitted-frame scale were zero. That run is explicitly INVALID and retained as Quest-FinalHabitats-INVALID-NoRenderedFrames.txt; it is not evidence of improved performance. Diagnostics now wait for an actual XR render pass and discard interrupted samples.

Quest 3 performance, physical head-turn stability and a visual inspection of both eyes remain unverified. The connected headset is Quest 2, and its Guardian/visibility state has interrupted the final hardware sweep. Stable 72 FPS is not claimed. Check Quest-FinalVerified.txt for the final guarded run's actual outcome.

## Gloves

Changed the glove material to matte charcoal neoprene with teal back panels, dark grip surfaces and a restrained wrist-seam accent. The print texture remains available through the print-strength property. Hand geometry, controller fitting, palm anchors, finger poses and grab behavior are unchanged. Preview: Gloves.png. An alternative palette would be navy with orange cuffs.

## Reproduction

Use the underwater-vr and unity-local-build skills and an isolated Unity workspace. Editor entry points: ReefLodAudit.Run, ReefLodReview.ApplyAuthored, ReefLodReview.CheckBuildScene, ReefLodReview.Appearance, ReefLodReview.ViewBudget, ReefLodLiveCheck.Run and ReefInstancingCheck.Run. Do not save the temporary Quest-converted validation scene over the authored scene.

Final APK: Builds/QuestVR-2026-12-07-SelectiveLOD-Final/quest.apk.

Final guarded hardware attempt: the installed application stopped rendering before the sweep obtained valid samples. No final hardware FPS pass is recorded. The headset's normal proximity control was restored. The latest signed APK with the XR-readiness safeguards and GPU-instanced swim properties is installed; the pending habitat test requires the headset to resume a rendered world.
