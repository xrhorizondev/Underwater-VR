# Verified continuation checkpoint — 2026-12-08

## Recovery
- Local December 7 sessions were recovered. Main marine-animation/grab session: `01a24fda-f2ce-7a23-b729-d809d7ed4688`. It stopped at an account usage limit while its last build continued successfully in the background.
- November 9 setup report is historical and refers to another Windows user. Downloaded toolkit ZIP matches the installed unity-local-build skill archive by SHA-256. Integration already existed; it was not reinstalled over project settings.
- Preserve the existing hundreds of uncommitted code, scene and art changes. No gameplay or source project settings were changed during this recovery.

## Unity checks
- Unity 6000.4.5f1; built-in rendering; OpenXR 1.16.1; Android ARM64 IL2CPP; scene `Assets/Scenes/Underwater_Realistic.unity`.
- December 7 final regression log: `Logs/HandGrabRegression.log`: 56 grips, 227 fish instances, moving follow, curl, release and escape passed; contact fit passed. Headset visual confirmation remains pending.
- December 8 real build: `Builds/QuestVR-2026-12-08-RecoveryVerified/quest.apk`, 290997376 bytes. Actual process exit 0; Unity report `Succeeded`; manifest, ARM64 library and APK v2 signature verified. OBB not required by current Quest profile.
- 281 Ocean/editor-toolkit/profile source files match FishHandWorkspace; key scene and hand-grip files also match by SHA-256.
- Source editor is open: do not remove its lock or stop it. Sandboxed Unity stalled on licensing; host-access isolated build succeeded. Startup licensing diagnostics remain in the log but did not block compilation or build.
- Fresh December 8 runner regression passed with exit 0: 56 grips, 227 instances, moving follow/curl/release/escape and contact fit. Result: `Builds/AutomationChecks/HandRegression.result.json`; filtered log alongside it. This verifies the source project through a newly imported isolated workspace.

## Implemented automation
- `Tools/UnityBuildToolkit` is the repository-owned toolkit. Retains installed optional `CODEX_UNITY_CLEAN_BUILD=1` fix. Build script rejects stale/missing reports and missing artifacts; SDK signer/JDK discovery avoids global PATH edits.
- `Tools/Invoke-ReefCheck.ps1` replaces hardcoded old-machine paths, derives editor version, uses an isolated generated workspace and does not automatically copy settings or scene changes back.
- `Tools/Test-Automation.ps1`: 15 PowerShell files parsed; missing/corrupt APK negative tests, stale-report/missing-artifact build guards and quoted-secret log redaction passed; three routing plans checked. Test stub checks wrapper failure handling only; real build evidence is separate.
- `node Tools/project-context.mjs`: metadata plus SHA-256 content cache in `.tmp/context-cache.json`. Final unchanged run reused 475 entries and read zero content bytes. Output is bounded to 40 changed paths unless `--all` is supplied. This measures local I/O avoidance, not token savings. `--rehash` bypasses metadata reuse after timestamp-preserving changes.

## Codex health and efficiency
- Global default preserved: gpt-6.1-sol, low effort. Global AGENTS policy backed up in `.tmp/RecoveryBackups/global-AGENTS.before.md` and extended with compact continuation guidance.
- Global v2 profile files: economy (gpt-6-luna/low), balanced (gpt-6.2-sol/low), advanced (gpt-6.2-astra/high). All parsed through installed CLI `debug prompt-input`; this command does not accept `--strict-config`. No inference requests used for verification.
- `Tools/Select-CodexTask.ps1 -Task routine|coding|architecture` selects a model from the local cached catalog. Dry run by default; `-Execute -Prompt ...` runs a future CLI task. Does not switch this desktop chat's model; live account entitlement is untested.
- Host read-only SQLite quick_check passed for memories_1, state_5 and thread_history_1. Do not delete or rebuild these databases to address sandbox access errors.
- Host Codex HTTP provider reachability and Responses WebSocket handshake passed. Sandbox DNS failures are not evidence of host network failure. CODEX_WINDOWS_REGISTERED_CORE is present.
- Defender antivirus, realtime protection and service enabled; exclusions unverified and unchanged. Host doctor warns about outdated/incomplete sandbox provisioning, ordinary drive rather than Dev Drive, and rollout parity.

