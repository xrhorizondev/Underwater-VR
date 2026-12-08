# Lumen movement validation — 2026-12-08

## Change
- Lumen omitted animal-envelope steering although its body already enforced animal spacing. Solid-layer casts cannot predict moving jellyfish envelopes, leaving it pushing against spacing limits.
- Headset position previously drove locomotion detection. Runtime now measures the rig, with filtered speed, separate moving/stopped thresholds and an idle delay; the headset remains the viewing/comfort anchor.
- Full-speed nose-first turns could orbit nearby goals. Stroke speed now eases during turns and blends into fin-driven hover positioning. Existing acceleration, curved orbit targets, body animation and comfort yielding remain.
- Reuses ReefSwimHeading for bounded yaw/pitch and rotation clearance; hover is offset 18 degrees from central vision. Main movement settings are exposed in the Inspector.
- Predictive animal steering and a blocked-travel recovery use existing envelopes and swept body movement. No teleport recovery or collision disabling was added.
- Existing collider sizes, layers, rigidbodies, triggers, events, audio, grab logic, scene assets and references were retained. Older scenes get missing Lumen/jelly spacing envelopes once from authored contact/clearance bounds.
- Includes the existing animal-spacing/body dependencies with user approval. No mesh reads, new physics packages or per-frame collections were introduced by the follower.

## Verified
- Unity 6000.4.5f1, isolated `Builds/LumenValidationWorkspace`; source editor left open.
- Fresh `Tools/Invoke-ReefCheck.ps1 -Mode HandRegression` completed with process exit 0, including grip/contact regression checks.
- `Underwater.Editor.LumenMovementValidation.Run`: exit 0 at 30 and 72 Hz. Tests cover trail/front/facing/resume, teleport without snapping, headset sway with a stationary rig, a full stationary head turn, repeated starts/stops, backward/sideways/forward movement at 0.25 and 1.4 m/s, three moving jelly-sized envelopes and a narrow solid passage.
- Final companion checks: maximum turn about 33.13 degrees/s; minimum viewer distances 1.275/1.269 m. Obstacle fixtures travelled 57.79/50.03 m; longest blocked intervals 0.433/0.403 seconds. These are simulated measurements, not headset FPS or visual approval.
- `Underwater.Editor.LumenLiveValidation.Run`: desktop Play Mode exit 0, 32 seconds, 2306 sampled frames, 18.24 m travel; authored Lumen remained scenery-clear. Frame sampling is gated by Time.frameCount. Review image: `Builds/LumenValidationWorkspace/Renders/LumenValidation/PlayMode.png`.
- Logs and process exits: `Builds/AutomationChecks/Lumen*` and `HandRegression.result.json`.

## Limits and next actions
- The legacy combined companion validator also invokes unrelated world checks; its wreck-stern route check failed. The original combined entry point is preserved; `RunMotionOnly` permits focused companion testing. No wreck geometry was edited.
- Quest is connected and ADB-authorized. New APK build stopped with `ACTIVE_TARGET_MISMATCH`: fresh isolated workspace defaults to Windows. Android target-switch approval was requested under the unity-local-build skill; no source settings were changed.
- No new APK deployment, physical headset movement/comfort verification or sustained device FPS result is claimed. Room-scale walking and subjective C-curve quality still require headset observation.
- Performance design remains throttled/cached through existing animal steering; no measured FPS improvement or token-saving percentage is claimed.

## Quest build follow-up — 2026-12-08
- APK build/deployment blocker resolved following the user's VR build request. Isolated workspace switched to Android; source settings preserved.
- Toolkit build process exit 0; Unity report Succeeded, artifact report passed. APK: Builds/QuestVR-2026-12-08-LumenRelease/quest.apk (290993084 bytes), ARM64 IL2CPP and APK v2 signature verified.
- Installed with adb install -r and launched on the connected Quest. Confirmed running process/resumed Unity activity and no output from the filtered Unity/AndroidRuntime error query. Physical comfort and sustained FPS checks remain unverified.
