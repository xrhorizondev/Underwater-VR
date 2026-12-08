[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$LogPath,
    [Parameter(Mandatory = $true)][string]$OutputPath
)

if (-not (Test-Path -LiteralPath $LogPath -PathType Leaf)) {
    throw "Unity log was not found: $LogPath"
}

$patterns = '(?i)(CODEX_BUILD|error|exception|failed|failure|warning|license|android|keystore|obb|architecture|orientation|urp|render pipeline)'
$lines = Get-Content -LiteralPath $LogPath -ErrorAction Stop
$selected = @($lines | Where-Object { $_ -match $patterns })

$redacted = foreach ($line in $selected) {
    $line `
        -replace '(?i)(password|passwd|secret|token|api[_-]?key|keystorepass|keyaliaspass)\s*[:=]\s*(?:"[^"]*"|''[^'']*''|[^\s,;]+)', '$1=<redacted>' `
        -replace '(?i)(-storepass|-keypass)\s+(?:"[^"]*"|''[^'']*''|[^\s]+)', '$1 <redacted>'
}

$directory = Split-Path -Parent $OutputPath
New-Item -ItemType Directory -Force -Path $directory | Out-Null
$header = @(
    "# Filtered Unity log summary",
    "# Source: $LogPath",
    "# Lines selected locally; credentials and secret-like values are redacted.",
    ""
)
($header + $redacted) | Set-Content -LiteralPath $OutputPath -Encoding UTF8

[PSCustomObject]@{
    source = $LogPath
    output = $OutputPath
    selectedLines = $redacted.Count
    diagnosticMatches = @($redacted | Where-Object { $_ -match '(?i)error|exception|failed|failure' }).Count
    note = 'Lexical matches include benign startup messages and command flags; use the Unity report and exit code for build outcome.'
    warnings = @($redacted | Where-Object { $_ -match '(?i)warning' }).Count
} | ConvertTo-Json -Depth 4
