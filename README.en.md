<div align="center">
  <img src="assets/logo.png" width="86" alt="BinTimer icon" />

  <h1>BinTimer · Recycle Bin Scheduled Cleaner</h1>

  <b>Auto-empty the Recycle Bin on schedule, quietly living in the system tray.</b>

  <p>
    <a href="../../releases/latest"><img src="https://img.shields.io/badge/Download-Windows-000000?style=for-the-badge&logo=windows&logoColor=white" alt="Download for Windows" /></a>
    <a href="docs/README.md"><img src="https://img.shields.io/badge/Docs-Manual-1E90FF?style=for-the-badge" alt="Documentation" /></a>
    <a href="https://zaowuhub.com"><img src="https://img.shields.io/badge/Website-zaowuhub.com-1E90FF?style=for-the-badge" alt="Website zaowuhub.com" /></a>
    <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-3DA639?style=for-the-badge" alt="License MIT" /></a>
  </p>

  <p><b>English</b>·<a href="README.md">简体中文</a>·<a href="README.ja.md">日本語</a>·<a href="README.ko.md">한국어</a>·<a href="README.pt.md">Português</a>·<a href="README.es.md">Español</a>·<a href="README.fr.md">Français</a>·<a href="README.it.md">Italiano</a>·<a href="README.ru.md">Русский</a></p>

  <sub>Made by <a href="https://zaowuhub.com">zaowuhub</a> · same author as the desktop organizer panel</sub>
</div>

---

## Overview

**BinTimer** is a lightweight utility that stays in the Windows system tray and auto-empties the Recycle Bin on your own rules. It cleans when a rule is met, logs every pass, and stays quiet in the tray afterward — no ads, no full-disk scan, no background service.

It targets two common pains: the Recycle Bin piling up with temp files, installers and discarded documents that quietly eat the C: drive; and not wanting to install a heavy, resident cleanup suite just to empty the bin. BinTimer focuses on the Recycle Bin only: you set the rules, and every clean is traceable.

## Why BinTimer

Windows only empties the Recycle Bin when you do it by hand. Tens of thousands of temporary files slowly eat away the C: drive, and by the time you notice, it's already too late.

Most cleanup tools go the other way: install a service, stay resident, scan the whole disk, pop ads, and throw in a "deep optimization" for good measure. You just wanted the Recycle Bin to stop piling up — and got something even harder to keep happy.

BinTimer does one thing only: **watch the Recycle Bin, clean when a rule is met, log it, then stay quiet in the tray.**

- **Three independent rules**: size ≥ X MB, items ≥ Y, age ≥ Z hours; any one triggers a clean
- **Undo protection**: items deleted within the last N hours are skipped; real deletion time is read from `$I` metadata before each clean
- **Traceable history**: space freed, items removed and the triggered rule are logged, with a last-clean list available
- **Truly portable**: one executable, double-click to run, uninstall by deleting the file; no writes to the program folder, no service; config and logs in `%APPDATA%\BinTimer`
- **Tiny idle footprint**: the working set is released after each pass (measured down to 0.2 MB)
- **Offline by default**: no network except the update check — verify with `grep -r "Http\|Socket"`; it never reads file contents, only Recycle Bin metadata
- **Nine UI languages**: switch Chinese, English, Japanese, Korean, Portuguese, Spanish, French, Italian and Russian; the choice is remembered

## Screenshots

<p align="center">
  <img src="assets/screenshot-settings-en.png" width="288" alt="Settings (English)" />
  &nbsp;&nbsp;
  <img src="assets/screenshot-settings.png" width="288" alt="Settings (Chinese)" />
</p>

<p align="center"><sub>Settings panel · English UI</sub>&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;<sub>Settings panel · Chinese UI</sub></p>

<p align="center">
  <img src="assets/screenshot-history-en.png" width="288" alt="History (English)" />
  &nbsp;&nbsp;
  <img src="assets/screenshot-history.png" width="288" alt="History (Chinese)" />
</p>

<p align="center"><sub>Clean history · English UI</sub>&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;<sub>Clean history · Chinese UI</sub></p>

## What it does

