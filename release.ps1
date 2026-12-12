# BinTimer 发版脚本
# 用法：
#   powershell -ExecutionPolicy Bypass -File release.ps1 -Version 1.4.0 -Notes "本次更新：..."
# 做四件事：改版本号 → 编译 → 生成 dist 与 zip → 重写 version.json（含 SHA256）
param(
    [Parameter(Mandatory = $true)][string]$Version,   # 形如 1.4.0
    [string]$Notes = "",                               # 更新说明（不推荐命令行直接传中文，PS5.1 可能乱码）
    [string]$NotesFile = ""                            # 更新说明的 UTF-8 文本文件，优先于 -Notes
)

# 优先从 UTF-8 文件读取更新说明，绕开 PowerShell 5.1 命令行参数按 ANSI 解码导致的中文乱码。
if ($NotesFile -ne "" -and (Test-Path $NotesFile)) {
    $Notes = [IO.File]::ReadAllText($NotesFile, [Text.Encoding]::UTF8).Trim()
}

$ErrorActionPreference = "Stop"

$root = $PSScriptRoot
if (-not $Version.Trim()) { throw "需要 -Version 参数，例如 1.4.0" }
if ($Version -notmatch '^\d+\.\d+(\.\d+)?$') { throw "版本号格式应为 1.4 或 1.4.0" }
$parts = $Version.Split('.')
while ($parts.Count -lt 3) { $parts += "0" }
$ver4 = ($parts -join '.') + ".0"

# 1. 版本号写进 AssemblyInfo
$aiPath = Join-Path $root "src\AssemblyInfo.cs"
$ai = [IO.File]::ReadAllText($aiPath, [Text.Encoding]::UTF8)
$ai = [Text.RegularExpressions.Regex]::Replace($ai, 'AssemblyVersion\("[^"]+"\)', 'AssemblyVersion("' + $ver4 + '")')
$ai = [Text.RegularExpressions.Regex]::Replace($ai, 'AssemblyFileVersion\("[^"]+"\)', 'AssemblyFileVersion("' + $ver4 + '")')
[IO.File]::WriteAllText($aiPath, $ai, (New-Object Text.UTF8Encoding($false)))
Write-Output ("version -> " + $ver4)

# 2. 编译
& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root "build.ps1")
if ($LASTEXITCODE -ne 0) { throw "build failed" }

$exe = Join-Path $root "BinTimer.exe"
$cfg = $exe + ".config"

# 3. dist：单文件（给 jsDelivr 镜像用）+ 便携目录 + zip
$dist = Join-Path $root "dist"
$portable = Join-Path $dist "BinTimer"
New-Item -ItemType Directory -Path $dist, $portable -Force | Out-Null

Copy-Item $exe (Join-Path $dist "BinTimer.exe") -Force
# jsDelivr 拒绝分发 .exe，同一份文件再放一个 .bin 作为更新镜像
Copy-Item $exe (Join-Path $dist "BinTimer.bin") -Force
Copy-Item $exe (Join-Path $portable "BinTimer.exe") -Force
Copy-Item $cfg (Join-Path $portable "BinTimer.exe.config") -Force
# 便携目录里保留用户熟悉的中文名，源文件按仓库结构放
$extra = @(
    @{ Src = "assets\logo.png";              Dst = "LOGO.png" },
    @{ Src = "assets\screenshot-settings.png"; Dst = "界面预览.png" },
    @{ Src = "assets\screenshot-history.png";  Dst = "清理记录预览.png" }
)
foreach ($e in $extra) {
    $s = Join-Path $root $e.Src
    if (Test-Path $s) { Copy-Item $s (Join-Path $portable $e.Dst) -Force }
}

# 使用说明里的图片是相对 assets/ 的路径，打包时改回同目录文件名
$doc = Join-Path $root "docs\使用说明.md"
if (Test-Path $doc) {
    $md = [IO.File]::ReadAllText($doc, [Text.Encoding]::UTF8)
    $md = $md.Replace("../assets/screenshot-settings.png", "界面预览.png")
    $md = $md.Replace("../assets/screenshot-history.png", "清理记录预览.png")
    $md = $md.Replace("../assets/logo.png", "LOGO.png")
    [IO.File]::WriteAllText((Join-Path $portable "使用说明.md"), $md, (New-Object Text.UTF8Encoding($false)))
}

