[CmdletBinding()]
param(
    [ValidateSet('routine','coding','architecture')][string]$Task='routine',
    [string]$Prompt,
    [switch]$Execute
)
$ErrorActionPreference='Stop'
$codexRoot=if ($env:CODEX_HOME) {$env:CODEX_HOME} else {Join-Path $env:USERPROFILE '.codex'}
$catalog=Get-Content -LiteralPath (Join-Path $codexRoot 'models_cache.json') -Raw | ConvertFrom-Json
$preferences=switch ($Task) {
    routine { @('gpt-6-luna','gpt-5.6-luna','gpt-6.1-sol') }
    coding { @('gpt-6.2-sol','gpt-6.1-sol') }
    architecture { @('gpt-6.2-astra','gpt-6-astra') }
}
$effort=if ($Task -eq 'architecture') {'high'} else {'low'}
$chosen=$null
foreach ($candidate in $preferences) {
    $entry=@($catalog.models | Where-Object { $_.slug -eq $candidate -and @($_.supported_reasoning_levels.effort) -contains $effort })
    if ($entry.Count) { $chosen=$candidate; break }
}
if (-not $chosen) { throw 'No suitable model in the local catalog. Refresh model availability in Codex.' }
if (-not $Execute) {
    [ordered]@{task=$Task;model=$chosen;effort=$effort;source='local catalog; entitlement not tested';executesInference=$false} | ConvertTo-Json
    return
}
if (-not $Prompt) { throw 'Supply -Prompt when using -Execute.' }
& codex --model $chosen --config "model_reasoning_effort=$effort" exec $Prompt
if ($LASTEXITCODE -ne 0) { throw "Codex task failed: $LASTEXITCODE. No automatic retry or model escalation was performed." }
