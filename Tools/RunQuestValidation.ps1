param([ValidateSet('Validate','Build','Immersion','Manta','Performance','GrabCheck','GloveTravelCheck','HandRegression')][string]$Mode='Validate')
& (Join-Path $PSScriptRoot 'Invoke-ReefCheck.ps1') -Mode $Mode
