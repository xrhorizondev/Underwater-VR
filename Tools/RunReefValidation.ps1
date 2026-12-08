param([ValidateSet('CreateAndRender','Render','BuildWindows')][string]$Mode='CreateAndRender')
& (Join-Path $PSScriptRoot 'Invoke-ReefCheck.ps1') -Mode $Mode
