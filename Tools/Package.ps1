param([switch]$SourceOnly)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
if (Test-Path -LiteralPath (Join-Path $root 'Temp/UnityLockfile')) {
    throw 'Close Unity so temporary build settings are restored before packaging.'
}
$windows = Join-Path $root 'Builds/Windows'
$zip = Join-Path $root 'Builds/Vesper-Windows.zip'
$sources = Join-Path $root 'Builds/Vesper-Unity.zip'

# Preserve directories and include the font license with the player.
if (!$SourceOnly) {
    & tar.exe -a -cf $zip -C $windows 'Vesper.exe' 'Vesper_Data' 'UnityPlayer.dll' 'UnityCrashHandler64.exe' 'MonoBleedingEdge' 'D3D12' 'Quest Link.cmd' -C $root 'CREDITS.md' 'Docs/Controls.txt' 'Docs/Controls-ar.md' 'Assets/Astra/Resources/OFL.txt' 'Assets/Astra/Sound/Credits.md' 'Assets/Astra/Flora/Art.md' 'Assets/Astra/Reef/Art.md'
    if ($LASTEXITCODE -ne 0) { throw 'Windows packaging failed.' }
    Get-Item -LiteralPath $zip | Select-Object Name, Length
}
& tar.exe -a -cf $sources -C $root Assets Packages ProjectSettings Tools Docs 'Install on Quest.cmd' .gitignore README.md CREDITS.md
if ($LASTEXITCODE -ne 0) { throw 'Source packaging failed.' }
Get-Item -LiteralPath $sources | Select-Object Name, Length
