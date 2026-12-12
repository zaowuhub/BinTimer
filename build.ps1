# Build script for BinTimer (C# .NET Framework 4.x, compiled with the in-box csc.exe).
# Usage: powershell -ExecutionPolicy Bypass -File build.ps1
$ErrorActionPreference = "Stop"

$root = $PSScriptRoot
$src  = Join-Path $root "src"
$out  = Join-Path $root "BinTimer.exe"
$build = Join-Path $root "build"

$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe"
}
if (-not (Test-Path $csc)) { throw "csc.exe not found (need .NET Framework 4.x)" }

& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root "make-icons.ps1") -OutDir $build
if ($LASTEXITCODE -ne 0) { throw "icon generation failed" }

$sources = Get-ChildItem (Join-Path $src "*.cs") | ForEach-Object { '"' + $_.FullName + '"' }

$cscArgs = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/codepage:65001",
    "/platform:anycpu",
    "/out:`"$out`"",
    "/win32icon:`"$build\app.ico`"",
    "/win32manifest:`"$src\app.manifest`"",
    "/resource:`"$build\icon_normal.ico`",BinTimer.IconNormal",
    "/resource:`"$build\icon_alert.ico`",BinTimer.IconAlert",
    "/reference:System.dll",
    "/reference:System.Drawing.dll",
    "/reference:System.Windows.Forms.dll",
    "/reference:System.Core.dll",
    "/reference:System.IO.Compression.dll",
    "/reference:System.IO.Compression.FileSystem.dll"
) + $sources

Write-Output "compiling..."
$cmd = "& `"$csc`" " + ($cscArgs -join " ")
$output = Invoke-Expression $cmd 2>&1
$output | Where-Object { $_ -ne "" } | ForEach-Object { Write-Output $_ }
if ($LASTEXITCODE -ne 0) { throw "compile failed" }

Copy-Item (Join-Path $src "app.config") ($out + ".config") -Force
if (-not (Test-Path $out)) { throw "exe not produced" }

$len = (Get-Item $out).Length
Write-Output ("OK: " + $out + "  (" + [Math]::Round($len / 1KB, 1) + " KB)")
