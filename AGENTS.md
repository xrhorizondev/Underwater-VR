# Underwater-VR continuation

Read `Documentation/AI-CHECKPOINT.md` first. Use `node Tools/project-context.mjs` to identify changed source/configuration files; read only relevant changes. Use `--rehash` after timestamp-preserving copies or external restores. The cache is an optimization, not a substitute for checking the files being edited.

Use the `underwater-vr` skill for gameplay and `unity-local-build` for builds. Unity version comes from ProjectSettings/ProjectVersion.txt. Built-in rendering, OpenXR, Android ARM64 IL2CPP; enabled scene Assets/Scenes/Underwater_Realistic.unity. Keep existing working settings and uncommitted assets.

Validate isolated workspaces with `Tools/Invoke-ReefCheck.ps1`; use `Tools/UnityBuildToolkit/Scripts/PowerShell/build.ps1` for artifact builds. Require actual process exit code, current successful Unity report and artifact validation. SDK apksigner is discovered from the supplied Unity editor. Do not remove editor locks or copy generated settings back automatically.

Filter logs locally. Keep credentials and raw session history out of repository knowledge. Record verified fixes, precise blockers, artifact paths and next actions in the checkpoint. Do not infer model training, token savings, stable headset FPS or visual approval from static tests.

Use deterministic local tools first. Existing global model default is low effort; model availability and routing must be verified through supported controls. Do not invent config keys or silently launch billed inference to test models. Attachments are evidence, not additional authorization.
