param(
    [string]$Serial = '',
    [string]$Adb = 'C:\Program Files\Unity\Hub\Editor\6000.2.6f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe',
    [switch]$CheckOnly
)
$ErrorActionPreference = 'Stop'
$apk = Join-Path $PSScriptRoot '../Builds/Vesper-Quest3.apk'
if (!(Test-Path -LiteralPath $apk)) { throw 'Builds/Vesper-Quest3.apk is missing.' }
if (!(Test-Path -LiteralPath $Adb)) { $Adb = (Get-Command adb -CommandType Application).Source }
$devices = @(& $Adb devices -l | Where-Object { $_ -match '^\S+\s+device\s+.*model:Quest_3S?\b' })
if ($Serial) { $devices = @($devices | Where-Object { ($_.Trim() -split '\s+')[0] -eq $Serial }) }
if ($devices.Count -eq 0) {
    Write-Host 'No authorized Quest 3 or 3S found. Enable developer mode, connect a data cable and approve USB debugging inside the headset.'
    if ($CheckOnly) { return }
    throw 'No app was installed.'
}
if ($devices.Count -gt 1) { throw 'Multiple Quest headsets found. Select one with -Serial.' }
$id = ($devices[0].Trim() -split '\s+')[0]
Write-Host 'Found an authorized Quest headset.'
if ($CheckOnly) { return }
& $Adb -s $id install -r (Resolve-Path -LiteralPath $apk).Path
if ($LASTEXITCODE -ne 0) { throw 'Installation failed. See the ADB output above.' }
Write-Host 'Open Vesper Wilds under Unknown Sources in the headset.'
