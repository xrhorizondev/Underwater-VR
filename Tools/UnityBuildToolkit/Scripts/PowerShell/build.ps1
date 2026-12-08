[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Project,
    [ValidateSet('quest', 'android', 'pcvr', 'desktop', 'other')][string]$Profile = 'quest',
    [ValidateSet('standard', 'strict')][string]$Validation = 'standard',
    [string]$UnityPath,
    [string]$OutputRoot,
    [switch]$ValidateOnly,
    [switch]$AllowProjectSettingsChanges
)

. (Join-Path $PSScriptRoot 'common.ps1')

$toolkitRoot = Get-ToolkitRoot
$resolvedProject = Assert-UnityProject -Project $Project
$profileRoot = Join-Path $resolvedProject 'CodexBuild\Profiles'
$editorScript = Join-Path $resolvedProject 'Assets\Editor\CodexBuildAutomation\CodexBuildAutomation.cs'
if (-not (Test-Path -LiteralPath $editorScript -PathType Leaf)) {
    throw "Toolkit is not installed in this project. Run install.ps1 first: $resolvedProject"
}

$profileObject = Get-ToolkitProfile -Profile $Profile -ProfileRoot $profileRoot
$artifactPath = Get-ArtifactPath -Project $resolvedProject -ProfileObject $profileObject -OutputRoot $OutputRoot
$artifactDirectory = Split-Path -Parent $artifactPath
New-Item -ItemType Directory -Force -Path $artifactDirectory | Out-Null
$logPath = Join-Path $artifactDirectory ($Profile + '.unity.log')
$summaryPath = Join-Path $artifactDirectory ($Profile + '.summary.log')
$unityReportPath = Join-Path $artifactDirectory ($Profile + '.unity-report.json')
$artifactReportPath = Join-Path $artifactDirectory ($Profile + '.artifact-report.json')
$unity = Resolve-UnityEditor -UnityPath $UnityPath

$arguments = @(
    '-batchmode',
    '-quit',
    '-nographics',
    '-projectPath', $resolvedProject,
    '-executeMethod', 'CodexBuildAutomation.Build',
    '-codexProfile', $Profile,
    '-codexValidation', $Validation,
    '-codexOutput', $artifactPath,
    '-codexReport', $unityReportPath,
    '-logFile', $logPath
)
if ($ValidateOnly) { $arguments += '-codexValidateOnly' }
if ($AllowProjectSettingsChanges) { $arguments += '-codexAllowTargetSwitch' }

Write-Output "Unity: $unity"
Write-Output "Project: $resolvedProject"
Write-Output "Profile: $Profile ($Validation validation)"
Write-Output "Artifact: $artifactPath"
if ($AllowProjectSettingsChanges) {
    Write-Warning 'Active target switching was explicitly enabled. Other project settings remain read-only.'
}

$exitCode = 1
# Remove only this invocation's old reports: never accept a stale successful report.
foreach ($reportPath in @($unityReportPath, $artifactReportPath)) {
    if (Test-Path -LiteralPath $reportPath) { Remove-Item -LiteralPath $reportPath }
}
Push-Location $resolvedProject
try {
    $quotedArguments = $arguments | ForEach-Object { if ($_ -match '\s') { '"' + $_ + '"' } else { $_ } }
    $unityProcess = Start-Process -FilePath $unity -ArgumentList $quotedArguments -Wait -PassThru -WindowStyle Hidden
    $exitCode = $unityProcess.ExitCode
}
finally {
    Pop-Location
}

if ($exitCode -eq 0) {
    if (-not (Test-Path -LiteralPath $unityReportPath -PathType Leaf)) {
        throw "Unity returned zero without producing its build report: $unityReportPath"
    }
    $report = Get-Content -LiteralPath $unityReportPath -Raw | ConvertFrom-Json
    if ($report.status -ne 'passed') { throw 'Unity report did not pass validation.' }
    if (-not $ValidateOnly) {
        if ($report.buildResult -ne 'Succeeded') { throw "Unity build result: $($report.buildResult)" }
        if (-not (Test-Path -LiteralPath $artifactPath -PathType Leaf)) { throw "Unity produced no artifact: $artifactPath" }
    }
}

if (Test-Path -LiteralPath $logPath -PathType Leaf) {
    & (Join-Path $toolkitRoot 'Scripts\PowerShell\filter-log.ps1') -LogPath $logPath -OutputPath $summaryPath | Out-Host
}

if (($exitCode -eq 0) -and (-not $ValidateOnly) -and (Test-Path -LiteralPath $artifactPath -PathType Leaf)) {
    & (Join-Path $toolkitRoot 'Scripts\PowerShell\validate-artifact.ps1') `
        -ProfilePath (Join-Path $profileRoot ($Profile + '.json')) `
        -Artifact $artifactPath `
        -OutputPath $artifactReportPath `
        -UnityPath $unity `
        -Strict:($Validation -eq 'strict') | Out-Host
    if ($LASTEXITCODE -ne 0) { $exitCode = $LASTEXITCODE }
}

if ($exitCode -ne 0) {
    Write-Error "Unity build or validation failed with exit code $exitCode. Read the filtered summary: $summaryPath"
}
else {
    Write-Output "Completed successfully. Filtered summary: $summaryPath"
}

exit $exitCode
