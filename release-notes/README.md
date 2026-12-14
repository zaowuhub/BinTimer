# 发版更新说明（按语言分列）

`release.ps1` 会读这里的文本，生成 `version.json` 里的 `notes_i18n` 字段：

```
release-notes/
└─ 1.7.0/
   ├─ zh.txt
   ├─ en.txt
   ├─ ja.txt
   ├─ ko.txt
   ├─ pt.txt
   ├─ es.txt
   ├─ fr.txt
   ├─ it.txt
   └─ ru.txt
```

## 规则

- 目录名 = 版本号（`1.7.0`，与 `release.ps1 -Version` 一致）；默认路径就是 `release-notes\<版本>`。
- 文件必须是 **UTF-8 纯文本**，写人看的句子即可，不要写 JSON。换行直接回车；想省事也可以整段一行。
- 语言代码固定九个：`zh en ja ko pt es fr it ru`。**zh 和 en 必填**，其余缺哪个就回落 `en`，再回落 `zh`。
- 老客户端只读 `notes` 单条字段，所以 `release.ps1` 会自动用它挑一条（中文优先）填进去，旧版本不会看到空白。

## 发版时

仓库里的 `1.6.0/`、`1.6.1/` 是现成的完整示例（九个语言都有），发新版最省事的做法是复制改名：

```powershell
copy release-notes\1.6.0 release-notes\1.7.0
notepad release-notes\1.7.0\zh.txt
notepad release-notes\1.7.0\en.txt
# 发版（自动读目录、写 notes_i18n、跑一致性校验）
powershell -ExecutionPolicy Bypass -File .\release.ps1 -Version 1.7.0
```

没有对应目录、也没有 `-Notes` 时，`release.ps1` 会直接报错退出，不会产出空说明的清单。

`verify.ps1` 会检查：`notes` 非空、`notes_i18n` 只含九个合法语言、`zh`/`en` 都在、没有空值。