$zip = Join-Path $dist ("BinTimer_v" + $ver4 + ".zip")
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path (Join-Path $portable "*") -DestinationPath $zip -CompressionLevel Optimal -Force

# 4. version.json：程序靠它判断"有没有新版"
$sha = (Get-FileHash $exe -Algorithm SHA256).Hash.ToLower()
$size = (Get-Item $exe).Length
$tag = "v" + $Version.Trim()

$manifest = [ordered]@{
    version = $Version.Trim()
    date    = (Get-Date).ToString("yyyy-MM-dd")
    size    = $size
    sha256  = $sha
    notes   = $Notes
    urls    = @(
        ("https://cdn.jsdelivr.net/gh/zaowuhub/BinTimer@" + $tag + "/dist/BinTimer.bin"),
        ("https://fastly.jsdelivr.net/gh/zaowuhub/BinTimer@" + $tag + "/dist/BinTimer.bin"),
        ("https://raw.githubusercontent.com/zaowuhub/BinTimer/" + $tag + "/dist/BinTimer.bin"),
        "https://zaowuhub.com/bintimer/BinTimer.exe"
    )
}
$json = $manifest | ConvertTo-Json -Depth 5
[IO.File]::WriteAllText((Join-Path $root "version.json"), $json, (New-Object Text.UTF8Encoding($false)))

# 5. README 里指向具体版本的下载链接跟着滚动，避免下一页变成死链
foreach ($r in (Get-ChildItem -Path $root -Filter "README*.md")) {
    $t = [IO.File]::ReadAllText($r.FullName, [Text.Encoding]::UTF8)
    $n = [Text.RegularExpressions.Regex]::Replace($t, 'BinTimer_v\d+\.\d+\.\d+\.\d+\.zip', ('BinTimer_v' + $ver4 + '.zip'))
    $n = [Text.RegularExpressions.Regex]::Replace($n, 'releases/download/v[\d\.]+/', ('releases/download/' + $tag + '/'))
    $n = [Text.RegularExpressions.Regex]::Replace($n, 'BinTimer@v[\d\.]+/', ('BinTimer@' + $tag + '/'))
    $n = [Text.RegularExpressions.Regex]::Replace($n, 'BinTimer/v\d+\.\d+(\.\d+)?/dist', ('BinTimer/' + $tag + '/dist'))
    if ($n -ne $t) {
        [IO.File]::WriteAllText($r.FullName, $n, (New-Object Text.UTF8Encoding($false)))
        Write-Output ("readme -> " + $r.Name)
    }
}

# 6. 自检：清单、dist 镜像、AssemblyInfo、tag 必须对得上
Write-Output ""
Write-Output "=== verify ==="
& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root "verify.ps1") -Tag $tag
if ($LASTEXITCODE -ne 0) { throw "verify.ps1 failed - do not publish this build" }

Write-Output ""
Write-Output "=== 发版产物 ==="
Write-Output ("exe   : " + $exe + "  (" + [Math]::Round($size / 1KB, 1) + " KB)")
Write-Output ("sha256: " + $sha)
Write-Output ("zip   : " + $zip)
Write-Output ("manifest: " + (Join-Path $root "version.json"))
Write-Output ""
Write-Output "接下来（Git 已装好，代理已配好）："
Write-Output ('  cd "' + $root + '"')
Write-Output ('  git add -A; git commit -m "release: v' + $Version.Trim() + '"')
Write-Output  '  git push'
Write-Output  ('  git tag -f ' + $tag + '; git push -f origin ' + $tag)
Write-Output  ("  # 再去 GitHub 的 Releases 页面用 zip 发一个 Release（标题 v" + $Version.Trim() + "）")
Write-Output  '  # 让 jsDelivr 立刻刷新清单缓存：'
Write-Output  '  #   https://purge.jsdelivr.net/gh/zaowuhub/BinTimer@main/version.json'
