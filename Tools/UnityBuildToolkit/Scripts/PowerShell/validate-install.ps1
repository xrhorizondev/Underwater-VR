[CmdletBinding()]
param(
    [string]$Project,
    [string]$UnityPath,
    [string]$OutputPath
)

. (Join-Path $PSScriptRoot 'common.ps1')

$toolkitRoot = Get-ToolkitRoot
$errors = @()
$warnings = @()
$checks = @()

function Check-Path {
    param([string]$Name, [string]$Path, [switch]$Required)
    $exists = Test-Path -LiteralPath $Path
    $script:checks += [PSCustomObject]@{ name = $Name; exists = $exists; path = $Path }
    if (-not $exists -and $Required) { $script:errors += "$Name missing: $Path" }
}

Check-Path -Name 'AGENTS.md' -Path (Join-Path $toolkitRoot 'AGENTS.md') -Required
Check-Path -Name 'Unity editor script' -Path (Join-Path $toolkitRoot 'Scripts\Unity\CodexBuildAutomation.cs') -Required
foreach ($name in @('install.ps1', 'build.ps1', 'filter-log.ps1', 'validate-artifact.ps1', 'validate-install.ps1')) {
    Check-Path -Name $name -Path (Join-Path $toolkitRoot ('Scripts\PowerShell\' + $name)) -Required
}

foreach ($profilePath in (Get-ChildItem -LiteralPath (Join-Path $toolkitRoot 'Profiles') -Filter '*.json' -File -ErrorAction SilentlyContinue)) {
    try {
        $profile = Get-Content -LiteralPath $profilePath.FullName -Raw | ConvertFrom-Json
        $checks += [PSCustomObject]@{ name = "profile:$($profilePath.BaseName)"; valid = ([int]$profile.schemaVersion -eq 1); path = $profilePath.FullName }
        if ([int]$profile.schemaVersion -ne 1) { $errors += "Unsupported profile schema: $($profilePath.FullName)" }
    }
    catch {
        $errors += "Invalid profile JSON: $($profilePath.FullName)"
    }
}

if ($UnityPath) {
    try {
        $resolvedUnity = Resolve-UnityEditor -UnityPath $UnityPath
        $checks += [PSCustomObject]@{ name = 'Unity editor'; valid = $true; path = $resolvedUnity }
    }
    catch { $errors += $_.Exception.Message }
}
else {
    try {
        $resolvedUnity = Resolve-UnityEditor
        $checks += [PSCustomObject]@{ name = 'Unity editor'; valid = $true; path = $resolvedUnity }
    }
    catch { $warnings += $_.Exception.Message }
}

if ($Project) {
    try {
        $resolvedProject = Assert-UnityProject -Project $Project
        $projectScript = Join-Path $resolvedProject 'Assets\Editor\CodexBuildAutomation\CodexBuildAutomation.cs'
        Check-Path -Name 'project editor script' -Path $projectScript -Required
        Check-Path -Name 'project profiles' -Path (Join-Path $resolvedProject 'CodexBuild\Profiles') -Required
    }
    catch { $errors += $_.Exception.Message }
}

$status = if ($errors.Count -eq 0) { 'passed' } else { 'failed' }
$report = [PSCustomObject]@{ status = $status; toolkit = $toolkitRoot; checks = @($checks); warnings = @($warnings); errors = @($errors) }
if ($OutputPath) {
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $OutputPath) | Out-Null
    $report | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $OutputPath -Encoding UTF8
}
$report | ConvertTo-Json -Depth 8
if ($errors.Count -gt 0) { exit 1 }
exit 0
