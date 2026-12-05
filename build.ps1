# Gera dist\WindowsTools.exe (arquivo único; requer o .NET 10 Desktop Runtime).
# Use -SelfContained para um exe que roda em qualquer Windows x64 sem instalar nada (arquivo bem maior).
param([switch]$SelfContained)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'src\WindowsTools\WindowsTools.csproj'
$out = Join-Path $PSScriptRoot 'dist'

$publishArgs = @(
    'publish', $project,
    '-c', 'Release',
    '-r', 'win-x64',
    '-o', $out,
    '-p:PublishSingleFile=true',
    '-p:DebugType=none',
    $(if ($SelfContained) { '--self-contained' } else { '--no-self-contained' })
)
if ($SelfContained) { $publishArgs += '-p:EnableCompressionInSingleFile=true' }

dotnet @publishArgs
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host "`nPronto: $out\WindowsTools.exe" -ForegroundColor Green
