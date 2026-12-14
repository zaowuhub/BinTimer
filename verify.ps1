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

# ---- 5.5 release notes (single + per language) ----
if (([string]$m.notes).Trim().Length -eq 0) {
    Bad "version.json notes is empty (old clients only read this field)"
} else {
    Ok "notes present"
}

$langCodes = @("zh", "en", "ja", "ko", "pt", "es", "fr", "it", "ru")
if ($null -ne $m.notes_i18n) {
    $i18nKeys = @($m.notes_i18n.PSObject.Properties | ForEach-Object { $_.Name })
    $unknown = @($i18nKeys | Where-Object { $langCodes -notcontains $_ })
    if ($unknown.Count -gt 0) { Bad ("notes_i18n has unknown language(s): " + ($unknown -join ", ")) }

    foreach ($need in @("zh", "en")) {
        if ($i18nKeys -notcontains $need) { Bad ("notes_i18n missing '" + $need + "'") }
    }

    $blank = @($m.notes_i18n.PSObject.Properties | Where-Object { ([string]$_.Value).Trim().Length -eq 0 } | ForEach-Object { $_.Name })
    if ($blank.Count -gt 0) { Bad ("notes_i18n has empty translation(s): " + ($blank -join ", ")) }

    if ($unknown.Count -eq 0 -and $blank.Count -eq 0) {
        Ok ("notes_i18n: " + ($i18nKeys -join ", "))
    }
}

# ---- 5.6 release-notes source dir must match the manifest version ----
# notes_i18n is generated from release-notes/<version>/zh.txt ... ru.txt;
# a missing dir means the manifest was hand-written and the source notes drifted.
if ($null -ne $m.notes_i18n) {
    $notesDir = Join-Path $root ("release-notes\" + $ver)
    $notesProblems = @()
    if (-not (Test-Path $notesDir)) {
        $notesProblems += ("release-notes/" + $ver + " source dir missing")
    } else {
        foreach ($need in @("zh", "en")) {
            $np = Join-Path $notesDir ($need + ".txt")
            if (-not (Test-Path $np)) { $notesProblems += ("release-notes/" + $ver + "/" + $need + ".txt missing") }
        }
    }
    if ($notesProblems.Count -gt 0) {
        foreach ($np in $notesProblems) { Bad $np }
    } else {
        Ok ("release-notes/" + $ver + " source notes present")
    }
}

# ---- 7. README language bar: 9 files, each links the other 8, targets must exist ----
# One typo in a filename means a dead "didn't switch language" link on GitHub,
# and eyeballing nine files is exactly how that slips through.
$readmeFiles = @("README.md", "README.en.md", "README.ja.md", "README.ko.md", "README.pt.md",
                 "README.es.md", "README.fr.md", "README.it.md", "README.ru.md")
$readmeProblems = @()
foreach ($name in $readmeFiles) {
    $p = Join-Path $root $name
    if (-not (Test-Path $p)) { $readmeProblems += ("missing file " + $name); continue }

    $text = [IO.File]::ReadAllText($p, [Text.Encoding]::UTF8)
    $bar = @($text -split "`r?`n" | Where-Object { $_ -match 'href="README' } | Select-Object -First 1)
    if ($bar.Count -eq 0 -or [string]::IsNullOrWhiteSpace($bar[0])) {
        $readmeProblems += ($name + ": no language bar line")
        continue
    }

    $targets = @([Text.RegularExpressions.Regex]::Matches($bar[0], 'href="(README[^"]*\.md)"') |
        ForEach-Object { $_.Groups[1].Value })
    $expected = @($readmeFiles | Where-Object { $_ -ne $name })

    foreach ($t in $targets) {
        if (-not (Test-Path (Join-Path $root $t))) { $readmeProblems += ($name + " -> " + $t + " (file missing)") }
    }
    $dupes = @($targets | Group-Object | Where-Object { $_.Count -gt 1 } | ForEach-Object { $_.Name })
    if ($dupes.Count -gt 0) { $readmeProblems += ($name + ": duplicate link(s) " + ($dupes -join ", ")) }

    $missingLinks = @($expected | Where-Object { $targets -notcontains $_ })
    if ($missingLinks.Count -gt 0) { $readmeProblems += ($name + ": missing link(s) " + ($missingLinks -join ", ")) }

    $extra = @($targets | Where-Object { $expected -notcontains $_ })
    if ($extra.Count -gt 0) { $readmeProblems += ($name + ": unexpected link(s) " + ($extra -join ", ")) }
}
if ($readmeProblems.Count -gt 0) {
    foreach ($rp in $readmeProblems) { Bad $rp }
} else {
    Ok ("readme language bar (" + $readmeFiles.Count + " files, 8 links each)")
}

# ---- 8. README repo tree must match src/ (it silently drifted before) ----
$readmeText = [IO.File]::ReadAllText((Join-Path $root "README.md"), [Text.Encoding]::UTF8)
$blocks = [regex]::Matches($readmeText, '(?s)```[a-z]*\s*\r?\n(.*?)```')
$tree = $null
foreach ($b in $blocks) {
    $body = $b.Groups[1].Value
    # U+251C is the box-drawing "branch" char; compare by code point so this
    # file stays pure ASCII (PS 5.1 reads BOM-less scripts as ANSI).
    if ($body.Contains([string][char]0x251C) -and $body -match 'src/') { $tree = $body; break }
}
if ($null -eq $tree) {
    Bad "README.md has no fenced repo tree"
} else {
    $listed = @([regex]::Matches($tree, '([A-Za-z]+\.cs)') | ForEach-Object { $_.Groups[1].Value } | Select-Object -Unique)
    $actual = @(Get-ChildItem -Path (Join-Path $root "src") -Filter "*.cs" | ForEach-Object { $_.Name })
    $notListed = @($actual | Where-Object { $listed -notcontains $_ })
    $ghost = @($listed | Where-Object { $actual -notcontains $_ -and $_ -ne "LogoGen.cs" })
    if ($notListed.Count -gt 0) {
        Bad ("README tree missing src file(s): " + ($notListed -join ", "))
    } elseif ($ghost.Count -gt 0) {
        Bad ("README tree lists src file(s) that do not exist: " + ($ghost -join ", "))
    } else {
        Ok ("README tree covers all " + $actual.Count + " src files")
    }
}

# ---- 9. every config key Config.Save writes must be readable by Config.Load ----
# Real bug this catches: Save() wrote "SystemMode=" while Load() only knew
# "system_mode", so the SYSTEM-clean switch was silently lost on every restart.
$csText = [IO.File]::ReadAllText((Join-Path $root "src\Config.cs"), [Text.Encoding]::UTF8)
$savedKeys = @([regex]::Matches($csText, 'AppendLine\("([A-Za-z_]+)=') | ForEach-Object { $_.Groups[1].Value.ToLowerInvariant() } | Sort-Object -Unique)
$parsedKeys = @([regex]::Matches($csText, 'case "([a-z_]+)":') | ForEach-Object { $_.Groups[1].Value })
$orphanKeys = @($savedKeys | Where-Object { $parsedKeys -notcontains $_ })
if ($orphanKeys.Count -gt 0) {
    Bad ("config keys written but never read back: " + ($orphanKeys -join ", "))
} else {
    Ok ("config keys round-trip (" + $savedKeys.Count + ")")
}

Write-Output ""
if ($problems.Count -gt 0) {
    Write-Output ("verify FAILED (" + $problems.Count + " problem(s))")
    exit 1
}

Write-Output "verify OK"
exit 0