## Blockers and next actions
1. Connect and authorize a Quest over USB for visual grip/wrist/release checks, marine animation, aliasing and sustained FPS profiling. `adb devices` currently reports no device. Do not claim stable 72 Hz.
2. 149 state DB rollout paths have no matching local session file by ID. Restore original `.codex/sessions` or `.codex/archived_sessions` files from backup to recover those histories; list is `.tmp/RecoveryChecks/missing-rollouts.json`. No database rows removed. There is no evidence these missing sessions contain additional current-project work.
3. Sandbox provisioning warning may require the desktop app's supported administrator repair flow. Doctor suggests `codex sandbox setup`, but this installed CLI's sandbox help does not advertise that subcommand; do not run an unverified repair command. Working host validation is available; do not weaken Defender or broaden permissions as a workaround.
4. Private ChatGPT conversations on the other account are not accessible locally. Supply only a relevant conversation export/handoff if it contains requirements absent from recovered sessions.

## Next-session commands
Read this checkpoint, run `node Tools/project-context.mjs`, then inspect only changed files relevant to the task. Run `Tools/Test-Automation.ps1` after automation changes. Use `Tools/Invoke-ReefCheck.ps1 -Mode HandRegression` for fresh isolated grip checks. For builds, use toolkit `build.ps1` with a supplied isolated project, explicit Unity path and a new output directory. Update this checkpoint with actual results and blockers.

No model-weight training, token-saving percentage, external publication or device approval is claimed.

## Lumen movement — 2026-12-08
- Implemented scoped follower and approved animal-spacing dependencies. See Documentation/LUMEN-VALIDATION.md for root causes and verified tests.
- Final automated movement suite passed at 30/72 Hz, including narrow solids and moving jelly envelopes. Desktop Play Mode passed 32 seconds / 2306 frame samples; hand regression exited 0.
- Quest now ADB-authorized. APK attempt blocked by isolated workspace defaulting to Windows (ACTIVE_TARGET_MISMATCH); Android target-switch approval requested. No physical VR comfort/FPS claim.
- Existing combined world validation reports a wreck-stern route failure; preserved and recorded, not changed as part of Lumen.

- Local Lumen commit: f9413daedc9de05ff1bf10a24532a0c6305bade5 on feature/bug-fix (13 scoped files). Push has NOT run: automatic approval review requires explicit payload/destination approval; requested for origin/feature/bug-fix. Android target-switch approval also remains pending. Unrelated working changes remain intact.

## Publish all existing changes — 2026-12-08
- User explicitly requested pushing all remaining changes after Lumen commit f9413da. Included source, authored assets/scene/settings, tooling, documentation and review renders; ignored builds/caches/logs remain excluded.
- Pre-stage review: 1147 remaining files, approximately 367 MiB; no files over 90 MiB, no key/archive/build candidates, and no matches for high-confidence private-key/AWS/GitHub/OpenAI credential patterns. This is a pattern scan, not a security audit.
- Tools/Test-Automation.ps1 passed: 15 PowerShell scripts, artifact negatives, build guards, redaction and 3 routing plans. Earlier Unity movement, Play Mode and hand results remain as recorded above; no new physical VR or APK-build success is claimed.


