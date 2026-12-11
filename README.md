<div align="center">
  <img src="assets/logo.png" width="86" alt="BinTimer 图标" />

  <h1>BinTimer</h1>

  <b>回收站到点就清，安安静静待在托盘里。</b><br />
  Auto-empty the Recycle Bin on schedule, quietly living in the system tray.

  <p>
    <a href="../../releases/latest"><img src="https://img.shields.io/badge/Download-Windows-000000?style=for-the-badge&logo=windows&logoColor=white" alt="Download for Windows" /></a>
    <a href="docs/使用说明.md"><img src="https://img.shields.io/badge/Docs-%E4%BD%BF%E7%94%A8%E8%AF%B4%E6%98%8E-1E90FF?style=for-the-badge" alt="使用文档" /></a>
    <a href="https://zaowuhub.com"><img src="https://img.shields.io/badge/Website-zaowuhub.com-1E90FF?style=for-the-badge" alt="官网 zaowuhub.com" /></a>
    <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-3DA639?style=for-the-badge" alt="License MIT" /></a>
  </p>

  <p>
    <b>简体中文</b> ·
    <a href="#english-overview">English</a> ·
    <span title="文档翻译待补充">日本語</span> ·
    <span title="문서 번역 준비 중">한국어</span> ·
    <span title="Tradução pendente">Português</span> ·
    <span title="Traducción pendiente">Español</span> ·
    <span title="Traduction en attente">Français</span> ·
    <span title="Traduzione in sospeso">Italiano</span> ·
    <span title="Перевод ожидается">Русский</span>
  </p>

  <sub>由 <a href="https://zaowuhub.com">造物hub</a> 出品 · 与 <a href="https://zaowuhub.com">桌面整理面板</a> 同一作者</sub>
</div>

---

## 为什么要它

Windows 的回收站只在你手动点「清空」时才清。于是 C 盘被几十万个临时文件慢慢吃掉，等发现时已经晚了。

市面上的清理软件大多走另一条路：装服务、驻后台、扫全盘、弹广告、顺手再来个"深度优化"。你只想让回收站别堆积，却换来一个更难伺候的东西。

BinTimer 只做一件事：**盯住回收站，到线就清，清完记录一笔，然后继续在托盘里安静待着。**

- 一个 exe，双击即用，删除即卸载
- 空闲时几乎不占内存（巡检结束后主动归还工作集，实测可回落至 0.2 MB）
- **不联网**：代码里没有任何网络请求，可自行 `grep -r "Http\|Socket"` 验证
- 不读你的文件内容，只读回收站自身的元数据

## 截图

<table>
<tr>
<td width="50%"><img src="assets/screenshot-settings.png" alt="设置界面" /></td>
<td width="50%"><img src="assets/screenshot-history.png" alt="清理记录" /></td>
</tr>
<tr>
<td align="center"><sub>设置面板 · 288px 宽，PS 风格自绘</sub></td>
<td align="center"><sub>清理记录 · 时间 / 释放空间 / 数量 / 触发原因</sub></td>
</tr>
</table>

## English Overview <a id="english-overview"></a>

**BinTimer** is a lightweight Windows tray utility that automatically empties the Recycle Bin once one of three rules is met: total size, item count, or age since the last clean. It stays out of the way — one executable, no installer, no Windows service, no registry writes.

### Features

- **Three independent rules** — size ≥ X MB, items ≥ Y, age ≥ Z hours; any one triggers a clean.
- **Tiny footprint** — compares folder timestamps before counting; the working set is released after each pass.
- **Undo protection** — items deleted within the last N hours are skipped after reading their real `$I` metadata.
- **Traceable** — clean history plus a last-clean list (name, size, original path); `--dry-run` lists without deleting.
- **Clear failure reports** — distinguishes permission denied / in use / blocked by security software (360, Huorong, Tencent PC Manager, Defender).
- **Optional elevated clean** — if a security tool blocks normal-process deletion, an elevated one-shot scheduled task performs the removal.
- **Green & portable** — config and logs live in `%APPDATA%\BinTimer`; delete the exe to uninstall.
- **Built-in update check** — multi-mirror download, SHA256 verification, self-replace and restart.
- **Bilingual UI** — toggle `EN / 中` from the title bar; the choice is remembered.
- **Single instance** — launching again simply exits; no duplicate tray icon.

### Quick start

1. Download `BinTimer_v1.5.1.0.zip` from [Releases](../../releases/latest), unzip anywhere.
2. Double-click `BinTimer.exe`; the cyan trash icon appears in the tray.
3. **Single-click** the tray icon (or right-click → **Settings**) to open the panel, adjust the rules, then **Save**.

Requirements: Windows 10 / 11 (8.1 works; Win7 needs .NET Framework 4.x). No SDK, no installer, no registry writes.

