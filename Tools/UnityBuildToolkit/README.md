# Unity Codex Local Build Automation Toolkit

Reusable local build and validation helpers for Unity 2022 LTS and Unity 6 on Windows. The toolkit supports `quest`, `android`, `pcvr`, `desktop`, and `other` profiles with standard validation.

It intentionally keeps release-sensitive work local: Unity performs the build, PowerShell orchestrates it, and the validators inspect the result. It does not create or replace keystores, modify project settings by default, upload builds, or publish to a store.

## Contents

- `Scripts/Unity/CodexBuildAutomation.cs` — Unity Editor entry points for validation and builds.
- `Scripts/PowerShell/install.ps1` — non-destructive project installer.
- `Scripts/PowerShell/build.ps1` — Unity batch build orchestrator.
- `Scripts/PowerShell/validate-artifact.ps1` — APK/OBB/Windows artifact checks.
- `Scripts/PowerShell/filter-log.ps1` — local, redacted Unity log summaries.
- `Scripts/PowerShell/validate-install.ps1` — toolkit and profile checks.
- `Profiles/*.json` — platform-specific declarative profiles.
- `AGENTS.md` — safe Codex operating rules for the toolkit.
- `TEAMMATE_PROMPT.md` — copy/paste onboarding prompt for teammates.

## Install into a Unity project

From this toolkit directory:

```powershell
.\Scripts\PowerShell\install.ps1 -Project 'D:\UnityProjects\MyProject'
```

The installer copies only the toolkit editor script and profiles. It refuses to overwrite existing toolkit files unless `-Force` is explicitly provided. It does not touch `ProjectSettings`, `Packages`, `Assets` scenes, URP assets, XR settings, keystores, or credentials.

To add the toolkit rules to a project that does not already have `AGENTS.md`, use:

```powershell
.\Scripts\PowerShell\install.ps1 -Project 'D:\UnityProjects\MyProject' -InstallProjectAgents
```

If a project already has `AGENTS.md`, the installer refuses to merge it automatically. Review and merge `AGENTS.md` manually.

## Validate the local installation

```powershell
.\Scripts\PowerShell\validate-install.ps1 -Project 'D:\UnityProjects\MyProject'
```

## Build and validate

Update the selected profile with the real package identifier and scene paths first. Do not put passwords in profiles or command lines.

```powershell
.\Scripts\PowerShell\build.ps1 `
  -Project 'D:\UnityProjects\MyProject' `
  -Profile quest `
  -Validation standard
```

Available profiles: `quest`, `android`, `pcvr`, `desktop`, `other`.

For a profile-only check without a build:

```powershell
.\Scripts\PowerShell\build.ps1 `
  -Project 'D:\UnityProjects\MyProject' `
  -Profile quest `
  -Validation standard `
  -ValidateOnly
```

The default build refuses to switch the active Unity target. If a deliberate one-time target switch is approved, pass `-AllowProjectSettingsChanges`; the script still does not change signing, scenes, URP, XR, or package settings.

## Profile notes

- Quest and Android profiles validate ARM64 and IL2CPP when those requirements are enabled.
- Quest profiles include OBB naming and presence checks. Set `obb.required` to `true` only for a distribution path that actually requires an OBB.
- Signing checks are read-only. A required custom keystore must already exist; the toolkit never creates one.
- URP checks use reflection so the editor script does not require a direct Universal RP assembly reference. The project must still include URP when the profile requires it.
- `other` is a customizable Windows x64 template, not a universal exporter.

## Version compatibility

The editor script uses APIs available in Unity 2022 LTS and Unity 6. The installer does not select an editor for you. `build.ps1` chooses the highest installed Unity Hub editor unless `-UnityPath` is supplied.

## Security boundary

Do not commit `Builds`, Unity logs, generated reports containing local paths, keystores, certificates, passwords, or credential files. Review `.gitignore` policy in the host project before sharing.
