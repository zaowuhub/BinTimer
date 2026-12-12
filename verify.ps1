# BinTimer release consistency check
# Verifies that version.json, dist/BinTimer.exe (the auto-update mirror) and
# src/AssemblyInfo.cs all describe the same build. Run locally before tagging,
# and in CI for every push / tag.
#
#   powershell -ExecutionPolicy Bypass -File verify.ps1
#   powershell -ExecutionPolicy Bypass -File verify.ps1 -Tag v1.6.0
#
# Exit code 0 = consistent, 1 = something drifted.

param(
    [string]$Tag = ""
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$problems = New-Object System.Collections.ArrayList

function Bad([string]$msg) {
    [void]$problems.Add($msg)
    Write-Output ("  x " + $msg)
}

function Ok([string]$msg) {
    Write-Output ("  ok " + $msg)
}

Write-Output "BinTimer verify"

# ---- 1. version.json ----
$manifestPath = Join-Path $root "version.json"
if (-not (Test-Path $manifestPath)) {
    Write-Output "  x version.json missing"
    exit 1
}

$raw = [IO.File]::ReadAllText($manifestPath, [Text.Encoding]::UTF8)
try { $m = $raw | ConvertFrom-Json } catch { Write-Output ("  x version.json is not valid JSON: " + $_.Exception.Message); exit 1 }

$ver = [string]$m.version
if ($ver -notmatch '^\d+\.\d+(\.\d+)?$') {
    Write-Output ("  x version.json version is odd: '" + $ver + "'")
    exit 1
}
$parts = $ver.Split('.')
while ($parts.Count -lt 3) { $parts += "0" }
$ver4 = (($parts | Select-Object -First 3) -join '.') + ".0"

Write-Output ("  .. version.json = " + $ver + " (assembly " + $ver4 + ", size " + $m.size + ")")

# ---- 2. optional tag check ----
if ($Tag -ne "") {
    $tagVer = $Tag -replace '^v', ''
    if ($tagVer -ne $ver) {
        Bad ("tag '" + $Tag + "' does not match version.json '" + $ver + "'")
    } else {
        Ok ("tag matches version.json (" + $Tag + ")")
    }
}

# ---- 3. dist mirror must match the manifest ----
$exe = Join-Path $root "dist\BinTimer.exe"
$bin = Join-Path $root "dist\BinTimer.bin"

if (-not (Test-Path $exe)) {
    Bad "dist/BinTimer.exe missing"
} else {
    $size = (Get-Item $exe).Length
    $sha = (Get-FileHash $exe -Algorithm SHA256).Hash.ToLower()

    if ([long]$m.size -ne $size) {
        Bad ("dist/BinTimer.exe size " + $size + " != manifest " + $m.size)
    } else {
        Ok "size matches manifest"
    }

    if (([string]$m.sha256).ToLower() -ne $sha) {
        Bad ("dist/BinTimer.exe sha256 " + $sha + " != manifest " + $m.sha256)
    } else {
        Ok "sha256 matches manifest"
    }

    $fv = (Get-Item $exe).VersionInfo.FileVersion
    if ($fv -ne $ver4) {
        Bad ("dist/BinTimer.exe FileVersion " + $fv + " != " + $ver4)
    } else {
        Ok ("FileVersion " + $fv)
    }

    if (-not (Test-Path $bin)) {
        Bad "dist/BinTimer.bin missing (jsDelivr mirror)"
    } else {
        $shaBin = (Get-FileHash $bin -Algorithm SHA256).Hash.ToLower()
        if ($shaBin -ne $sha) { Bad "dist/BinTimer.bin differs from dist/BinTimer.exe" } else { Ok "dist/BinTimer.bin identical" }
    }
}

# ---- 4. source assembly info ----
$aiPath = Join-Path $root "src\AssemblyInfo.cs"
if (-not (Test-Path $aiPath)) {
    Bad "src/AssemblyInfo.cs missing"
} else {
    $ai = [IO.File]::ReadAllText($aiPath, [Text.Encoding]::UTF8)
    if ($ai -notmatch ('AssemblyVersion\("' + [Text.RegularExpressions.Regex]::Escape($ver4) + '"\)')) {
        Bad ("src/AssemblyInfo.cs AssemblyVersion is not " + $ver4)
    } elseif ($ai -notmatch ('AssemblyFileVersion\("' + [Text.RegularExpressions.Regex]::Escape($ver4) + '"\)')) {
        Bad ("src/AssemblyInfo.cs AssemblyFileVersion is not " + $ver4)
    } else {
        Ok ("AssemblyInfo " + $ver4)
    }
}

# ---- 5. manifest download URLs should point at this version ----
$urls = @($m.urls)
if ($urls.Count -eq 0) {
    Bad "version.json has no urls"
} else {
    $stale = @()
    foreach ($u in $urls) {
        if ($u -match '/BinTimer@v(\d[\d\.]*)/' -and $Matches[1] -ne $ver) { $stale += $u }
        if ($u -match '/(?:v|tag/)(\d[\d\.]*)/dist/' -and $Matches[1] -ne $ver) { $stale += $u }
    }
    if ($stale.Count -gt 0) {
        Bad ("download urls still point at another version: " + ($stale -join ", "))
    } else {
        Ok ("download urls pinned to v" + $ver)
    }
}

# ---- 6. Lang keys: defined == used ----
$langPath = Join-Path $root "src\Lang.cs"
$srcFiles = Get-ChildItem -Path (Join-Path $root "src") -Filter "*.cs" -Recurse
$defined = @()
if (Test-Path $langPath) {
    $langText = [IO.File]::ReadAllText($langPath, [Text.Encoding]::UTF8)
    foreach ($m0 in [Text.RegularExpressions.Regex]::Matches($langText, 'm\["([A-Za-z0-9_]+)"\]\s*=')) {
        $defined += $m0.Groups[1].Value
    }
}

$usedCodes = ""
foreach ($f in $srcFiles) {
    if ($f.Name -eq "Lang.cs") { continue }
    $usedCodes += [IO.File]::ReadAllText($f.FullName, [Text.Encoding]::UTF8) + "`n"
}

$unused = @()
foreach ($k in $defined) {
    if ($usedCodes.IndexOf('"' + $k + '"', [StringComparison]::Ordinal) -lt 0) { $unused += $k }
}
if ($unused.Count -gt 0) {
    Bad ("lang keys defined but never used: " + ($unused -join ", "))
} else {
    Ok ("lang keys used (" + $defined.Count + ")")
}

# Lang.T("x") / Lang.F("x", ...) with a literal that has no definition
$missing = @()
foreach ($m0 in [Text.RegularExpressions.Regex]::Matches($usedCodes, 'Lang\.(?:T|F)\(\s*"([A-Za-z0-9_]+)"')) {
    $k = $m0.Groups[1].Value
    if ($defined -notcontains $k) { $missing += $k }
}
$missing = $missing | Select-Object -Unique
if ($missing.Count -gt 0) {
    Bad ("lang keys referenced but not defined: " + ($missing -join ", "))
} else {
    Ok "no dangling lang key"
}

Write-Output ""
if ($problems.Count -gt 0) {
    Write-Output ("verify FAILED (" + $problems.Count + " problem(s))")
    exit 1
}

Write-Output "verify OK"
exit 0