> Detailed troubleshooting is in [使用说明.md](docs/使用说明.md) (Chinese).

## 它能做什么

| 能力 | 说明 |
| --- | --- |
| 三条规则，独立开关 | 占用容量 ≥ X MB、项目数 ≥ Y、距上次清理 ≥ Z 小时，任一满足即触发 |
| 极低开销 | 不轮询遍历回收站，先比对 `$Recycle.Bin\<SID>` 目录时间戳，确认有变化才做统计 |
| 防误删 | 「保护最近 N 小时内删除的文件」，清理前逐条读真实删除时间，落在保护期的整条跳过 |
| 可追溯 | 清理记录 + 上次清理清单（文件名、大小、原路径），另有 `--dry-run` 只列不删 |
| 失败会说清楚 | 区分「权限被拒 / 被占用 / 被安全软件拦截」，识别 360、火绒、腾讯管家、Defender 并给出对策 |
| 可选管理员身份通道 | 被安全软件拦截普通进程删除时，由提权进程注册一次性 SYSTEM 计划任务完成删除 |
| 真正绿色 | 不写程序目录、不装服务，配置与日志放在 `%APPDATA%\BinTimer` |
| 在线更新 | 右键托盘「检查更新」即可升级：多镜像下载 + SHA256 校验 + 自动替换重启，不用再去下载压缩包 |
| 托盘单击即开 | 点一下托盘图标就弹出设置面板，再点一下变回前台；面板上有最小化按钮，收起来后输入不丢 |
| 中英双语 | 标题栏右侧的 `EN / 中` 按钮一键切换界面语言，选择会记住；清理记录也按当前语言显示 |
| 单实例 | 重复启动直接退出，不会出现两个托盘图标 |

## 三步开始

