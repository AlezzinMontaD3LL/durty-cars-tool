<#
.SYNOPSIS
    Compila, prueba, publica y empaqueta Durty Cars Tool.

.DESCRIPTION
    Genera un ejecutable autocontenido de archivo único para Windows x64 en
    'dist\Durty Cars Tool\DurtyCarsTool.exe' y, por defecto, un ZIP listo para
    distribuir en 'dist\DurtyCarsTool-v<versión>-win-x64.zip'.

.EXAMPLE
    .\build.ps1

.EXAMPLE
    .\build.ps1 -FrameworkDependent -SkipTests
#>
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',

    [string]$Runtime = 'win-x64',

    [string]$OutputDirectory = '',

    [switch]$FrameworkDependent,

    [switch]$SkipTests,

    [switch]$NoZip
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    $OutputDirectory = Join-Path $root 'dist'
}
$solution = Join-Path $root 'DurtyCarsTool.sln'
$appProject = Join-Path $root 'src\DurtyCarsTool.App\DurtyCarsTool.App.csproj'
$testProject = Join-Path $root 'tests\DurtyCarsTool.Tests\DurtyCarsTool.Tests.csproj'

[xml]$projectXml = Get-Content -LiteralPath $appProject -Raw
$version = @($projectXml.Project.PropertyGroup | ForEach-Object { $_.Version } | Where-Object { $_ }) |
    Select-Object -First 1
if ([string]::IsNullOrWhiteSpace($version)) {
    $version = '1.0.0'
}

$publishDir = Join-Path $OutputDirectory 'Durty Cars Tool'
$zipPath = Join-Path $OutputDirectory ("DurtyCarsTool-v{0}-{1}.zip" -f $version, $Runtime)

function Invoke-Step {
    param(
        [Parameter(Mandatory)][string]$Title,
        [Parameter(Mandatory)][string]$Command,
        [Parameter(Mandatory)][string[]]$Arguments
    )

    Write-Host ""
    Write-Host "==> $Title" -ForegroundColor Cyan
    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "Falló el paso '$Title' (código $LASTEXITCODE)."
    }
}

Invoke-Step -Title "Compilando solución ($Configuration)..." -Command 'dotnet' -Arguments @(
    'build', $solution, '-c', $Configuration, '--nologo', '-v', 'minimal'
)

if (-not $SkipTests) {
    Invoke-Step -Title 'Ejecutando pruebas...' -Command 'dotnet' -Arguments @(
        'run', '--project', $testProject, '-c', $Configuration, '--no-build', '--nologo'
    )
}

Write-Host ""
Write-Host "==> Publicando Durty Cars Tool $version ($Runtime)..." -ForegroundColor Cyan

if (Test-Path -LiteralPath $publishDir) {
    Remove-Item -LiteralPath $publishDir -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $publishDir | Out-Null

$selfContained = if ($FrameworkDependent) { 'false' } else { 'true' }
$publishArguments = @(
    'publish', $appProject,
    '-c', $Configuration,
    '-r', $Runtime,
    '--nologo',
    '-v', 'minimal',
    "--self-contained=$selfContained",
    '-p:PublishSingleFile=true',
    '-p:IncludeNativeLibrariesForSelfExtract=true',
    '-p:EnableCompressionInSingleFile=true',
    '-p:DebugType=None',
    '-p:DebugSymbols=false',
    '-o', $publishDir
)

& dotnet @publishArguments
if ($LASTEXITCODE -ne 0) {
    throw "Falló la publicación (código $LASTEXITCODE)."
}

$exePath = Join-Path $publishDir 'DurtyCarsTool.exe'
if (-not (Test-Path -LiteralPath $exePath)) {
    throw "No se encontró el ejecutable publicado en '$exePath'."
}

if (-not $NoZip) {
    Write-Host ""
    Write-Host '==> Creando ZIP de distribución...' -ForegroundColor Cyan
    if (Test-Path -LiteralPath $zipPath) {
        Remove-Item -LiteralPath $zipPath -Force
    }
    Compress-Archive -Path $publishDir -DestinationPath $zipPath -CompressionLevel Optimal
}

Write-Host ""
Write-Host 'Listo.' -ForegroundColor Green
Write-Host "  Ejecutable: $exePath"
if (-not $NoZip) {
    Write-Host "  ZIP:        $zipPath"
}
