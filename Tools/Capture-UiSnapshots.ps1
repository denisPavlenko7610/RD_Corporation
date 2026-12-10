param(
    [string] $OutputDirectory = 'Logs/UiSnapshots',
    [string] $UnityPath = '',
    [string] $TestFilter = 'RD.Corporation.Tests.OfficeUiSnapshots.CapturesTheOfficeInterface'
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$versionLine = Get-Content (Join-Path $projectRoot 'ProjectSettings/ProjectVersion.txt') | Select-Object -First 1
$version = ($versionLine -split ':')[1].Trim()
if (-not $UnityPath) {
    $UnityPath = Join-Path $env:ProgramFiles "Unity/Hub/Editor/$version/Editor/Unity.exe"
}

if (-not (Test-Path $UnityPath)) {
    throw "Unity $version was not found at $UnityPath. Pass -UnityPath."
}

$output = if ([IO.Path]::IsPathRooted($OutputDirectory)) { $OutputDirectory } else { Join-Path $projectRoot $OutputDirectory }
New-Item -ItemType Directory -Force $output | Out-Null
Get-ChildItem $output -Filter '*.png' -ErrorAction SilentlyContinue | Remove-Item
$env:RD_UI_SNAPSHOT_DIR = $output
$log = Join-Path $output 'capture.log'
$results = Join-Path $output 'results.xml'
$process = Start-Process -FilePath $UnityPath -Wait -PassThru -ArgumentList @(
    '-batchmode', '-projectPath', "`"$projectRoot`"", '-runTests', '-testPlatform', 'PlayMode',
    '-testFilter', $TestFilter, '-testResults', "`"$results`"", '-logFile', "`"$log`""
)
Write-Host "Unity exited with code $($process.ExitCode). Snapshots: $output"
exit $process.ExitCode
