$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$scratch=Join-Path $root '.tmp\AutomationTests'
New-Item -ItemType Directory -Force -Path $scratch | Out-Null
$parsed=0
foreach ($script in @(Get-ChildItem (Join-Path $PSScriptRoot 'UnityBuildToolkit\Scripts\PowerShell') -Filter '*.ps1') + @(Get-ChildItem $PSScriptRoot -Filter '*.ps1')) {
    $tokens=$null; $errors=$null
    [Management.Automation.Language.Parser]::ParseFile($script.FullName,[ref]$tokens,[ref]$errors) | Out-Null
    if ($errors.Count) { throw "PowerShell syntax: $($script.Name): $errors" }
    $parsed++
}
$validator=Join-Path $PSScriptRoot 'UnityBuildToolkit\Scripts\PowerShell\validate-artifact.ps1'
$profile=Join-Path $root 'CodexBuild\Profiles\quest.json'
$pwsh=(Get-Process -Id $PID).Path
$secretFixture=Join-Path $scratch 'redaction-input.log'
Set-Content -LiteralPath $secretFixture -Value 'warning password="alpha beta" token=''gamma delta'' -storepass "epsilon zeta"'
$filteredFixture=Join-Path $scratch 'redaction-output.log'
& (Join-Path $PSScriptRoot 'UnityBuildToolkit\Scripts\PowerShell\filter-log.ps1') -LogPath $secretFixture -OutputPath $filteredFixture | Out-Null
if ((Get-Content -LiteralPath $filteredFixture -Raw) -match 'alpha|beta|gamma|delta|epsilon|zeta') { throw 'Quoted secret redaction failed.' }
& $pwsh -NoProfile -File $validator -ProfilePath $profile -Artifact (Join-Path $scratch 'missing.apk') -OutputPath (Join-Path $scratch 'missing.json') | Out-Null
if ($LASTEXITCODE -eq 0) { throw 'Missing artifact incorrectly passed.' }
[IO.File]::WriteAllText((Join-Path $scratch 'corrupt.apk'),'not a zip')
& $pwsh -NoProfile -File $validator -ProfilePath $profile -Artifact (Join-Path $scratch 'corrupt.apk') -OutputPath (Join-Path $scratch 'corrupt.json') | Out-Null
if ($LASTEXITCODE -eq 0) { throw 'Corrupt APK incorrectly passed.' }
& node --check (Join-Path $PSScriptRoot 'project-context.mjs')
if ($LASTEXITCODE -ne 0) { throw 'Context script syntax failed.' }
foreach ($task in @('routine','coding','architecture')) { & (Join-Path $PSScriptRoot 'Select-CodexTask.ps1') -Task $task | Out-Null }
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { throw 'Build guard tests require the installed .NET Framework C# compiler.' }
$stub=Join-Path $scratch 'StubUnity.cs'
@'
using System;
using System.IO;
public class StubUnity {
 public static void Main(string[] args) {
  string report=null,project=null;
  for(int i=0;i<args.Length-1;i++){if(args[i]=="-codexReport")report=args[i+1];if(args[i]=="-projectPath")project=args[i+1];}
  if(File.Exists(Path.Combine(project,"emit-report.marker")))File.WriteAllText(report,"{\"status\":\"passed\",\"buildResult\":\"Succeeded\"}");
 }
}
'@ | Set-Content -LiteralPath $stub
$stubExe=Join-Path $scratch 'StubUnity.exe'
& $compiler /nologo /target:exe "/out:$stubExe" $stub
if ($LASTEXITCODE -ne 0) { throw 'Stub compiler failed.' }
$fixture=Join-Path $scratch 'Fixture'
foreach($folder in @('Assets\Editor\CodexBuildAutomation','ProjectSettings','CodexBuild\Profiles')) { New-Item -ItemType Directory -Force -Path (Join-Path $fixture $folder) | Out-Null }
Set-Content (Join-Path $fixture 'ProjectSettings\ProjectVersion.txt') 'm_EditorVersion: 6000.4.5f1'
Set-Content (Join-Path $fixture 'Assets\Editor\CodexBuildAutomation\CodexBuildAutomation.cs') '// test fixture only'
Copy-Item -LiteralPath $profile -Destination (Join-Path $fixture 'CodexBuild\Profiles\quest.json')
$build=Join-Path $PSScriptRoot 'UnityBuildToolkit\Scripts\PowerShell\build.ps1'
$out=Join-Path $scratch 'GuardOutput'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$marker=Join-Path $fixture 'emit-report.marker'
if (Test-Path -LiteralPath $marker) { Remove-Item -LiteralPath $marker }
Set-Content (Join-Path $out 'quest.unity-report.json') '{"status":"passed","buildResult":"Succeeded"}'
$result=& $pwsh -NoProfile -File $build -Project $fixture -UnityPath $stubExe -OutputRoot $out 2>&1 | Out-String
if ($LASTEXITCODE -eq 0 -or $result -notmatch 'without producing its build report') { throw 'Missing/stale report guard failed.' }
Set-Content -LiteralPath $marker 'test'
$result=& $pwsh -NoProfile -File $build -Project $fixture -UnityPath $stubExe -OutputRoot $out 2>&1 | Out-String
if ($LASTEXITCODE -eq 0 -or $result -notmatch 'produced no artifact') { throw 'Missing artifact guard failed.' }
[ordered]@{status='passed';powershellScripts=$parsed;negativeArtifactTests=2;buildGuardTests=2;quotedSecretRedaction='passed';modelRoutingPlans=3} | ConvertTo-Json
