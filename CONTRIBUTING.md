# 参与贡献

感谢你愿意改进 BinTimer。下面是本地构建、测试和提交的约定。

## 环境

- Windows 10/11
- .NET Framework 4.x（编译用系统自带 `csc.exe`，无需 Visual Studio）
- .NET 8 SDK（仅用于跑单元测试）

## 本地构建

```powershell
./build.ps1
```

产物为仓库根目录的 `BinTimer.exe`（便携单文件）。图标由 `make-icons.ps1` 调用 `tools/LogoGen.cs` 自动生成。

## 单元测试

```powershell
dotnet test tests/BinTimer.Tests/BinTimer.Tests.csproj --verbosity minimal
```

纯判定逻辑（三条规则触发、保护期判定）放在 `src/Policy.cs`，不依赖 WinForms 和文件系统，便于测试。新的可独立判定的规则请优先抽到 `Policy.cs` 并补测试。

`LangTests` 会校验 `Lang.cs` 里每条文案都有 9 种语言、且切换语言后不会把 key 原样吐出来——加文案时忘了补译会直接测试失败。

## 发版一致性校验

```powershell
./verify.ps1              # 本地：version.json 与 dist 镜像、AssemblyInfo 是否一致
./verify.ps1 -Tag v1.6.0  # 多校验一项：tag 与 version.json 版本号相同
```

它会检查：tag == `version.json` 的 `version`、`dist/BinTimer.exe` 的大小与 SHA256 与清单一致、`FileVersion` 与 `AssemblyInfo` 版本一致、`dist/BinTimer.bin`（jsDelivr 镜像）与 exe 完全相同、清单里的下载地址都指向当前版本、`Lang.cs` 的 key 定义与实际使用一一对应、九语更新说明齐全，以及 9 份 README 顶部的语言行是否把其余 8 份都链上且目标文件真的存在。CI 每次 push 都会跑一遍，打 tag 时带 `-Tag`。

改 README 语言行时留意这条校验：文件名拼错、漏链一种语言、同一个链接重复，`verify.ps1` 都会直接报失败，不用等线上发现「点了不跳转」。

发版只有一条主线：**`release.ps1` 改版本号 → 编译 → 生成 `dist/` 与 `version.json`**，tag 必须与之一致。不要手工改 `version.json` 或 `dist/`。

更新说明按语言分列：在 `release-notes\<版本>\` 下放 `zh.txt`、`en.txt`、`ja.txt`…（zh / en 必填，其余缺译回落英文），`release.ps1` 会合并成 `notes_i18n`；老客户端读的单条 `notes` 会自动填中文。详见 [release-notes/README.md](release-notes/README.md)。

> 没有说明目录时 `release.ps1` 会直接报错退出（避免发出空 `notes` 的清单），CI 打 tag 也会跟着失败。最省事的做法：`copy release-notes\1.6.0 release-notes\1.7.0`，再改内容。

## 目录约定

| 路径 | 说明 |
| --- | --- |
| `src/` | C# 源码（WinForms 托盘程序） |
| `tests/BinTimer.Tests/` | xUnit 单元测试 |
| `docs/` | `README.md` 语言索引 + 中文使用说明与排查手册；手册保留中文文件名 `使用说明.md`，打包进 zip 时同名 |
| `assets/` | README 用截图、图标素材 |
| `tools/` | 图标生成器等构建辅助 |
| `release-notes/<版本>/` | 每版九语更新说明源文本，`release.ps1` 读它生成 `version.json` 的 `notes_i18n` |
| `dist/` | 发版产物（exe、镜像、压缩包），不随源码手工维护 |

## 多语言

界面文案集中在 `src/Lang.cs`，每个 key 对应一个 9 元素数组，顺序固定为：

`zh · en · ja · ko · pt · es · fr · it · ru`

- 新增界面文案时，先在 `Lang.cs` 加 key，再在代码里用 `Lang.T("key")` / `Lang.F("key", 参数)` 取词，不要在代码里写死中文。
- 补译某一语言时，保持数组长度为 9；缺译会先回落到英文，再回落到中文。
- 界面文案、失败提示（含管理员通道消息、更新报错、清理清单、安全软件名）都要走 `Lang.cs`；只有 `History.cs` 里读取旧版中文记录的兼容关键字可以保留中文。

## 提交约定

- 提交信息用简洁的英文或中文描述，类型前缀参考：`feat:` / `fix:` / `docs:` / `refactor:` / `build:`。
- 不要把 `BinTimer.exe`、`build/`、`dist/` 下的压缩包、`promo/` 素材提交进仓库（见 `.gitignore`）。
- 推送、打 tag、发 Release 前请先与维护者确认。

## 汇报问题

遇到清理失败、被安全软件拦截、界面异常等，请按 [Issue 模板](.github/ISSUE_TEMPLATE/bug_report.md) 附上：版本号、系统版本、现象截图、清理记录或调试日志（`%APPDATA%\BinTimer\debug.log`）。
