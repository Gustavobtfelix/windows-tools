# Joins the demos into a single MP4 (with title cards) for social media: assets\demos\windows-tools.mp4.
# Uses the raw frames left by tools\record-demos.ps1 (sharper); falls back to the GIFs in assets\demos.
# Requires ffmpeg on PATH.
#
#   .\tools\make-video.ps1
#   .\tools\make-video.ps1 -Width 1280 -Height 800
param([int]$Width = 1920, [int]$Height = 1200)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$root = Split-Path $PSScriptRoot -Parent
$frames = Join-Path ([IO.Path]::GetTempPath()) 'windows-tools-demo-frames'
$demos = Join-Path $root 'assets\demos'
$out = Join-Path $demos 'windows-tools.mp4'
$work = Join-Path ([IO.Path]::GetTempPath()) 'windows-tools-video'
$fps = 30
$fade = 0.3

if (-not (Get-Command ffmpeg -ErrorAction SilentlyContinue)) { throw 'ffmpeg not found on PATH.' }
New-Item -ItemType Directory -Force $work | Out-Null

$repo = 'github.com/Gustavobtfelix/windows-tools'
$url = git -C $root remote get-url origin 2>$null
if ($url -match 'github\.com[:/](.+?)(\.git)?$') { $repo = "github.com/$($Matches[1])" }

# Video script: title cards (title, subtitle, seconds) and demo scenes (name).
$segments = @(
    @{ Title = 'Windows Tools'; Subtitle = 'Recursos de janela do Linux, no Windows'; Seconds = 2.4 }
    @{ Title = 'Sempre no topo'; Subtitle = 'Ctrl + Alt + T'; Seconds = 1.6 }
    @{ Scene = 'sempre-no-topo' }
    @{ Title = 'Transparência'; Subtitle = 'Ctrl + Alt + ↑ ↓   ou   Ctrl + Alt + roda do mouse'; Seconds = 1.6 }
    @{ Scene = 'transparencia' }
    @{ Title = 'Clicar através'; Subtitle = 'Ctrl + Alt + C'; Seconds = 1.6 }
    @{ Scene = 'clicar-atraves' }
    @{ Title = 'Mover e redimensionar'; Subtitle = 'Alt + arrastar (botão esquerdo move, direito redimensiona)'; Seconds = 1.8 }
    @{ Scene = 'arrastar' }
    @{ Title = 'Modo espelho'; Subtitle = 'para apps que recusam transparência'; Seconds = 1.8 }
    @{ Scene = 'modo-espelho' }
    @{ Title = 'Windows Tools'; Subtitle = "Grátis e de código aberto  ·  $repo"; Seconds = 3.0 }
)

function New-Card([string]$title, [string]$subtitle, [string]$path) {
    $bmp = New-Object System.Drawing.Bitmap $Width, $Height
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    try {
        $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $g.Clear([System.Drawing.Color]::FromArgb(30, 30, 30))
        $center = New-Object System.Drawing.StringFormat
        $center.Alignment = [System.Drawing.StringAlignment]::Center
        $center.LineAlignment = [System.Drawing.StringAlignment]::Center
        $unit = $Height / 600.0
        $titleFont = New-Object System.Drawing.Font 'Segoe UI Semibold', ([float](44 * $unit)), ([System.Drawing.FontStyle]::Regular), ([System.Drawing.GraphicsUnit]::Pixel)
        $subFont = New-Object System.Drawing.Font 'Segoe UI', ([float](22 * $unit)), ([System.Drawing.FontStyle]::Regular), ([System.Drawing.GraphicsUnit]::Pixel)
        $accent = [System.Drawing.Color]::FromArgb(76, 194, 255)
        $titleRect = New-Object System.Drawing.RectangleF 0, 0, $Width, ([float]($Height / 2 - 4 * $unit))
        $subRect = New-Object System.Drawing.RectangleF 0, ([float]($Height / 2 + 28 * $unit)), $Width, ([float](40 * $unit))
        $center.LineAlignment = [System.Drawing.StringAlignment]::Far
        $g.DrawString($title, $titleFont, [System.Drawing.Brushes]::White, $titleRect, $center)
        $center.LineAlignment = [System.Drawing.StringAlignment]::Center
        $g.DrawString($subtitle, $subFont, (New-Object System.Drawing.SolidBrush $accent), $subRect, $center)
        $pen = New-Object System.Drawing.Pen $accent, ([float](3 * $unit))
        $g.DrawLine($pen, [float]($Width / 2 - 40 * $unit), [float]($Height / 2 + 10 * $unit), [float]($Width / 2 + 40 * $unit), [float]($Height / 2 + 10 * $unit))
        $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    }
    finally { $g.Dispose(); $bmp.Dispose() }
}

$inputs = @()
$filters = @()
$labels = ''
$total = 0.0
$i = 0
foreach ($s in $segments) {
    $fit = "scale=${Width}:${Height}:force_original_aspect_ratio=decrease:flags=lanczos,pad=${Width}:${Height}:(ow-iw)/2:(oh-ih)/2:color=0x1E1E1E,fps=$fps,format=yuv420p,setsar=1"
    if ($s.Title) {
        $card = Join-Path $work ('card{0:D2}.png' -f $i)
        New-Card $s.Title $s.Subtitle $card
        $inputs += '-loop', '1', '-framerate', "$fps", '-t', "$($s.Seconds)", '-i', $card
        $seconds = $s.Seconds
    }
    else {
        $dir = Join-Path $frames $s.Scene
        if (Test-Path (Join-Path $dir '0001.png')) {
            $inputs += '-framerate', '12', '-i', (Join-Path $dir '%04d.png')
            $seconds = (Get-ChildItem $dir -Filter *.png).Count / 12.0
        }
        else {
            $gif = Join-Path $demos "$($s.Scene).gif"
            if (-not (Test-Path $gif)) { throw "No frames or GIF for '$($s.Scene)'. Run tools\record-demos.ps1 first." }
            Write-Warning "Raw frames for '$($s.Scene)' not found; using the GIF (lower quality)."
            $inputs += '-i', $gif
            $seconds = [double](ffprobe -v error -show_entries format=duration -of csv=p=0 $gif)
        }
        # Hold the last frame a little so the result can be seen before the next card.
        $fit += ',tpad=stop_mode=clone:stop_duration=0.7'
        $seconds += 0.7
    }
    $outAt = [Math]::Round($seconds - $fade, 2)
    $filters += "[${i}:v]$fit,fade=t=in:st=0:d=$fade,fade=t=out:st=${outAt}:d=$fade[v$i]"
    $labels += "[v$i]"
    $total += $seconds
    $i++
}
$graph = ($filters -join ';') + ";${labels}concat=n=${i}:v=1:a=0[out]"

ffmpeg -v error -y @inputs -filter_complex $graph -map '[out]' -c:v libx264 -preset slow -crf 20 -pix_fmt yuv420p -movflags +faststart -r $fps $out
if ($LASTEXITCODE -ne 0) { throw 'ffmpeg failed.' }
Remove-Item -Recurse -Force $work
'{0}  {1:N1} s  {2:N1} MB' -f $out, $total, ((Get-Item $out).Length / 1MB)
