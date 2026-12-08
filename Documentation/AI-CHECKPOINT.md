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