## Quest build and deployment — 2026-12-08
- All project changes were pushed and remote-verified at ea72c1860b4acd11210830211ce827c538f56428 on origin/feature/bug-fix; earlier pending-push notes are superseded.
- User requested the VR build. Switched only Builds/LumenValidationWorkspace to Android using toolkit AllowProjectSettingsChanges; source settings were not copied back.
- Build process exit 0; current Unity report passed / Succeeded. APK: Builds/QuestVR-2026-12-08-LumenRelease/quest.apk (290993084 bytes). Manifest, lib/arm64-v8a/libil2cpp.so (21293976 bytes), and APK v2 signature verified; artifact report passed.
- ADB install -r succeeded on the connected Quest. Launcher activity started; subsequent check confirmed app PID 12581 and resumed UnityPlayerGameActivity. Filtered app Unity/AndroidRuntime error query was empty. This is startup verification, not physical comfort or sustained FPS validation.
- Build includes nonfatal deprecated FindObjectsByType API warnings. New reports and filtered log are alongside the APK. Earlier Android target-switch blocker is resolved.


## FPS, dolphins and interaction follow-up — 2026-12-08
- Preserved existing source-editor locks, scene/settings/art and prior uncommitted documentation. Changes remain uncommitted.
- Quest baseline contained 39–41/72 FPS samples. Added distance-based school cadence (near hands every frame, distant movement 30/20 Hz with swept collision retained); reduced runtime soft-shadow map from 2048 to 1024. Eye scale/MSAA retained. No sustained 72 Hz claim; temporary budget experiment did not obtain a complete valid XR-rendering comparison.
- Dolphin source clips, mobile-optimized desktop Play Mode (15 seconds) and simultaneous 300-second pod simulation passed. No source animation defect reproduced. Reinstalled tuning APK; Quest telemetry showed all three actors travelling about 7 m/5 s with advancing swim clocks, and user explicitly confirmed visible swimming restored. Optional reefDolphinTest and per-window bone telemetry are diagnostic-only; normal launch leaves probes off.
- Fish grabs now choose the nearer equivalent body-seating orientation instead of forcing the same head/tail direction. 672 catch-heading cases passed across species/snaps/both hands. Existing 56 contact-fit and 168 hand-contact cases passed, including moving follow, curl, release and escape.
- Octopus flicker reproduced as 0.558 m / 0.633 m gait-joint jumps at 30/72 Hz. Corrective-step completion now rebases swing origin/phase; planted anchors retain the attained pose and reach targets have bounded motion. New tests measure final rendered joints too. Final measured gait jumps 0.0406/0.0222 m; rendered jumps 0.0494/0.0533 m. Skin/sand clearance (minimum 0.024 m), crawl, nine movement bouts, eight five-second rests, touch escape and body clearance passed at 30/72 Hz; actual Unity exit 0 (`Builds/AutomationChecks/OctopusFixed.unity.log`). Final headset fish/octopus visual confirmation pending at this checkpoint.
- Historical VrProjectReview.Validate assumes an obsolete three-morph glove/palm pivot and fails on the current fitted glove. Added ValidateWorld to retain head/imported-animation/moray/collision checks while current hand suites cover the glove. ValidateWorld process exited 0; combined earlier tests also passed performance/collision, hands, Lumen and animal movement. The earlier combined failure remains in its report; do not present that historical run as a full pass.
- Final combined APK: Builds/QuestVR-2026-12-08-Interactions/quest.apk, 290998264 bytes. Toolkit process exit 0, current Unity report passed/Succeeded, manifest/ARM64/APK v2 signature checks passed. ADB install -r succeeded and normal activity launched; PID 16337, filtered startup exception query empty and no periodic diagnostic probes observed. Source runtime files match the isolated build workspace; no source project settings copied back.
- Tools/Test-Automation.ps1 passed (15 scripts, artifact negatives, build guards, redaction and three routing plans). Runner now bounds robocopy retries and supports Combined/DolphinLive. Build retains existing nonfatal API/Gradle warnings; artifact checks have no errors. Device evidence: Builds/AutomationChecks/FpsDolphin.device-filtered.log. Next: obtain headset confirmation of grab/flicker fixes and normal-play sustained FPS across habitats; do not infer this from editor tests.
- Final normal-launch VrApi sample: 15 one-second entries, mean 55.4 FPS, range 54–57 against 72 Hz. This remains below target and is not a matched-view or sustained thermal benchmark. Startup error/probe query remained empty. Further headset profiling/tuning is still needed for 72 Hz.
- Follow-up CPU tuning: ReefStableLod now uses one staggered dispatcher instead of per-component Update callbacks; native LOD rendering and authored thresholds remain. Actual live Play Mode exit 0: 255 marine render sets, 91 rendered approach/retreat checks, 19620 advancing phases, stable source meshes and matching shader/blend-shape poses (`Builds/AutomationChecks/LodDispatcher.unity.log`). Existing editor search/OpenXR startup diagnostics were nonfatal; no gameplay exception was reported by the check.
- Superseding combined build: Builds/QuestVR-2026-12-08-CombinedTuned/quest.apk, 290998172 bytes. Actual toolkit exit 0, current successful Unity report and APK manifest/ARM64/v2-signature validation passed. All six changed runtime files match Builds/LumenValidationWorkspace. Last 54–57 FPS sample above predates the LOD dispatcher; no sustained 72 Hz claim for this revision.
- User asked the agent to check and explicitly deferred personal fish/octopus visual inspection until later. No further confirmation is required to finish automated validation/deployment; physical visual approval remains pending. No commit or push was performed.
- Final CombinedTuned deployment: ADB install succeeded, normal launcher activity started, PID 16961; filtered startup exception/missing-script/diagnostic-probe query returned 0 matches.

