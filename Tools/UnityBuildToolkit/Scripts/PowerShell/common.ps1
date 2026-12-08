Set-StrictMode -Version Latest

$script:CommonScriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path

function Get-ToolkitRoot {
    return (Split-Path -Parent (Split-Path -Parent $script:CommonScriptRoot))
}

function Assert-UnityProject {
    param([Parameter(Mandatory = $true)][string]$Project)

    if (-not (Test-Path -LiteralPath $Project -PathType Container)) {
        throw "Unity project directory was not found: $Project"
    }

    $resolved = (Resolve-Path -LiteralPath $Project).Path
    foreach ($required in @('Assets', 'ProjectSettings', 'ProjectSettings\ProjectVersion.txt')) {
        if (-not (Test-Path -LiteralPath (Join-Path $resolved $required))) {
            throw "The path does not look like a Unity project because '$required' is missing: $resolved"
        }
    }

    return $resolved
}

function Get-ToolkitProfile {
    param(
        [Parameter(Mandatory = $true)][string]$Profile,
        [Parameter(Mandatory = $true)][string]$ProfileRoot
    )

    if ($Profile -notmatch '^[a-zA-Z0-9_-]+$') {
        throw "Invalid profile name: $Profile"
    }

    $path = Join-Path $ProfileRoot ($Profile + '.json')
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw "Profile was not found: $path"
    }

    try {
        $profileObject = Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
    }
    catch {
        throw "Profile is not valid JSON: $path. $($_.Exception.Message)"
    }

    if ([int]$profileObject.schemaVersion -ne 1) {
        throw "Unsupported profile schema in $path"
    }

    return $profileObject
}

function Resolve-UnityEditor {
    param([string]$UnityPath)

    if ($UnityPath) {
        if (-not (Test-Path -LiteralPath $UnityPath -PathType Leaf)) {
            throw "Unity Editor was not found at: $UnityPath"
        }
        return (Resolve-Path -LiteralPath $UnityPath).Path
    }

    $programFiles = [Environment]::GetEnvironmentVariable('ProgramFiles')
    $programFilesX86 = [Environment]::GetEnvironmentVariable('ProgramFiles(x86)')
    $roots = @(
        (Join-Path $programFiles 'Unity\Hub\Editor'),
        (Join-Path $programFilesX86 'Unity\Hub\Editor')
    ) | Where-Object { $_ -and (Test-Path -LiteralPath $_ -PathType Container) }

    $candidates = @()
    foreach ($root in $roots) {
        foreach ($editor in (Get-ChildItem -LiteralPath $root -Directory -ErrorAction SilentlyContinue)) {
            $candidate = Join-Path $editor.FullName 'Editor\Unity.exe'
            if (Test-Path -LiteralPath $candidate -PathType Leaf) {
                $candidates += [PSCustomObject]@{ Name = $editor.Name; Path = $candidate }
            }
        }
    }

    if ($candidates.Count -eq 0) {
        throw "No Unity Hub Editor installation was found. Supply -UnityPath explicitly."
    }

    return ($candidates | Sort-Object Name -Descending | Select-Object -First 1).Path
}

function Get-ArtifactPath {
    param(
        [Parameter(Mandatory = $true)][string]$Project,
        [Parameter(Mandatory = $true)]$ProfileObject,
        [string]$OutputRoot
    )

    if (-not $OutputRoot) {
        $OutputRoot = Join-Path $Project 'Builds\Codex'
    }

    if (-not [IO.Path]::IsPathRooted($OutputRoot)) {
        $OutputRoot = Join-Path $Project $OutputRoot
    }

    $extension = [string]$ProfileObject.artifactExtension
    if (-not $extension) { $extension = '.bin' }
    $fileName = [string]$ProfileObject.name + $extension
    return [IO.Path]::GetFullPath((Join-Path $OutputRoot $fileName))
}

function Write-CompactResult {
    param(
        [string]$Status,
        [string]$Message,
        [string[]]$Warnings = @(),
        [string[]]$Errors = @()
    )

    [PSCustomObject]@{
        status = $Status
        message = $Message
        warnings = @($Warnings)
        errors = @($Errors)
    } | ConvertTo-Json -Depth 5
}
