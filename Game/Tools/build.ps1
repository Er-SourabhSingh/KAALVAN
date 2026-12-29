# Sets up, tests and builds the prototype, then installs it on a running Android emulator.
# It never installs on a real phone. Run from any folder:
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
Invoke-Unity 'build' '-quit -buildTarget Android -executeMethod Kaalvan.Editor.AndroidBuilder.BuildEmulator'

$apk = Join-Path $project 'Builds\KAALVAN-emulator.apk'
Write-Host ("APK: {0} ({1:0} MB)" -f $apk, ((Get-Item $apk).Length / 1MB))
if ($NoInstall) { return }

$adb = Join-Path $android 'SDK\platform-tools\adb.exe'
if (-not (Test-Path $adb)) { Write-Host 'adb not found. The APK was not installed.'; return }
$devices = @(& $adb devices | Select-Object -Skip 1 | Where-Object { $_ -match "^emulator-\d+\tdevice$" })
if ($devices.Count -eq 0) { Write-Host 'No running emulator found. Start one and run again with -SkipTests. Real phones are ignored on purpose.'; return }
$serial = ($devices[0] -split "\t")[0]
& $adb -s $serial install -r $apk
if ($LASTEXITCODE -ne 0) { throw 'Installation on the emulator failed.' }
# Vulkan freezes the emulator on this PC (BUG-0003), so OpenGL ES is used there.
& $adb -s $serial shell am start -n com.kaalvan.prototype/com.unity3d.player.UnityPlayerGameActivity -e unity -force-gles30 | Out-Null
Write-Host "Started on $serial."
