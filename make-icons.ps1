# 生成 LOGO 与多尺寸图标（绘制逻辑在 tools\LogoGen.cs，避免两份美术代码）。
# Usage: powershell -ExecutionPolicy Bypass -File make-icons.ps1
param(
    [string]$OutDir = (Join-Path $PSScriptRoot "build")
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path $OutDir)) { New-Item -ItemType Directory -Force -Path $OutDir | Out-Null }

$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe"
}
if (-not (Test-Path $csc)) { throw "csc.exe not found (need .NET Framework 4.x)" }

$src = Join-Path $PSScriptRoot "tools\LogoGen.cs"
$exe = Join-Path $OutDir "logogen.exe"

& $csc /nologo "/out:$exe" /r:System.dll /r:System.Drawing.dll $src
if ($LASTEXITCODE -ne 0) { throw "LogoGen compile failed" }

& $exe $OutDir
if ($LASTEXITCODE -ne 0) { throw "LogoGen run failed" }

Write-Output ("icons written to " + $OutDir)
