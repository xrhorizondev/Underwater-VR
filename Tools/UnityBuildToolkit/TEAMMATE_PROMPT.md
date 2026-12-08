# Shareable teammate prompt

Copy the prompt below into Codex after extracting this toolkit beside your Unity project. Replace the two paths before sending it.

```text
Use the Unity Codex Local Build Automation Toolkit from <TOOLKIT_PATH> with the Unity project at <PROJECT_PATH>.

Goal: validate or build the requested platform profile: <quest|android|pcvr|desktop|other>.

Rules:
- Use the installed local Unity Editor and the toolkit PowerShell scripts.
- Inspect the Unity version, active build target, enabled scenes, package identifier, XR packages, URP assets, Android architecture/backend/orientation, and existing signing configuration first.
- Never create, replace, export, or upload a keystore. Never print passwords, aliases, tokens, or signing material.
- Do not modify ProjectSettings, Packages, scenes, URP assets, XR settings, or player settings unless I explicitly approve that exact change.
- Use standard validation: errors block, warnings are reported.
- Filter the Unity log locally and show only actionable failures, warnings, the build report, artifact path, and remaining blockers.
- Do not claim success without a real Unity build exit code and artifact validation.

First run:
  <TOOLKIT_PATH>\Scripts\PowerShell\validate-install.ps1 -Project <PROJECT_PATH>

Then, if a build is requested:
  <TOOLKIT_PATH>\Scripts\PowerShell\build.ps1 -Project <PROJECT_PATH> -Profile <PROFILE> -Validation standard

If a setting is missing, report it and ask for approval before changing it. At the end, return a compact checklist of passed checks, warnings, failed checks, output files, and the next safe action.
```

The toolkit is local-only. Teammates should review the profile values for their own package identifier, scene list, Unity editor path, signing policy, and distribution requirements before building.
