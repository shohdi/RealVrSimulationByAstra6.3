param(
    [ValidateSet('Windows','Quest','Both')] [string]$Target = 'Both',
    [string]$Editor = 'C:\Program Files\Unity\Hub\Editor\6000.2.6f1\Editor\Unity.exe'
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
if (!(Test-Path -LiteralPath $Editor)) { throw 'Set -Editor to the path of Unity.exe.' }
if (Test-Path -LiteralPath (Join-Path $root 'Temp/UnityLockfile')) { throw 'Close the Unity editor for this project before running a batch build.' }
New-Item -ItemType Directory -Force -Path (Join-Path $root 'Builds') | Out-Null
function Build-VesperPlayer([string]$Name, [string]$Platform) {
    $log = Join-Path $root "Builds/build-$Name.log"
    $arguments = "-batchmode -quit -projectPath `"$root`" -buildTarget $Platform -executeMethod Astra.Editor.ExpeditionBuild.$Name -logFile `"$log`""
    Write-Host "Building $Name. Log is at $log"
    $process = Start-Process -FilePath $Editor -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
    if ($process.ExitCode -ne 0 -or (Select-String -LiteralPath $log -Pattern 'Shader error|error CS[0-9]|BuildFailedException')) {
        Get-Content -LiteralPath $log -Tail 50
        throw "Build failed. See $log"
    }
    if (!(Select-String -LiteralPath $log -Pattern 'Packaged Builds/')) { throw "Unity stopped before packaging. See $log" }
}
if ($Target -ne 'Quest') { Build-VesperPlayer 'Windows' 'Win64' }
if ($Target -ne 'Windows') { Build-VesperPlayer 'Quest' 'Android' }
