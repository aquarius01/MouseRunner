<#
.SYNOPSIS
    Kompiluje MouseRunner przy użyciu .NET SDK (wersja 8 lub nowsza).

.DESCRIPTION
    Tryby wyjściowe:
      framework     - mały plik .exe (~160 KB), wymaga zainstalowanego .NET 8 Desktop Runtime
      selfcontained - jeden plik .exe z wbudowanym .NET (~70 MB), działa na każdym Windows 10/11 x64
      both          - oba powyższe (domyślnie)

.PARAMETER Mode
    framework | selfcontained | both

.PARAMETER Configuration
    Release (domyślnie) lub Debug

.PARAMETER Runtime
    Docelowa platforma: win-x64 (domyślnie), win-arm64 lub win-x86

.PARAMETER InstallSdk
    Jeśli brak .NET 8 SDK, zainstaluj je przez winget.

.EXAMPLE
    .\build-dotnet.ps1
.EXAMPLE
    .\build-dotnet.ps1 -Mode selfcontained -Runtime win-arm64
.EXAMPLE
    .\build-dotnet.ps1 -InstallSdk
#>
[CmdletBinding()]
param(
    [ValidateSet('framework', 'selfcontained', 'both')]
    [string]$Mode = 'both',

    [ValidateSet('Release', 'Debug')]
    [string]$Configuration = 'Release',

    [ValidateSet('win-x64', 'win-arm64', 'win-x86')]
    [string]$Runtime = 'win-x64',

    [switch]$InstallSdk
)

$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
Set-Location $PSScriptRoot

$SdkPage = 'https://dotnet.microsoft.com/download/dotnet/8.0'

function Get-Sdk8OrNewer {
    $dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
    if (-not $dotnet) { return $null }
    $sdks = & dotnet --list-sdks 2>$null
    foreach ($line in $sdks) {
        if ($line -match '^(\d+)\.(\d+)\.(\d+)') {
            if ([int]$Matches[1] -ge 8) { return $Matches[0] }
        }
    }
    return $null
}

# --- 1. Sprawdzenie SDK ---
$sdk = Get-Sdk8OrNewer
if (-not $sdk -and $InstallSdk) {
    Write-Host 'Instaluję .NET 8 SDK przez winget...' -ForegroundColor Yellow
    winget install --id Microsoft.DotNet.SDK.8 --exact --source winget --accept-package-agreements --accept-source-agreements
    $env:Path = [Environment]::GetEnvironmentVariable('Path', 'Machine') + ';' + [Environment]::GetEnvironmentVariable('Path', 'User')
    $sdk = Get-Sdk8OrNewer
}
if (-not $sdk) {
    Write-Host ''
    Write-Host 'Nie znaleziono .NET SDK w wersji 8 lub nowszej.' -ForegroundColor Red
    Write-Host 'Zainstaluj je jednym ze sposobów:'
    Write-Host "  1) Strona pobierania: $SdkPage  (sekcja SDK, Windows x64 Installer)"
    Write-Host '  2) winget install Microsoft.DotNet.SDK.8'
    Write-Host '  3) Uruchom ten skrypt z przełącznikiem -InstallSdk'
    Write-Host 'Szczegóły w pliku BUILD.md.'
    exit 1
}
Write-Host "Używam .NET SDK $sdk" -ForegroundColor Cyan

# --- 2. Kompilacja ---
$project = Join-Path $PSScriptRoot 'MouseRunner.csproj'
$results = @()

if ($Mode -in 'framework', 'both') {
    $out = Join-Path $PSScriptRoot "publish\$Runtime-framework"
    Write-Host "`n[framework] -> $out" -ForegroundColor Cyan
    dotnet publish $project -c $Configuration -r $Runtime --self-contained false `
        -p:PublishSingleFile=false -o $out
    if ($LASTEXITCODE -ne 0) { throw 'Kompilacja (framework) nie powiodła się.' }
    $results += Get-Item (Join-Path $out 'MouseRunner.exe')
}

if ($Mode -in 'selfcontained', 'both') {
    $out = Join-Path $PSScriptRoot "publish\$Runtime-selfcontained"
    Write-Host "`n[selfcontained] -> $out" -ForegroundColor Cyan
    dotnet publish $project -c $Configuration -r $Runtime --self-contained true `
        -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true -p:DebugType=none -o $out
    if ($LASTEXITCODE -ne 0) { throw 'Kompilacja (selfcontained) nie powiodła się.' }
    $results += Get-Item (Join-Path $out 'MouseRunner.exe')
}

# --- 3. Podsumowanie ---
Write-Host "`nGotowe:" -ForegroundColor Green
foreach ($f in $results) {
    '{0,10:N0} KB  {1}' -f ($f.Length / 1KB), $f.FullName | Write-Host
}
