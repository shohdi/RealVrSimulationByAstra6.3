$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$player = Join-Path $root 'Builds/Windows/Vesper.exe'
$log = Join-Path $root 'Builds/check.log'
if (!(Test-Path -LiteralPath $player)) { throw 'Run Tools/Build.ps1 -Target Windows first.' }
$arguments = "-batchmode -survey -logFile `"$log`""
$process = Start-Process -FilePath $player -ArgumentList $arguments -WindowStyle Hidden -PassThru
if (!$process.WaitForExit(150000)) {
    $process.Kill()
    throw "Survey timed out. See $log"
}
Get-Content -LiteralPath $log | Select-String -Pattern '^SURVEY|Exception|Shader error'
if ($process.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -Pattern '^SURVEY FINISHED with 0 failures') -or
    (Select-String -LiteralPath $log -Pattern 'Exception|Shader error|^SURVEY FAIL ')) { throw "Survey failed. See $log" }
Write-Host 'The in-engine screenshots are in Builds/Windows/Survey.'
