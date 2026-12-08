[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Project,
    [switch]$Force,
    [switch]$InstallProjectAgents
)

. (Join-Path $PSScriptRoot 'common.ps1')

$toolkitRoot = Get-ToolkitRoot
$resolvedProject = Assert-UnityProject -Project $Project
$timestamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$backupRoot = Join-Path $resolvedProject ("CodexBuild\Backups\" + $timestamp)

function Copy-ToolkitFileSafely {
    param(
        [Parameter(Mandatory = $true)][string]$Source,
        [Parameter(Mandatory = $true)][string]$Destination
    )

    $destinationDirectory = Split-Path -Parent $Destination
    New-Item -ItemType Directory -Force -Path $destinationDirectory | Out-Null

    if (Test-Path -LiteralPath $Destination -PathType Leaf) {
        $same = (Get-FileHash -LiteralPath $Source -Algorithm SHA256).Hash -eq (Get-FileHash -LiteralPath $Destination -Algorithm SHA256).Hash
        if ($same) {
            Write-Output "Already current: $Destination"
            return
        }

        if (-not $Force) {
            throw "Refusing to overwrite an existing toolkit file. Review it or rerun with -Force: $Destination"
        }

        $relative = $Destination.Substring($resolvedProject.Length).TrimStart('\')
        $backupPath = Join-Path $backupRoot $relative
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $backupPath) | Out-Null
        Copy-Item -LiteralPath $Destination -Destination $backupPath -Force
        Write-Output "Backed up replaced toolkit file: $backupPath"
    }

    Copy-Item -LiteralPath $Source -Destination $Destination -Force
    Write-Output "Installed: $Destination"
}

$editorSource = Join-Path $toolkitRoot 'Scripts\Unity\CodexBuildAutomation.cs'
$editorDestination = Join-Path $resolvedProject 'Assets\Editor\CodexBuildAutomation\CodexBuildAutomation.cs'
Copy-ToolkitFileSafely -Source $editorSource -Destination $editorDestination

$profileRoot = Join-Path $toolkitRoot 'Profiles'
$profileDestinationRoot = Join-Path $resolvedProject 'CodexBuild\Profiles'
foreach ($profile in (Get-ChildItem -LiteralPath $profileRoot -Filter '*.json' -File)) {
    Copy-ToolkitFileSafely -Source $profile.FullName -Destination (Join-Path $profileDestinationRoot $profile.Name)
}

if ($InstallProjectAgents) {
    $agentDestination = Join-Path $resolvedProject 'AGENTS.md'
    if (Test-Path -LiteralPath $agentDestination -PathType Leaf) {
        throw "AGENTS.md already exists. Review and merge the toolkit AGENTS.md manually; it was not overwritten."
    }
    Copy-Item -LiteralPath (Join-Path $toolkitRoot 'AGENTS.md') -Destination $agentDestination
    Write-Output "Installed project instructions: $agentDestination"
}

Write-Output "Toolkit installation complete. No ProjectSettings, Packages, scenes, URP assets, XR settings, keystores, or credentials were changed."
