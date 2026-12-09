# Gera dist\WindowsTools.exe (arquivo único; requer o .NET 10 Desktop Runtime).
# Use -SelfContained para um exe que roda em qualquer Windows x64 sem instalar nada (arquivo bem maior).
# Use -Release para gerar os dois arquivos do GitHub Release em dist\release\ (não toca em dist\WindowsTools.exe):
#   WindowsTools.exe       self-contained (recomendado)
#   WindowsTools-leve.exe  requer o .NET 10 Desktop Runtime
param([switch]$SelfContained, [switch]$Release)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'src\WindowsTools\WindowsTools.csproj'
$dist = Join-Path $PSScriptRoot 'dist'

function Publish-App([bool]$selfContained, [string]$out) {
    $publishArgs = @(
        'publish', $project,
        '-c', 'Release',
        '-r', 'win-x64',
        '-o', $out,
        '-p:PublishSingleFile=true',
        '-p:DebugType=none',
        $(if ($selfContained) { '--self-contained' } else { '--no-self-contained' })
    )
    if ($selfContained) { $publishArgs += '-p:EnableCompressionInSingleFile=true' }
    dotnet @publishArgs
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

if (-not $Release) {
    Publish-App $SelfContained $dist
    Write-Host "`nPronto: $dist\WindowsTools.exe" -ForegroundColor Green
    exit 0
}

$releaseDir = Join-Path $dist 'release'
$staging = Join-Path $releaseDir 'staging'
if (Test-Path $releaseDir) { Remove-Item -Recurse -Force $releaseDir }

Publish-App $true (Join-Path $staging 'full')
Publish-App $false (Join-Path $staging 'lite')
Copy-Item (Join-Path $staging 'full\WindowsTools.exe') (Join-Path $releaseDir 'WindowsTools.exe')
Copy-Item (Join-Path $staging 'lite\WindowsTools.exe') (Join-Path $releaseDir 'WindowsTools-leve.exe')
Remove-Item -Recurse -Force $staging

Write-Host ''
Get-ChildItem $releaseDir -Filter *.exe | ForEach-Object {
    Write-Host ('Pronto: {0,-24} {1,8:N1} MB' -f $_.Name, ($_.Length / 1MB)) -ForegroundColor Green
}
