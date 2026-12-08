# Unity Codex Local Build Toolkit

These instructions are for a local, deterministic Unity build workflow.

## Operating rules

- Use the installed Unity Editor for compilation and builds; do not simulate a build.
- Read the project version, active target, build scenes, package identifier, XR packages, URP assets, signing configuration and existing build settings before changing anything.
- Treat `CodexBuild/Profiles/*.json` as declarative validation profiles. Do not copy secrets into them.
- Never create, replace, export, upload, or publish a keystore. Never print keystore passwords, aliases, tokens, or signing material.
- Do not change `ProjectSettings`, package manifests, scenes, quality assets, URP assets, XR settings, or player settings unless the user explicitly requests that change.
- A build request authorizes local build and validation work; it does not authorize release, store upload, or external communication.
- Filter Unity logs locally and return only actionable failures, warnings, artifact paths, and validation results.
- Do not claim success without a real Unity exit code, a build report, and artifact validation.
- Preserve unrelated user changes and stop before destructive or scope-expanding actions.

## Efficient Codex workflow

1. Inspect targeted files and the selected profile.
2. Run `Scripts\PowerShell\validate-install.ps1` or a profile validation pass.
3. Build locally with `Scripts\PowerShell\build.ps1`.
4. Read the filtered summary, not the full Unity log, unless a failure requires deeper inspection.
5. Report exact artifacts and remaining blockers.

Use the economy profile for routine checks, balanced for normal Unity engineering, and advanced only for difficult architecture, native-plugin, graphics, or persistent debugging work.