1. 到 [Releases](../../releases/latest) 下载 `BinTimer_v1.5.1.0.zip`，解压到任意目录（[直链](https://github.com/zaowuhub/BinTimer/releases/download/v1.5.1/BinTimer_v1.5.1.0.zip)）
2. 双击 `BinTimer.exe`，托盘出现青色垃圾桶图标即已运行
3. **单击**托盘图标（或右键 → **设置…**）打开设置面板 → 调整规则 → **保存**

以后有新版本时，右键托盘图标 → **检查更新…** 就能一键升级，不需要再手动下载。

系统要求：Windows 10 / 11（Win8.1 亦可；Win7 需先安装 .NET Framework 4.x）。**不需要 .NET SDK、不需要安装程序、不写注册表。**

## 从源码编译

只要系统里有 .NET Framework 4.x（`csc.exe` 随系统自带）：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

脚本会先调用 `make-icons.ps1` 生成图标（图形逻辑在 `tools\LogoGen.cs`），再编译出 `BinTimer.exe`。

## 命令行参数

| 参数 | 作用 |
| --- | --- |
| （无） | 正常启动，常驻托盘；单实例（Mutex），重复启动会直接退出 |
| `--dry-run [小时]` | 试运行：只列出会被清理的条目，不删除任何文件 |
| `--sysclean [小时]` | 管理员中间层：注册并运行一次 SYSTEM 计划任务 |
| `--sysclean-worker [小时]` | SYSTEM 侧实际执行删除（由计划任务调用，不建议手动运行） |
| `--update-check` | 只查新版本、不弹任何窗口，结果写到 `%APPDATA%\BinTimer\update-check.txt` |
| `--update-apply` | 静默更新：查到新版就下载 → 校验 → 替换 → 重启，适合放进计划任务批量升级 |

## 配置说明

`%APPDATA%\BinTimer\config.ini`，纯文本，可手工编辑，保存后下一轮巡检生效：

```ini
[General]
Enabled=1          ; 自动清理总开关
Interval=60        ; 巡检间隔（秒）
Notify=1           ; 清理后气泡提示
SystemMode=0       ; 1 = 以管理员身份清理（每次弹一次授权）
Auto_Update=1      ; 1 = 启动后每天静默检查一次新版本（0 = 完全不联网）
Language=zh        ; 界面语言：zh = 中文，en = English（也可用标题栏的 EN/中 按钮切换）

[Rules]
Rule_Size=1        ; 容量规则开关
Size_MB=1024       ; 阈值（MB）
Rule_Count=1       ; 数量规则开关
Count=1000         ; 阈值（项）
Rule_Time=1        ; 时间规则开关
Hours=168          ; 阈值（小时）

[Safety]
Keep_Recent=1      ; 保护最近删除
Keep_Hours=2       ; 保护时长（小时）

[State]
Last_Clean=...     ; 上次清理时间（程序自动写入）
Last_Update_Check=... ; 上次检查更新的时间（程序自动写入）
```

## 在线更新是怎么做的

没有服务器、没有安装器，靠两样东西：仓库里的一份 `version.json`，和一个会写字的小 `.cmd`。

<details>
<summary>展开：检查 → 下载 → 校验 → 自替换的完整流程</summary>

1. **查清单**：按顺序请求四个地址，第一个通的就是本次清单来源
   - `https://zaowuhub.com/bintimer/version.json`（官网，国内最快）
   - `https://cdn.jsdelivr.net/gh/zaowuhub/BinTimer@main/version.json`（jsDelivr）
   - `https://fastly.jsdelivr.net/gh/zaowuhub/BinTimer@main/version.json`（jsDelivr 备用节点）
   - `https://raw.githubusercontent.com/zaowuhub/BinTimer/main/version.json`（GitHub 源站）
2. **比版本**：清单里的 `version` 比 `AssemblyVersion` 大才算有新版本，否则一次网络请求就结束
3. **下载**：清单 `urls` 里同样是一个个试，任何一个成功即停止
4. **校验**：算下载文件的 SHA256，和清单里的 `sha256` 比对，不一致直接丢弃（防劫持、防下了一半）
5. **自替换**：把新 exe 写到 `%TEMP%`，生成一段 `.cmd`：等 4 秒 → `move /y` 覆盖旧 exe（失败最多重试 10 次）→ 重新启动 → 自删。单文件程序没有安装器，这是最稳的「自己换自己」
6. **失败不打扰**：网络不通、地址 404、校验失败，都只留一条日志，不改任何文件

`version.json` 长这样（由 `release.ps1` 自动生成，不用手写）：

```json
{
  "version": "1.5.0",
  "date": "2026-12-10",
  "size": 233472,
  "sha256": "8c82c576…",
  "notes": "本次更新说明，会显示在弹窗里",
  "urls": [
    "https://cdn.jsdelivr.net/gh/zaowuhub/BinTimer@v1.5.0/dist/BinTimer.bin",
    "https://raw.githubusercontent.com/zaowuhub/BinTimer/v1.5.0/dist/BinTimer.bin"
  ]
}
```

> 镜像里放的是 `BinTimer.bin`：jsDelivr 拒收 `.exe`，同一个二进制只换个后缀，下载后按 SHA256 校验，内容一样。

不想让它联网？`config.ini` 里 `Auto_Update=0`，或直接把 `BinTimer.exe` 放进防火墙黑名单——检查更新永远静默进行，失败无提示，不影响清理功能。

</details>

## 为什么需要 SYSTEM 权限通道

<details>
<summary>展开：安全软件拦截回收站删除的原理与对策</summary>

部分安全软件（实测 360 的主动防御 + 文件过滤驱动）会按**进程信任度**拦截对 `$Recycle.Bin` 的删除：普通进程、管理员进程，甚至 Windows 自己的 `SHEmptyRecycleBin` 都会拿到「拒绝访问」，只有 SYSTEM 身份放行。

本项目的做法（`src\SystemClean.cs`）：

1. 普通进程用 `runas` 拉起 `BinTimer.exe --sysclean`
2. 管理员进程用 `schtasks` 注册**一次性** SYSTEM 任务，动作为 `"BinTimer.exe" --sysclean-worker <小时>`
3. SYSTEM worker 调用同一份 `RecycleBin.EmptySilent()` 真正删除，结果写临时文件回传
4. 结束后立即注销计划任务，不留脚本、不留任务

代价是每次清理要确认一次 UAC；取消授权会记一条失败并退避 30 分钟，不会反复弹。

</details>

## 目录结构

<details>
<summary>展开：仓库结构（C# 5，单文件单职责）</summary>

```
BinTimer/
├─ src/                    # 全部源码，一个文件一个职责
│  ├─ Program.cs           # 入口 + 命令行分发 + 单实例
│  ├─ TrayContext.cs       # 托盘、巡检定时器、触发判定、清理流程编排
│  ├─ RecycleBin.cs        # 回收站查询 / 删除 / 保护期 / 清单
│  ├─ SystemClean.cs       # SYSTEM 权限通道（runas → schtasks → worker）
│  ├─ Update.cs            # 在线更新（清单、多镜像、SHA256、自替换）
│  ├─ SettingsForm.cs      # 设置面板（288px）
│  ├─ HistoryForm.cs       # 清理记录窗口
│  ├─ Ui.cs                # PS 风格配色与全部自绘控件
│  ├─ Config.cs            # config.ini 读写
│  ├─ History.cs           # history.log 读写
│  ├─ AutoStart.cs         # 开机启动（HKCU Run）
│  ├─ AssemblyInfo.cs      # 版本号 / 程序集信息
│  ├─ app.manifest         # DPI 感知 / 请求管理员权限
│  └─ app.config           # 运行时配置（工作站 GC、非并发 GC）
├─ tools/LogoGen.cs        # 图标生成器（多尺寸 ICO + 对比图）
├─ assets/                 # 仓库内引用的静态资源
│  ├─ logo.png             # README 顶部 LOGO
│  ├─ screenshot-*.png     # 设置界面 / 清理记录截图
│  ├─ icon-compare.png     # 三套图标方案对比
│  └─ badge-*.svg          # 早期自绘徽章（README 现用 shields.io 在线徽章，此为留存）
├─ docs/
│  └─ 使用说明.md           # 详细使用文档（含失败排查）
├─ build.ps1               # 一键编译（src → BinTimer.exe）
├─ release.ps1             # 一键发版（改版本号 → 编译 → dist/zip → version.json）
├─ make-icons.ps1          # 生成图标（调用 tools/LogoGen.cs）
├─ version.json            # 更新清单（release.ps1 自动生成，勿手改）
├─ build/                  # 构建中间件（图标、ICO）—— 不入库
├─ dist/                   # 发版产物（exe、zip、便携目录）—— 不入库
└─ LICENSE
```

`promo/`（推广用的图文卡片与文案）只在本机，不进仓库，已在 `.gitignore` 里排除。

</details>

## 常见问题

**会不会误删还要用的文件？**
不会自动删「刚删掉的」。默认保护最近 2 小时内删除的条目，保护期可调；清理前逐条读 `$I` 元数据里的真实删除时间，落在保护期内的整条跳过。

**会不会偷偷联网、上传数据？**
不会上传任何东西：只有「查更新」这一个动作会联网（取一个几百字节的 `version.json`，再按需下载新 exe），不发遥测、不带任何用户数据。把它理解成「浏览器打开一个网页」就行，`config.ini` 里 `Auto_Update=0` 可以彻底关掉。

**它读我的文件内容吗？**
不读。只读回收站目录里的元数据（删除时间、原路径、大小、文件名），不打开文件本体。

**为什么有时清理失败？**
常见三类：权限被拒、文件仍被占用、被安全软件拦截。程序会写明是哪种，并给出对策（见上文 SYSTEM 通道）。一直没进展会自动暂停，不会空转刷日志。

**移动了 exe 位置要重新配置吗？**
配置存在 `%APPDATA%\BinTimer`，跟着用户走，移动 exe 不受影响；但「开机自动启动」的路径会失效，需要重新勾选一次。

## 已知限制

- 只处理本机可访问驱动器上的 `$Recycle.Bin`；被独占占用的文件会跳过，重启后一般可清
- 需要更高权限才能删除的条目会被跳过而不是提权（除非开启 SYSTEM 模式）
- 保护期依赖回收站自身的 `$I` 元数据；缺少 `$I` 配对的「半删」残留读不到删除时间，按可清理处理

## 更新日志

- **v1.5.1** — 设置面板微调：检查间隔标签与上方文字左对齐；隐藏「需 UAC」小字与底部状态栏；「以 SYSTEM 权限清理」更名为「以管理员身份清理」；保存后底部轻提示「保存成功」，不再关闭/最小化窗口
- **v1.5.0** — 交互与语言：托盘图标单击即打开面板；标题栏新增最小化按钮（收进托盘、输入不丢）；新增中英双语界面（标题栏 `EN / 中` 一键切换，清理记录按当前语言重绘，旧记录自动识别）
- **v1.4.0** — 在线更新：多镜像清单、SHA256 校验、`.cmd` 自替换重启；新增 `--update-check` / `--update-apply`
- **v1.3.0** — 首个开源版本：三条规则、保护期、清理清单、`--dry-run`、SYSTEM 通道、自绘界面

## 关于作者

BinTimer 是 **[造物hub](https://zaowuhub.com)** 出品的小工具之一。

造物hub 是一款 Windows 桌面整理面板：把散落的桌面图标收进分组、贴边自动隐藏、需要时碰一下屏幕边缘就呼出，还带一个会自动校验 SHA256 的应用市场。同样不装服务、不加载驱动、数据只留本机。

- 🌐 官网：**[zaowuhub.com](https://zaowuhub.com)**
- 🧰 如果你也受够了乱糟糟的桌面：**[去看看造物hub](https://zaowuhub.com)**
- 💬 用着有问题、想要新功能：提 [Issue](../../issues) 就行

## 免责声明

清理回收站是**不可恢复**的操作。程序默认开启 2 小时保护期、首次运行不会清空既有回收站，但请自行评估风险，重要数据请先备份。使用本软件造成的任何数据丢失，作者不承担责任。

## License

[MIT](LICENSE) © 2026 [zaowuhub](https://zaowuhub.com)
