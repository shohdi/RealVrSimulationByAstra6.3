param([switch]$EncodeOnly)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$player = Join-Path $root 'Builds/Windows/Vesper.exe'
$log = Join-Path $root 'Builds/movement.log'
$dir = Join-Path $root 'Builds/Motion'
$movie = Join-Path $root 'Builds/Vesper-Movement.mp4'
if (!$EncodeOnly) {
    $p = Start-Process -FilePath $player -ArgumentList "-batchmode -survey -motion -logFile `"$log`"" -WindowStyle Hidden -PassThru
    if (!$p.WaitForExit(300000)) { $p.Kill(); throw "Capture timed out. See $log" }
    if ($p.ExitCode -ne 0) { throw "Recording failed. See $log" }
}
if (!(Select-String -LiteralPath $log 'Motion frames 1200') -or
    (Select-String -LiteralPath $log 'Exception|Audio capture failed|Shader error')) { throw "Check $log" }
$rate = (Select-String -LiteralPath $log 'Motion sample rate ([0-9]+) channels Stereo').Matches.Groups[1].Value
if (!$rate) { throw 'Expected a stereo recording from Unity.' }
$pcm = Join-Path $dir 'Sound.f32le'
# Unity returns whole DSP blocks. Pad or trim a partial last video frame.
if ([math]::Abs((Get-Item -LiteralPath $pcm).Length / (8 * [int]$rate) - 40) -gt (1 / 30)) { throw 'Unexpected audio duration.' }
& ffmpeg.exe -loglevel error -y -framerate 30 -i (Join-Path $dir '%04d.jpg') -f f32le -ar $rate -ac 2 -i $pcm -af 'volume=4dB,apad,afade=t=in:d=0.1,afade=t=out:st=39.76:d=0.24' -t 40 -c:v libx264 -preset fast -crf 18 -pix_fmt yuv420p -c:a aac -b:a 192k -movflags +faststart $movie
if ($LASTEXITCODE -ne 0) {throw 'Encoding failed.'}
Write-Host "Saved $movie"