## Requested full-detail featured creatures — 2026-12-08
- User requested removing LOD from shark, dolphin and squid. Added FeaturedCreatureFullDetail author/build policy and exclusions in FishDistanceMesh.Install and ReefLodReview.ApplyGroups. Restores the full source mesh, retains full-level renderers, disables alternate renderers, removes ReefFishDetail/ReefStableLod/LODGroup components, and prevents regeneration. Build callback version incremented to 33.
- Isolated repair/Android optimization validation exited 0 (`Builds/AutomationChecks/FeaturedLodFinal.unity.log`): six marine detail controllers and six LOD groups removed; reef shark, three dolphins and SquidSwimmer retain visible full-detail renderers and no LODs after Android optimization. Squid has its own SquidSwimmer rather than a SeaLife component; validation checks both.
- Copied only the validated scene to source after checking its original hash had not changed concurrently. Scene comparison against the unchanged baseline: 6 LODGroup and 12 associated MonoBehaviour documents removed; no transform/collider/rigidbody/Animation/Animator changes. Unity also serialized existing Lumen tuning defaults. Source art and project settings retained.
- APK: Builds/QuestVR-2026-12-08-FeaturedFullDetail/quest.apk, 291001904 bytes. Actual toolkit exit 0; current Unity report passed/Succeeded; manifest, ARM64 library and APK v2 signature validated. Build keeps existing nonfatal warnings.
- Deployment blocked: ADB install failed because no devices/emulators were connected. The previously installed CombinedTuned app has NOT been replaced with FeaturedFullDetail. Next action: reconnect/authorize the Quest, install this APK with adb install -r, launch normal activity, then check startup. No FPS or headset visual approval claimed for this revision. Changes remain uncommitted.
- FeaturedFullDetail deployment completed after user requested VR installation: Quest 1WMHHA63UY2502 connected/authorized; adb install -r succeeded; normal UnityPlayerGameActivity launched; app PID 7494; filtered fatal/null/missing-reference startup query returned 0 matches. Earlier disconnected-device blocker is resolved. Physical visual/FPS validation remains pending.
- Git publication requested by user after successful FeaturedFullDetail deployment. Publishing the verified gameplay/LOD/performance changes, scene, editor validation tools and checkpoint on origin/feature/bug-fix; generated builds and logs remain ignored. Headset FPS/visual limitations above remain applicable.
