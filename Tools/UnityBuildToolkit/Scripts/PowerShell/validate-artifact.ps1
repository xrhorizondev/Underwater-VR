[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$ProfilePath,
    [Parameter(Mandatory = $true)][string]$Artifact,
    [Parameter(Mandatory = $true)][string]$OutputPath,
    [string]$ApkSignerPath,
    [string]$UnityPath,
    [switch]$Strict
)

Set-StrictMode -Version Latest

if (-not (Test-Path -LiteralPath $ProfilePath -PathType Leaf)) { throw "Profile not found: $ProfilePath" }
$profile = Get-Content -LiteralPath $ProfilePath -Raw | ConvertFrom-Json
$errors = @()
$warnings = @()
$checks = @()

function Add-Check {
    param([string]$Name, [bool]$Passed, [string]$Message)
    $script:checks += [PSCustomObject]@{ name = $Name; passed = $Passed; message = $Message }
    if (-not $Passed) { $script:errors += "${Name}: $Message" }
}

if (-not (Test-Path -LiteralPath $Artifact -PathType Leaf)) {
    Add-Check -Name 'artifact-exists' -Passed $false -Message "Artifact not found: $Artifact"
}
else {
    $item = Get-Item -LiteralPath $Artifact
    Add-Check -Name 'artifact-non-empty' -Passed ($item.Length -gt 0) -Message ("Size: " + $item.Length + ' bytes')

    if ([string]$profile.artifactKind -eq 'apk') {
        if ([IO.Path]::GetExtension($Artifact).ToLowerInvariant() -ne '.apk') {
            Add-Check -Name 'apk-extension' -Passed $false -Message 'Expected an .apk artifact.'
        }

        [Reflection.Assembly]::LoadWithPartialName('System.IO.Compression.FileSystem') | Out-Null
        $archive = $null
        try {
            $archive = [IO.Compression.ZipFile]::OpenRead($Artifact)
            $entries = @($archive.Entries | ForEach-Object { $_.FullName })
            if ($profile.validation.requireAndroidManifest) {
                Add-Check -Name 'android-manifest' -Passed ($entries -contains 'AndroidManifest.xml') -Message 'AndroidManifest.xml must be present in the APK.'
            }
            if ($profile.validation.requireArm64Library) {
                $arm64 = @($entries | Where-Object { $_ -like 'lib/arm64-v8a/*' })
                Add-Check -Name 'arm64-library' -Passed ($arm64.Count -gt 0) -Message 'No lib/arm64-v8a entry was found.'
            }
        }
        catch {
            Add-Check -Name 'apk-archive' -Passed $false -Message $_.Exception.Message
        }
        finally {
            if ($archive) { $archive.Dispose() }
        }

        if ($profile.obb.enabled -and $profile.obb.required) {
            $package = [string]$profile.obb.packageIdentifier
            if (-not $package) { $package = [string]$profile.applicationIdentifier }
            $versionCode = [int]$profile.obb.expectedVersionCode
            if (-not $package -or $versionCode -le 0) {
                Add-Check -Name 'obb-profile' -Passed $false -Message 'OBB is required but packageIdentifier and expectedVersionCode are not configured.'
            }
            else {
                $expectedObb = Join-Path (Split-Path -Parent $Artifact) ("main.$versionCode.$package.obb")
                Add-Check -Name 'obb-presence' -Passed (Test-Path -LiteralPath $expectedObb -PathType Leaf) -Message "Expected OBB: $expectedObb"
                if (Test-Path -LiteralPath $expectedObb -PathType Leaf) {
                    Add-Check -Name 'obb-non-empty' -Passed ((Get-Item -LiteralPath $expectedObb).Length -gt 0) -Message 'OBB is empty.'
                }
            }
        }

        if (-not $ApkSignerPath -and $UnityPath) {
            $androidRoot = Join-Path (Split-Path -Parent $UnityPath) 'Data\PlaybackEngines\AndroidPlayer'
            $signers = @(Get-ChildItem (Join-Path $androidRoot 'SDK\build-tools\*\apksigner.bat') -ErrorAction SilentlyContinue | Sort-Object FullName -Descending)
            if ($signers.Count) { $ApkSignerPath = $signers[0].FullName }
            if (-not $env:JAVA_HOME -and (Test-Path (Join-Path $androidRoot 'OpenJDK\bin\java.exe'))) { $env:JAVA_HOME = Join-Path $androidRoot 'OpenJDK' }
        }
        $apksigner = if ($ApkSignerPath) { Get-Command $ApkSignerPath -ErrorAction Stop } else { Get-Command apksigner -ErrorAction SilentlyContinue }
        if ($apksigner) {
            $signingOutput = & $apksigner.Source verify --verbose $Artifact 2>&1 | Out-String
            Add-Check -Name 'apk-signature' -Passed ($LASTEXITCODE -eq 0) -Message (($signingOutput -replace '(?i)(certificate|sha-\w+):.*', '$1=<redacted>').Trim())
        }
        else {
            $warnings += 'apksigner was not found; cryptographic signature verification was not run.'
        }
    }
    elseif ([string]$profile.artifactKind -eq 'windows-executable') {
        Add-Check -Name 'windows-executable' -Passed ([IO.Path]::GetExtension($Artifact).ToLowerInvariant() -eq '.exe') -Message 'Expected a Windows .exe artifact.'
    }
    else {
        $warnings += "No specialized artifact validator is defined for kind '$($profile.artifactKind)'."
    }
}

if ($Strict -and $warnings.Count -gt 0) {
    $errors += $warnings
    $warnings = @()
}

$status = if ($errors.Count -eq 0) { 'passed' } else { 'failed' }
$report = [PSCustomObject]@{
    status = $status
    profile = [string]$profile.name
    artifact = [IO.Path]::GetFullPath($Artifact)
    checks = @($checks)
    warnings = @($warnings)
    errors = @($errors)
}
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $OutputPath) | Out-Null
$report | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $OutputPath -Encoding UTF8
$report | ConvertTo-Json -Depth 8
if ($errors.Count -gt 0) { exit 1 }
exit 0
