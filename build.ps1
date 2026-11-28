# Builds MouseRunner.exe without .NET SDK, using csc.exe from .NET Framework 4.8 (built into Windows).
# (With .NET SDK installed you can use: dotnet publish -c Release)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$out = Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Force $out | Out-Null
$exe = Join-Path $out 'MouseRunner.exe'
$src = 'Program.cs','Native.cs','IconFactory.cs','TrayContext.cs'
$refs = '/r:System.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll'

if (-not (Test-Path 'app.ico')) {
    # First pass: compile without icon, let the program generate app.ico
    & $csc /nologo /target:winexe /optimize+ /codepage:65001 "/out:$exe" $refs $src
    if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
    $ico = Join-Path $PSScriptRoot 'app.ico'
    Start-Process $exe -ArgumentList '--export-icon', ('"' + $ico + '"') -Wait
}

& $csc /nologo /target:winexe /optimize+ /codepage:65001 /win32icon:app.ico "/out:$exe" $refs $src
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
Write-Host "Done: $exe"
