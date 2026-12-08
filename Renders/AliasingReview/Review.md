# Aliasing review — 7 December 2026

## Changes
Thin fan corals now use distance-aware strand coverage with MSAA, filtered normals and shared stereo geometry expansion. Updated 177 renderers using 57 mesh copies; original positions and triangle topology remain unchanged. Static batching is excluded for these object-space strand attributes. Bounds include shader expansion. Other meshes keep their existing LOD optimization.

LOD coverage supports separate 4x/8x shader variants with complementary masks. Fixed a Vulkan compiler incompatibility in dynamic sample-mask arithmetic. Fish normal variance now filters narrow specular highlights. Audited 41 used textures; corrected mipmaps, trilinear/aniso filtering, normal-map Android compression and linear data-map imports where needed. No texture resolution reduction or full-scene blur was introduced.

## Rendering and device comparison
Built-in Forward rendering, Vulkan OpenXR, ARM64 IL2CPP; this project does not use URP. Retained 4x MSAA and 0.85 eye scale. Runtime foveation reported 0/None. Eye target: 1224x1348, two slices.

Quest 2 physical-device measurements, warmed repeat:

| Phase | Actual eye RT samples | FPS | Worst frame ms |
| --- | ---: | ---: | ---: |
| 4x before | 4 | 28.27 | 38.19 |
| 8x | 8 | 27.79 | 339.33 |
| 4x after | 4 | 26.89 | 39.58 |

Earlier resolution sweep: 0.90 approximately 26.48 FPS; 1.00 approximately 24.63 FPS. These short sequential tests include thermal/clock and transition effects. The original production sample used a different view and cannot establish a controlled before/after performance change. 8x provided no consistent performance advantage; higher resolution reduced throughput. Retaining 4x/0.85 avoids increasing the existing GPU load.

Native 72 Hz remains unmet. Late repeat telemetry reported GPU utilization 0.99, app time around 34 ms and CPU utilization around 0.33–0.35. Further scene GPU optimization is required; these results do not establish acceptable native VR performance.

## Checks
- 36 Android Vulkan shader variants passed, including stereo instancing/multiview, thin coral and LOD fades.
- 31 fade phases at both 4x and 8x: no coverage gaps in controlled render tests.
- Distant fan contrast variation across subpixel offsets at 12 m decreased from 1.77% to 0.54%; mean contrast decreased about 16%. Near 6 m variation stayed below 0.4%. This is a controlled rendering metric, not a subjective headset clarity rating.
- Live desktop animation check passed 90 samples across 255 marine render sets; swimming phases continued through reversible LOD transitions.
- 3,838 colliders and 7,579 transforms preserved without changes.
- Final Android build passed; APK v2 signature verified. Installed on connected Quest 2. Diagnostic settings and proximity override restored after measurements.

## Limits
Quest 3 was unavailable. Remote device telemetry verifies rendered workload and eye texture configuration, but does not substitute for a wearer inspecting both eyes while turning and swimming. Desktop animation test used D3D11 after a Windows Vulkan overlay-hook crash; Vulkan shader/render and native Quest tests were separate. No claim of eliminated aliasing or stable native refresh rate is made.

Evidence: Device-Comparison.txt, Device-Repeat.txt, VulkanVariants.txt, Coverage.txt, SubpixelStability.txt, AnimationContinuity.txt, Preservation.txt and Textures.csv.

APK: Builds/QuestVR-2026-12-07-ClarityFinal/quest.apk
