param([switch]$EncodeOnly)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$player = Join-Path $root 'Builds/Windows/Vesper.exe'
$log = Join-Path $root 'Builds/tour.log'
$frames = Join-Path $root 'Builds/Frames'
$sounds = Join-Path $root 'Assets/Astra/Sound/Resources/WildAudio'
$movie = Join-Path $root 'Builds/Vesper-Tour.mp4'
$ffmpeg = (Get-Command ffmpeg -CommandType Application).Source
if (!$EncodeOnly) {
    if (!(Test-Path -LiteralPath $player)) { throw 'Build the Windows game before filming.' }
    $arguments = "-batchmode -survey -film -logFile `"$log`""
    $process = Start-Process -FilePath $player -ArgumentList $arguments -WindowStyle Hidden -PassThru
    if (!$process.WaitForExit(600000)) {
        $process.Kill()
        throw "Capture timed out. See $log"
    }
    if ($process.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -Pattern 'Captured shot 7') -or
        (Select-String -LiteralPath $log -Pattern 'Exception|Shader error')) { throw "Capture failed. See $log" }
}
if (!(Test-Path -LiteralPath (Join-Path $frames '1439.jpg'))) { throw 'The capture is incomplete.' }

# Each row holds an in-game recording, the cue time, the duration and the gain.
$cues = @(
    @('Canopy', 0, 12.8, 0.82), @('Finches', 0, 9.4, 0.35), @('Lion', 3.94, 3.79, 0.37),
    @('Veil', 7.25, 2.69, 0.56), @('Scrape', 8.26, 3.8, 0.25),
    @('Eagle', 11.18, 1.38, 0.42), @('Thermal', 11.75, 8.25, 0.58),
    @('Cascade', 10.45, 10.2, 0.84), @('Beat', 16.03, 0.49, 0.31), @('Beat', 17.14, 0.49, 0.3),
    @('Grotto', 19.74, 5.14, 1.42), @('Canopy', 23.76, 4.73, 0.72), @('Finches', 23.86, 4, 0.37),
    @('Veil', 27.14, 2.69, 0.51), @('Scrape', 27.98, 4.1, 0.84), @('Dive', 31.7, 1.04, 0.88),
    @('Pelagic', 31.85, 12.42, 0.92), @('Shoals', 32.09, 12.0, 0.54),
    @('Surface', 43.78, 2.37, 0.48), @('Thermal', 43.92, 4.08, 0.72), @('Cascade', 43.84, 4.16, 0.68)
)
for ($step=0; $step -lt 13; $step++) {
    $cues += ,@("Step$($step%6)", (8.08+0.29*$step), 0.32, 0.28)
}
$arguments = @('-hide_banner','-loglevel','error','-y','-framerate','30','-i',(Join-Path $frames '%04d.jpg'))
$graph = ''
$mix = ''
for ($i=0; $i -lt $cues.Count; $i++) {
    $clip,$time,$duration,$gain=$cues[$i]
    $arguments += @('-i',(Join-Path $sounds "$clip.ogg"))
    $fadeIn=[math]::Min(0.35,0.09*$duration)
    $fadeOut=[math]::Min(0.72,0.2*$duration)
    $delay=[math]::Round(1000*$time)
    $graph += "[$($i+1):a]atrim=0:$duration,asetpts=PTS-STARTPTS,afade=in:0:d=$fadeIn,afade=t=out:st=$($duration-$fadeOut):d=$fadeOut,volume=$gain,adelay=${delay}:all=1[a$i];"
    $mix += "[a$i]"
}
$graph += "${mix}amix=inputs=$($cues.Count):normalize=0:duration=longest,alimiter=limit=0.94:level=0,apad=whole_dur=48[a];"
$graph += '[0:v]format=yuv420p,fade=t=in:st=0:d=0.35'
foreach ($cut in 8,12,20,24,28,32,44) {
    $graph += ",fade=t=out:st=$($cut-0.16):d=0.16:enable='lt(t,$cut)',fade=t=in:st=${cut}:d=0.16:enable='gte(t,$cut)'"
}
$graph += ',fade=t=out:st=47.4:d=0.6[v]'
& $ffmpeg @arguments -filter_complex $graph -map '[v]' -map '[a]' -t 48 -c:v libx264 -preset fast -crf 18 -c:a aac -b:a 192k -movflags +faststart $movie
if ($LASTEXITCODE -ne 0) { throw 'Encoding failed.' }
Write-Host "Saved $movie"
