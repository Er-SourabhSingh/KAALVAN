# Sets up, tests, builds and installs the prototype. Run from any folder:
#   powershell -ExecutionPolicy Bypass -File c:\KAALVAN\Game\Tools\build.ps1
# Options: -SkipTests  -NoInstall
param([switch]$SkipTests, [switch]$NoInstall)
$ErrorActionPreference = 'Stop'

$project = Split-Path $PSScriptRoot -Parent
$logs = Join-Path $project 'Logs'
New-Item -ItemType Directory -Force $logs | Out-Null

$editor = Get-ChildItem 'C:\Program Files\Unity\Hub\Editor' -Directory -ErrorAction SilentlyContinue |
    Where-Object { $_.Name -like '6000.7.*' } | Sort-Object Name | Select-Object -Last 1
if (-not $editor) { throw 'Unity 6.7 (6000.7.x) was not found. Install it with Unity Hub first.' }
$unity = Join-Path $editor.FullName 'Editor\Unity.exe'
$android = Join-Path $editor.FullName 'Editor\Data\PlaybackEngines\AndroidPlayer'
if (-not (Test-Path $android)) { throw 'Android Build Support is missing. Add it in Unity Hub > Installs > Add modules.' }
Write-Host "Unity $($editor.Name)"

function Invoke-Unity([string]$Step, [string]$Arguments) {
    $log = Join-Path $logs "$Step.log"
    Write-Host "[$Step] running... log: $log"
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $process = Start-Process $unity -PassThru -ArgumentList "-batchmode -projectPath `"$project`" -logFile `"$log`" $Arguments"
    $null = $process.Handle   # keeps the exit code readable
    $process.WaitForExit()
    if ($process.ExitCode -ne 0) {
        Select-String -Path $log -Pattern 'error CS\d+|Exception:|BuildFailedException|^Error' |
            Select-Object -First 15 | ForEach-Object { Write-Host $_.Line }
        throw "$Step failed (exit code $($process.ExitCode)). See $log"
    }
    Write-Host ("[{0}] done in {1:0.0} min" -f $Step, $watch.Elapsed.TotalMinutes)
}

Invoke-Unity 'setup' '-quit -buildTarget Android -executeMethod Kaalvan.Editor.ProjectSetup.Run'
if (-not $SkipTests) {
    Invoke-Unity 'tests' "-runTests -testPlatform EditMode -testResults `"$logs\test-results.xml`""
    [xml]$results = Get-Content "$logs\test-results.xml"
    Write-Host "Tests: $($results.'test-run'.passed) passed, $($results.'test-run'.failed) failed"
}
Invoke-Unity 'build' '-quit -buildTarget Android -executeMethod Kaalvan.Editor.AndroidBuilder.BuildDevelopment'

$apk = Join-Path $project 'Builds\KAALVAN-prototype.apk'
Write-Host ("APK: {0} ({1:0} MB)" -f $apk, ((Get-Item $apk).Length / 1MB))
if ($NoInstall) { return }

$adb = Join-Path $android 'SDK\platform-tools\adb.exe'
if (-not (Test-Path $adb)) { Write-Host 'adb not found. Copy the APK to the phone by hand.'; return }
$devices = @(& $adb devices | Select-Object -Skip 1 | Where-Object { $_ -match "\tdevice$" })
if ($devices.Count -eq 0) { Write-Host 'No phone found. Connect it, allow USB debugging, and run again with -SkipTests.'; return }
& $adb install -r $apk
if ($LASTEXITCODE -ne 0) { throw 'Installation on the phone failed.' }
& $adb shell monkey -p com.kaalvan.prototype -c android.intent.category.LAUNCHER 1 | Out-Null
Write-Host 'Started on the phone.'
