# BinTimer

**常驻托盘的 Windows 回收站自动清理工具**：按「容量 / 文件数量 / 时间」三条规则自动清空回收站，空闲时工作集内存可低至 **0.2 MB**，单文件 exe，免安装、无第三方依赖、不联网。

> A tiny tray-resident Windows utility that empties the Recycle Bin automatically when it exceeds your size / item-count / time thresholds. Single 190 KB executable, built on the in-box .NET Framework 4.x compiler — no SDK, no installer, no network access.

![设置界面](界面预览.png)

---

## 特性

- **三条规则可独立开关**：占用容量 ≥ X、项目数 ≥ Y、距上次清理 ≥ Z 小时，任一满足即清理
- **极低占用**：不轮询遍历回收站，先比对 `$Recycle.Bin\<SID>` 目录时间戳（几乎零开销），确认有变化才做完整统计；每轮巡检后 `EmptyWorkingSet` 归还内存
- **防误删**：可设置「保护最近 N 小时内删除的文件」，清理前读每条目的真实删除时间，落在保护期的整条跳过
- **可追溯**：清理记录（时间 / 释放空间 / 清除数量 / 触发原因），以及「上次清理清单」逐条列出删掉的文件名、大小、原路径；另有 `--dry-run` 只列不删
- **失败会说清楚**：区分「权限被拒 / 被占用 / 被安全软件拦截」，识别 360、火绒、腾讯管家、Defender 并给出对策，连续无进展会自动暂停而不是空转
- **可选 SYSTEM 权限清理**：被安全软件拦截普通进程删除时，用一次性 SYSTEM 计划任务完成删除（见下文）
- **PS 风格自绘界面**：深灰面板、1px 直角细边框、无阴影，288px 窄面板，控件全部自绘，不依赖任何第三方 UI 库
- **真正绿色**：不写程序目录、不装服务，配置与日志放在 `%APPDATA%\BinTimer`

![清理记录](清理记录预览.png)

## 快速开始

### 方式一：直接用（推荐）

1. 到 [Releases](../../releases/latest) 下载最新 `BinTimer_vX.Y.Z.zip`，解压到任意目录
   当前版本直链：[BinTimer_v1.3.0.0.zip](https://github.com/zaowuhub/BinTimer/releases/download/v1.3.0/BinTimer_v1.3.0.0.zip)
2. 双击 `BinTimer.exe`，托盘出现青色垃圾桶图标即已运行
3. 右键托盘图标 → **设置…** → 调整规则 → **保存**

需要 .NET Framework 4.x（Win8/10/11 自带；Win7 需先安装）。

### 方式二：从源码编译

只要系统里有 .NET Framework 4.x（`csc.exe` 随系统自带，**不需要 .NET SDK、不需要 Visual Studio**）：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

脚本会先调用 `make-icons.ps1` 生成图标（图形逻辑在 `tools\LogoGen.cs`），再用 `csc.exe` 编译出 `BinTimer.exe`。

## 命令行参数

| 参数 | 作用 |
| --- | --- |
| （无） | 正常启动，常驻托盘；单实例（Mutex），重复启动会直接退出 |
| `--dry-run [小时]` | 试运行：只列出会被清理的条目，不删除任何文件 |
| `--sysclean [小时]` | 管理员中间层：注册并运行一次 SYSTEM 计划任务 |
| `--sysclean-worker [小时]` | SYSTEM 侧实际执行删除（由计划任务调用，不建议手动运行） |

## 为什么需要 SYSTEM 权限通道

部分安全软件（实测 360 的主动防御 + 文件过滤驱动）会按**进程信任度**拦截对 `$Recycle.Bin` 的删除：普通进程、管理员进程，甚至 Windows 自己的 `SHEmptyRecycleBin` 都会拿到「拒绝访问」，只有 SYSTEM 身份放行。

本项目的做法（`src\SystemClean.cs`）：

1. 普通进程用 `runas` 拉起 `BinTimer.exe --sysclean`
2. 管理员进程用 `schtasks` 注册**一次性** SYSTEM 任务，动作为 `"BinTimer.exe" --sysclean-worker <小时>`
3. SYSTEM worker 调用同一份 `RecycleBin.EmptySilent()` 真正删除，结果写临时文件回传
4. 结束后立即注销计划任务，不留脚本、不留任务

代价是每次清理要确认一次 UAC；取消授权会记一条失败并退避 30 分钟，不会反复弹。

## 目录结构

```
BinTimer/
├─ src/                  # 程序源码（C# 5，单文件单职责）
│  ├─ Program.cs         # 入口 + 命令行分发 + 单实例
│  ├─ TrayContext.cs     # 托盘、巡检定时器、触发判定、清理流程编排
│  ├─ RecycleBin.cs      # 回收站查询 / 删除 / 保护期 / 清单
│  ├─ SystemClean.cs     # SYSTEM 权限通道（runas → schtasks → worker）
│  ├─ SettingsForm.cs    # 设置面板（288px）
│  ├─ HistoryForm.cs     # 清理记录窗口
│  ├─ Ui.cs              # PS 风格配色与全部自绘控件
│  ├─ Config.cs          # config.ini 读写
│  ├─ History.cs         # history.log 读写
│  ├─ AutoStart.cs       # 开机启动（HKCU Run）
│  ├─ app.manifest       # DPI 感知 / 请求管理员权限
│  └─ app.config         # 运行时配置（工作站 GC、非并发 GC）
├─ tools/LogoGen.cs      # 图标生成器（3 种图案 + 多尺寸 ICO + 对比图）
├─ build.ps1             # 一键编译
├─ make-icons.ps1        # 生成图标
├─ 使用说明.md            # 详细使用文档（含失败排查）
└─ LICENSE
```

## 配置文件

`%APPDATA%\BinTimer\config.ini`（纯文本，可手工编辑，保存后下一轮生效）：

```ini
[General]
Enabled=1            ; 自动清理总开关
Interval=60          ; 巡检间隔（秒）
Notify=1             ; 清理后气泡提示
SystemMode=0         ; 1 = 以 SYSTEM 权限清理（每次弹 UAC）
[Rules]
Rule_Size=1          ; 容量规则开关
Size_MB=1024         ; 阈值（MB）
Rule_Count=1         ; 数量规则开关
Count=1000           ; 阈值（项）
Rule_Time=1          ; 时间规则开关
Hours=168            ; 阈值（小时）
[Safety]
Keep_Recent=1        ; 保护最近删除
Keep_Hours=2         ; 保护时长（小时）
[State]
Last_Clean=...
```

## 已知限制

- 只处理本机可访问驱动器上的 `$Recycle.Bin`；被独占占用的文件会跳过，重启后一般可清
- 需要更高权限才能删除的条目会被跳过而不是提权（除非开启 SYSTEM 模式）
- 保护期依赖回收站自身的 `$I` 元数据；缺少 `$I` 配对的「半删」残留读不到删除时间，按可清理处理
- 移动 exe 位置后需要重新勾选一次「开机自动启动」

## 免责声明

清理回收站是**不可恢复**的操作。程序默认开启 2 小时保护期、首次运行不会清空既有回收站，但请自行评估风险，重要数据请先备份。使用本软件造成的任何数据丢失，作者不承担责任。

## License

[MIT](LICENSE)