| Capability | Details |
| --- | --- |
| Three independent rules | Size ≥ X MB, items ≥ Y, age ≥ Z hours since last clean; any one triggers a clean |
| Tiny footprint | Doesn't poll the whole Recycle Bin; compares `$Recycle.Bin\<SID>` timestamps first, counts only when something changed |
| Undo protection | Items deleted within the last N hours are skipped; real deletion time is read from `$I` metadata before each clean |
| Traceable | Clean history plus a last-clean list (name, size, original path); `--dry-run` lists without deleting |
| Clear failure reports | Distinguishes permission denied / in use / blocked by security software (360, Huorong, Tencent PC Manager, Defender) with guidance |
| Optional elevated clean | When a security tool blocks normal-process deletion, an elevated one-shot scheduled task performs the removal (not guaranteed to bypass driver-level blocking) |
| Truly portable | No writes to the program folder, no service; config and logs live in `%APPDATA%\BinTimer` |
| Built-in update check | Right-click the tray icon to upgrade: multi-mirror download, SHA256 verification, self-replace and restart |
| Single-click tray open | One click on the tray icon opens the panel; a minimize button tucks it away without losing input |
| Nine UI languages | Switch between Chinese, English, Japanese, Korean, Portuguese, Spanish, French, Italian and Russian from the title-bar menu; the choice is remembered |
| Single instance | Launching again simply exits; no duplicate tray icon |
| One-click diagnostics | Tray → "Export diagnostics…" packs version, config and logs into a zip on your desktop, ready to attach to a bug report (or `BinTimer.exe --diag`) |

## Quick start

