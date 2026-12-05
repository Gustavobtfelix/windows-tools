# Records the README demo GIFs into assets\demos\.
# Requires ffmpeg on PATH. Do not use the computer while it records (about 1 minute):
# if a window from another program shows up over the recording area, recording stops.
#
#   .\tools\record-demos.ps1                      # every demo
#   .\tools\record-demos.ps1 transparencia arrastar
param([string[]]$Demos)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $PSScriptRoot 'DemoRecorder\DemoRecorder.csproj'
$frames = Join-Path ([IO.Path]::GetTempPath()) 'windows-tools-demo-frames'
$out = Join-Path $root 'assets\demos'

if (-not (Get-Command ffmpeg -ErrorAction SilentlyContinue)) { throw 'ffmpeg not found on PATH.' }

dotnet build $project -c Release | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }

$exe = Join-Path $PSScriptRoot 'DemoRecorder\bin\Release\net10.0-windows\DemoRecorder.exe'
& $exe $frames @Demos
if ($LASTEXITCODE -ne 0) { throw "Recording failed (exit code $LASTEXITCODE)." }

New-Item -ItemType Directory -Force $out | Out-Null
foreach ($dir in Get-ChildItem $frames -Directory) {
    if ($Demos -and $dir.Name -notin $Demos) { continue }
    $gif = Join-Path $out "$($dir.Name).gif"
    $filter = 'scale=800:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=128:stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle'
    ffmpeg -v error -y -framerate 12 -i (Join-Path $dir.FullName '%04d.png') -vf $filter -loop 0 $gif
    if ($LASTEXITCODE -ne 0) { throw "ffmpeg failed for $($dir.Name)." }
    '{0,-16} {1,6:N0} KB' -f $dir.Name, ((Get-Item $gif).Length / 1KB)
}