1. Download `BinTimer_v1.6.1.0.zip` from [Releases](../../releases/latest), unzip anywhere ([direct link](https://github.com/zaowuhub/BinTimer/releases/download/v1.6.1/BinTimer_v1.6.1.0.zip)) (or grab the [single exe](https://github.com/zaowuhub/BinTimer/releases/download/v1.6.1/BinTimer.exe))
2. Double-click `BinTimer.exe`; the cyan trash icon appears in the tray
3. **Single-click** the tray icon (or right-click → **Settings**) to open the panel, adjust the rules, then **Save**

When a new version appears, right-click the tray icon → **Check for updates…** to upgrade in one click.

Requirements: Windows 10 / 11 (8.1 works; Win7 needs .NET Framework 4.x). No .NET SDK, no installer, no registry writes for the core function (only the optional "Start with Windows" writes a `Run` key, or switches to a `BinTimerStartup` scheduled task when "Clean as administrator" is on).

> jsDelivr mirrors can lag the GitHub Release by minutes to hours; the [Releases](../../releases/latest) page is the source of truth.

## Build from source

Only .NET Framework 4.x is required (`csc.exe` ships with Windows):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

The script first calls `make-icons.ps1` to generate the icons (drawing logic in `tools\LogoGen.cs`), then compiles `BinTimer.exe`.

## Command-line arguments

| Argument | Purpose |
| --- | --- |
| (none) | Normal start, resident in tray; single instance (Mutex), relaunch exits directly |
| `--dry-run [hours]` | Dry run: list what would be cleaned without deleting anything |
| `--sysclean [hours]` | Elevated middle layer: registers and runs a one-shot SYSTEM task |
| `--sysclean-worker [hours]` | SYSTEM-side actual deletion (called by the task, not meant to be run manually) |
| `--update-check` | Check for a new version only, no windows; result written to `%APPDATA%\BinTimer\update-check.txt` |
| `--update-apply` | Silent update: download → verify → replace → restart, suitable for scheduled batch upgrades |
| `--diag` | Export a diagnostics zip to the desktop; the path goes to debug.log and diagnostics-path.txt (no windows) |

## Configuration

`%APPDATA%\BinTimer\config.ini` is plain text and can be edited by hand; changes take effect on the next pass:

```ini
[General]
Enabled=1          ; auto clean master switch
Interval=60        ; check interval (seconds)
Notify=1           ; balloon notification after cleaning
SystemMode=0       ; 1 = clean as administrator (one elevation prompt each time)
Auto_Update=1      ; 1 = silently check for updates once a day; 0 = stay fully offline
Language=zh        ; UI language: zh / en / ja / ko / pt / es / fr / it / ru (first run follows the system language, then your choice is remembered)

[Rules]
Rule_Size=1        ; size rule on/off
Size_MB=1024       ; threshold (MB)
Rule_Count=1       ; count rule on/off
Count=1000         ; threshold (items)
Rule_Time=1        ; time rule on/off
Hours=168          ; threshold (hours)

[Safety]
Keep_Recent=1      ; protect recently deleted
Keep_Hours=2       ; protection window (hours)

[State]
Last_Clean=...     ; last clean time (written by the app)
Last_Update_Check=... ; last update-check time (written by the app)
```

## How the online update works

No server, no installer — just a `version.json` in the repo and a small self-writing `.cmd`.

<details>
<summary>Expand: check → download → verify → self-replace flow</summary>

1. **Manifest lookup** — three URLs are tried in order; the first that responds is the manifest source
   - `https://raw.githubusercontent.com/zaowuhub/BinTimer/main/version.json` (GitHub origin, authoritative)
   - `https://cdn.jsdelivr.net/gh/zaowuhub/BinTimer@main/version.json` (jsDelivr)
   - `https://fastly.jsdelivr.net/gh/zaowuhub/BinTimer@main/version.json` (jsDelivr backup node)
2. **Version compare** — a new version exists only when the manifest `version` is greater than `AssemblyVersion`; otherwise one request and done
3. **Download** — the manifest `urls` are tried one by one; stop at the first success
4. **Verify** — SHA256 of the downloaded file is compared with the manifest `sha256`; a mismatch discards it (anti-hijack, partial download)
5. **Self-replace** — the new exe is written to `%TEMP%`, and a `.cmd` is generated: wait 4 s → `move /y` over the old exe (up to 10 retries) → restart → self-delete. A single-file app with no installer; this is the most robust "swap itself" path
6. **Fail silently** — network down, 404, verification failure: only a log entry, no file changed

The `version.json` (auto-generated by `release.ps1`, do not hand-edit) looks like:

```json
{
  "version": "1.6.0",
  "date": "2026-12-11",
  "size": 285184,
  "sha256": "10545716…",
  "notes": "What's new (older clients read only this one), shown in the update dialog",
  "notes_i18n": {
    "zh": "新增 8 种界面语言，托盘菜单可一键切换",
    "en": "Added 8 UI languages, switchable from the tray menu",
    "ja": "8 言語の UI を追加、トレイメニューから切り替え可能",
    "ko": "UI 언어 8 종 추가, 트레이 메뉴에서 전환 가능",
    "pt": "8 novos idiomas de interface, com troca pelo menu da bandeja",
    "es": "8 idiomas nuevos de interfaz, con cambio desde el menú de bandeja",
    "fr": "8 nouvelles langues d'interface, changeables depuis le menu",
    "it": "8 nuove lingue dell'interfaccia, selezionabili dal menu",
    "ru": "8 новых языков интерфейса, переключение из меню в трее"
  },
  "urls": [
    "https://cdn.jsdelivr.net/gh/zaowuhub/BinTimer@v1.6.1/dist/BinTimer.bin",
    "https://raw.githubusercontent.com/zaowuhub/BinTimer/v1.6.1/dist/BinTimer.bin"
  ]
}
```

`notes_i18n` is picked by the current UI language, falling back to `en`, then `zh`, then the single `notes` field — so an old manifest with only `notes` still works. All nine keys are optional, but keep at least `zh` and `en` (`verify.ps1` enforces this).

> The mirror holds `BinTimer.bin`: jsDelivr rejects `.exe`, so the same binary uses a different extension; SHA256 verification confirms identical content.

Want it offline? Set `Auto_Update=0` in `config.ini`, or block `BinTimer.exe` in the firewall. Update checks are always silent; failures show no prompt and don't affect cleaning.

</details>

## Why an elevated-clean channel exists

<details>
<summary>Expand: how security software blocks Recycle Bin deletion, and the workaround</summary>

Some security products (tested: 360 proactive defense + file filter driver) block deletion from `$Recycle.Bin` based on **process trust level**: normal processes, elevated processes, even Windows' own `SHEmptyRecycleBin` get "Access denied".

**This channel is not a guarantee.** Re-tested on the same machine in December 2026, the SYSTEM identity was refused as well (`Denied=3` in the result file, blocker recorded as 360), which means the rule set changes between versions: some builds let SYSTEM through, others do not. When it does not, whitelisting `BinTimer.exe` or turning off recycle-bin protection is the only way out — the program cannot work around a filter driver, it can only report who blocked it.

This project's approach (`src\SystemClean.cs`):

1. A normal process launches `BinTimer.exe --sysclean` via `runas`
2. The elevated process registers a **one-shot** SYSTEM task with `schtasks`, action `"BinTimer.exe" --sysclean-worker <hours>`
3. The SYSTEM worker calls the same `RecycleBin.EmptySilent()` to actually delete, and writes the result to a temp file
4. The scheduled task is unregistered immediately afterward; no script, no leftover task

The cost is elevation: started from normal privileges, each clean needs one UAC confirmation; if "Start with Windows" has been upgraded to the highest-privilege scheduled task, the process launched at logon is already elevated and no UAC prompt appears. Cancelling the elevation logs a failure and backs off for 30 minutes, instead of nagging repeatedly.

</details>

## Repository layout

<details>
<summary>Expand: repo structure (C#, one file per responsibility)</summary>

```
BinTimer/
├─ src/                    # all source, one file per responsibility
│  ├─ Program.cs           # entry + command-line dispatch + single instance
│  ├─ TrayContext.cs       # tray, check timer, trigger rules, clean flow
│  ├─ RecycleBin.cs        # recycle bin query / delete / protection window / list
│  ├─ SystemClean.cs       # SYSTEM channel (runas → schtasks → worker)
│  ├─ Update.cs            # online update (manifest, mirrors, SHA256, self-replace)
│  ├─ SettingsForm.cs      # settings panel (288px)
│  ├─ HistoryForm.cs       # clean history window
│  ├─ Ui.cs                # PS-style palette and all owner-drawn controls
│  ├─ Config.cs            # config.ini read/write
│  ├─ History.cs           # history.log read/write
│  ├─ AutoStart.cs         # start with Windows (HKCU Run)
│  ├─ Lang.cs              # nine-language UI string table
│  ├─ AssemblyInfo.cs      # version / assembly info
│  ├─ app.manifest         # DPI awareness / requested elevation
│  ├─ Policy.cs            # trigger rules as pure functions (unit-tested)
│  ├─ Log.cs               # debug.log: BOM / write lock / 256 KB rolling
│  ├─ Json.cs / Manifest.cs / InfoHeader.cs   # manifest + $I header parsing (unit-tested)
│  ├─ Diagnostics.cs       # diagnostic bundle export (zip; %TEMP% fallback)
│  └─ app.config           # runtime config (workstation GC, non-concurrent GC)
├─ tools/LogoGen.cs        # icon generator (multi-size ICO + compare sheet)
├─ assets/                 # static assets referenced by the repo
├─ docs/
│  ├─ README.md            # docs index (entry point for all 9 languages)
│  └─ 使用说明.md           # detailed manual (troubleshooting included; Chinese)
├─ build.ps1               # one-click build (src → BinTimer.exe)
├─ release.ps1             # one-click release (bump version → build → dist/zip → version.json)
├─ make-icons.ps1          # generate icons (calls tools/LogoGen.cs)
├─ version.json            # update manifest (auto-generated by release.ps1)
├─ build/                  # build intermediates — not committed
├─ dist/                   # BinTimer.exe + .bin committed (update mirror); zip lives in Releases
├─ tests/BinTimer.Tests/   # pure-logic unit tests (dotnet test: parsing / config / history / Lang)
├─ release-notes/<ver>/    # per-version notes in 9 languages (release.ps1 writes notes_i18n)
├─ verify.ps1              # release consistency check (manifest · mirror · lang keys · README links)
├─ CONTRIBUTING.md         # contributing and release guide
├─ .github/workflows/      # CI: build / test / verify on push, publish Release on tag
└─ LICENSE
```

`promo/` (promo cards and copy) stays local only and is excluded in `.gitignore`.

</details>

## FAQ

**Could it delete files I still need?**
Items just deleted are not removed automatically. The last 2 hours are protected by default; the window is adjustable. Before cleaning, each item's real deletion time is read from `$I` metadata, and anything inside the window is skipped.

**Does it phone home or upload data?**
Nothing is uploaded: the only network action is the update check (fetching a few-hundred-byte `version.json`, then downloading the new exe on demand). No telemetry, no user data. Think of it as "opening one webpage in a browser"; `Auto_Update=0` in `config.ini` turns it off completely.

**Does it read my file contents?**
No. It only reads metadata in the recycle bin folder (deletion time, original path, size, file name); it never opens the file itself.

**Why does a clean sometimes fail?**
Three common causes: permission denied, file still in use, blocked by security software. The app states which one and gives guidance (see the elevated-clean channel above). If nothing progresses, it pauses automatically instead of spinning and logging.

**Do I need to reconfigure after moving the exe?**
Config lives in `%APPDATA%\BinTimer` and follows the user; moving the exe doesn't affect it. "Start with Windows" survives too, and it has two forms: by default the app writes the registry `Run` key; if "Clean as administrator" is enabled it switches to a logon-triggered scheduled task (`BinTimerStartup`, run with highest privileges), so the process started at logon is already elevated and automatic cleaning never has to raise a UAC prompt. Either way, if the recorded path is stale the next launch rewrites it to the current exe (one `autostart path repaired` or `autostart migrated to scheduled task` line in `debug.log`).

**Windows says "unknown publisher" / SmartScreen blocks it — is it unsafe?**
No. This is a single open-source project without a code-signing certificate (a few thousand a year; not worth passing on to users of a free tool), and Windows shows that warning for every unsigned exe. To be sure, verify it yourself: take `sha256` from the [Releases](../../releases/latest) page or [`version.json`](version.json) in the repo root, then

```powershell
(Get-FileHash .\BinTimer.exe -Algorithm SHA256).Hash.ToLower()
```

If they match, the file was not altered in transit. Then click "More info → Run anyway".

## Known limitations

- Only handles `$Recycle.Bin` on locally accessible drives; exclusively locked files are skipped and usually clean after a reboot
- Items needing higher privileges are skipped rather than elevated (unless administrator mode is on)
- The protection window relies on the bin's own `$I` metadata; "half-deleted" leftovers without an `$I` pair have no readable deletion time and are treated as cleanable
- The UI is fixed-pixel with no per-monitor scaling: at 125%/150% display scaling the layout stays aligned, but everything is still drawn at 100% size and looks small

## Changelog

- **v1.6.1** — Fixed: blocked cleans reported as success, automatic update checks stopping after a timestamp drift, clipped labels in 9 languages; high-DPI scaling; elevated autostart moved to a highest-privilege scheduled task (no UAC per clean); entries without recycle-bin metadata now fail closed
- **v1.6.0** — Added 8 UI languages (Japanese, Korean, Portuguese, Spanish, French, Italian, Russian); title-bar language menu; README split into per-language files
- **v1.5.1** — Panel polish: interval label aligned left; hidden the UAC hint and bottom status bar; renamed "clean as SYSTEM" to "clean as administrator"; save shows a toast without closing/minimizing
- **v1.5.0** — Interaction and language: single-click tray open; minimize button in the title bar; bilingual UI with one-click switch, history redrawn in the current language, old records recognized automatically
- **v1.4.0** — Online update: multi-mirror manifest, SHA256 verification, `.cmd` self-replace restart; added `--update-check` / `--update-apply`
- **v1.3.0** — First open-source release: three rules, protection window, clean list, `--dry-run`, elevated channel, owner-drawn UI

## About the author

BinTimer is one of the small tools from **[zaowuhub](https://zaowuhub.com)**.

zaowuhub is a Windows desktop organizer panel: group scattered desktop icons, auto-hide against the edge, summon it by touching the screen edge, with an app marketplace that verifies SHA256 automatically. No service, no driver, data stays local.

- 🌐 Website: **[zaowuhub.com](https://zaowuhub.com)**
- 🧰 Tired of a cluttered desktop: **[check out zaowuhub](https://zaowuhub.com)**
- 💬 Issues or feature requests: open an [Issue](../../issues)

## Disclaimer

Emptying the Recycle Bin is **irreversible**. The app enables a 2-hour protection window by default and does not empty an existing bin on first run, but assess the risk yourself and back up important data first. The author is not liable for any data loss caused by using this software.

## License

[MIT](LICENSE) © 2026 [zaowuhub](https://zaowuhub.com)
