<div align="center">
  <img src="assets/logo.png" width="86" alt="BinTimer アイコン" />

  <h1>BinTimer · ごみ箱定期清掃ツール</h1>

  <b>ごみ箱を決めたタイミングで自動的に空にし、トレイに静かに常駐します。</b>

  <p>
    <a href="../../releases/latest"><img src="https://img.shields.io/badge/Download-Windows-000000?style=for-the-badge&logo=windows&logoColor=white" alt="Download for Windows" /></a>
    <a href="docs/README.md"><img src="https://img.shields.io/badge/Docs-マニュアル-1E90FF?style=for-the-badge" alt="ドキュメント" /></a>
    <a href="https://zaowuhub.com"><img src="https://img.shields.io/badge/Website-zaowuhub.com-1E90FF?style=for-the-badge" alt="サイト zaowuhub.com" /></a>
    <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-3DA639?style=for-the-badge" alt="License MIT" /></a>
  </p>

  <p><a href="README.md">简体中文</a>·<a href="README.en.md">English</a>·<b>日本語</b>·<a href="README.ko.md">한국어</a>·<a href="README.pt.md">Português</a>·<a href="README.es.md">Español</a>·<a href="README.fr.md">Français</a>·<a href="README.it.md">Italiano</a>·<a href="README.ru.md">Русский</a></p>

  <sub><a href="https://zaowuhub.com">zaowuhub</a> 製 · デスクトップ整理パネルと同じ作者</sub>
</div>

---

## 概要

**BinTimer（ごみ箱定期清掃ツール）** は Windows システムトレイに常駐する軽量ツールです。設定したルールに従ってごみ箱を自動で空にし、条件に達すると清掃して、清掃時刻と容量を記録します。普段はトレイで静かに待機し、広告のポップアップ、ディスク全体のスキャン、バックグラウンドサービスはありません。

二つのよくある悩みを解決します。一つは、ごみ箱を長く空にせず、一時ファイルやインストーラー、不要な書類が溜まって C ドライブを知らずに圧迫すること。もう一つは、「ごみ箱を空にする」というちょっとした作業のために、常駐して通知や「深度最適化」を行う重いクリーナーを入れたくないこと。BinTimer はごみ箱だけを見守り、ルールは自分で決め、清掃のたびに追跡できます。

## なぜ必要か

Windows のごみ箱は、手動で「空にする」を押さない限り空になりません。何万もの一時ファイルが C ドライブを少しずつ食い、気づいたときには手遅れです。

市販のクリーニングツールはサービスを入れ、常駐し、ディスクを丸ごとスキャンし、広告を出し、ついでに「最適化」まで勧めてきます。ごみ箱が溜まらなければいいだけなのに、かえって扱いにくいものを手に入れることになります。

BinTimer は一つだけを行います：**ごみ箱を監視し、条件に達したら清掃し、記録を残して、またトレイで静かに待機します。**

- **三本の独立したルール**：容量 ≥ X MB、項目数 ≥ Y 件、前回清掃から Z 時間、いずれかを満たすと発動
- **誤削除保護**：最近 N 時間以内に削除した項目は自動でスキップ。清掃前に実削除時刻を一つずつ読み、保護期内は全体を保留
- **清掃記録を追跡可能**：解放した容量、清掃した項目数、発動したルールを記録し、前回の清掃リストも確認できます
- **ポータブル緑色ソフト**：単一 exe、ダブルクリックで実行、ファイルを削除すればアンインストール。プログラムフォルダへの書き込み・サービス登録はなく、設定とログは `%APPDATA%\BinTimer` に保存
- **待機中のメモリはごくわずか**：巡視後にワーキングセットを解放、実測 0.2 MB まで低下
- **既定でオフライン**：「更新チェック」以外のネットワーク要求はなく、`grep -r "Http\|Socket"` で確認可能。ファイル本体は読まず、ごみ箱のメタデータだけを読みます
- **九種類の界面言語**：中・英・日・韓・葡・西・仏・伊・露をワンクリックで切替、選択は自動で記憶

## スクリーンショット

<p align="center">
  <img src="assets/screenshot-settings-en.png" width="288" alt="設定画面（英語）" />
  &nbsp;&nbsp;
  <img src="assets/screenshot-history-en.png" width="288" alt="清掃履歴（英語）" />
</p>

<p align="center"><sub>設定パネル · 288px 幅</sub>&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;<sub>清掃履歴 · 時刻 / 解放容量 / 件数 / 理由</sub></p>

## できること

| 機能 | 説明 |
| --- | --- |
| 三本の独立したルール | 容量 ≥ X MB、件数 ≥ Y 件、前回清掃から Z 時間、いずれかで発動 |
| 低負荷 | ごみ箱を毎回走査せず、`$Recycle.Bin\<SID>` のタイムスタンスを先に比較、変化があれば集計 |
| 誤削除保護 | 最近 N 時間以内に削除した項目を保護。清掃前に `$I` メタデータの実削除時刻を読み、保護期内はスキップ |
| 追跡可能 | 清掃履歴 + 前回リスト（ファイル名・サイズ・元パス）。`--dry-run` は一覧のみ |
| 失敗の理由を明確化 | 権限拒否 / 使用中 / セキュリティソフトによるブロックを区別し、対策を提示（360、Huorong、Tencent PC Manager、Defender を識別） |
| 管理者権限チャンネル | 通常プロセスの削除がブロックされた場合、昇格プロセスが一度限りの SYSTEM タスクで削除（ドライバ層の阻止を貫通する保証はありません） |
| ポータブル | プログラムフォルダへの書き込み・サービス登録なし。設定とログは `%APPDATA%\BinTimer` |
| オンライン更新 | トレイ右クリック → 更新確認。マルチミラー DL + SHA256 検証 + 自動置換・再起動 |
| トレイ単クリックで開く | トレイアイコンをクリックで設定パネルを表示。最小化ボタン付き、入力は保持 |
| 九か国語 UI | タイトルバーのメニューで中 / 英 / 日 / 韓 / 葡 / 西 / 仏 / 伊 / 露を切替、選択を記憶 |
| 単一インスタンス | 二重起動は即終了、トレイアイコンは一つだけ |

## 3 ステップで開始

1. [Releases](../../releases/latest) から `BinTimer_v1.6.1.0.zip` をダウンロードし、任意の場所に解凍（[直リンク](https://github.com/zaowuhub/BinTimer/releases/download/v1.6.1/BinTimer_v1.6.1.0.zip)）（または [単体 exe](https://github.com/zaowuhub/BinTimer/releases/download/v1.6.1/BinTimer.exe) を直接）
2. `BinTimer.exe` をダブルクリック。トレイに青緑のゴミ箱アイコンが出れば実行中です
3. トレイアイコンを **単クリック**（または右クリック → **設定…**）してルールを調整 → **保存**

新しいバージョンが出たら、トレイ右クリック → **更新を確認…** でワンクリック更新できます。

動作環境：Windows 10 / 11（8.1 可、Win7 は .NET Framework 4.x が必要）。.NET SDK・インストーラは不要で、本体機能はレジストリに書き込みません（任意の「自動起動」のみ `Run` キー、または「管理者としてクリーン」有効時は `BinTimerStartup` タスクを使います）。

## ソースからビルド

.NET Framework 4.x があれば OK（`csc.exe` は Windows 標準搭載）：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

スクリプトはまず `make-icons.ps1` でアイコンを生成（描画ロジックは `tools\LogoGen.cs`）し、`BinTimer.exe` をコンパイルします。

## コマンドライン引数

| 引数 | 機能 |
| --- | --- |
| （なし） | 通常起動、トレイ常駐。単一インスタンス（Mutex）、再起動は即終了 |
| `--dry-run [時間]` | 試運転：削除せず清掃対象を一覧表示 |
| `--sysclean [時間]` | 管理者中間層：一度限りの SYSTEM タスクを登録・実行 |
| `--sysclean-worker [時間]` | SYSTEM 側の実削除（タスクから呼ばれる手動実行非推奨） |
| `--update-check` | 更新確認のみ、ウィンドウなし。結果は `%APPDATA%\BinTimer\update-check.txt` |
| `--update-apply` | サイレント更新：DL → 検証 → 置換 → 再起動、バッチ一括更新向け |
| `--diag` | 診断パッケージをデスクトップに書き出し、パスは debug.log と diagnostics-path.txt に記録（ウィンドウなし） |

## 設定

`%APPDATA%\BinTimer\config.ini` はテキスト編集可能。保存後、次の巡視から反映されます：

```ini
[General]
Enabled=1          ; 自動清掃のマスタースイッチ
Interval=60        ; 巡視間隔（秒）
Notify=1           ; 清掃後のバルーン通知
SystemMode=0       ; 1 = 管理者権限で清掃（都度 UAC 確認）
Auto_Update=1      ; 1 = 起動後 1 日 1 回サイレント更新チェック / 0 = 完全オフライン
Language=zh        ; UI 言語：zh / en / ja / ko / pt / es / fr / it / ru（初回はシステム言語に合わせ、以降は選択を記憶）

[Rules]
Rule_Size=1        ; 容量ルール ON/OFF
Size_MB=1024       ; 閾値（MB）
Rule_Count=1       ; 件数ルール ON/OFF
Count=1000         ; 閾値（件）
Rule_Time=1        ; 時間ルール ON/OFF
Hours=168          ; 閾値（時間）

[Safety]
Keep_Recent=1      ; 最近削除の保護
Keep_Hours=2       ; 保護期間（時間）

[State]
Last_Clean=...     ; 前回清掃時刻（自動書込み）
Last_Update_Check=... ; 前回更新チェック時刻（自動書込み）
```

## オンライン更新の仕組み

サーバーもインストーラもなく、リポジトリ内の `version.json` と、自己書き込みする小さな `.cmd` だけで成り立っています。

<details>
<summary>展開：確認 → DL → 検証 → 自己置換の流れ</summary>

1. **マニフェスト取得**：3 つの URL を順に試し、最初に応答したものを使用（GitHub オリジン → jsDelivr → jsDelivr 予備）
2. **バージョン比較**：マニフェストの `version` が `AssemblyVersion` より大きい場合のみ新版あり
3. **ダウンロード**：`urls` を順に試行、成功したら停止
4. **検証**：DL ファイルの SHA256 を `sha256` と照合、不一致なら破棄（なりすまし・途中切れ対策）
5. **自己置換**：新 exe を `%TEMP%` に書き、`.cmd` を生成。4 秒待機 → `move /y` で上書き（最大 10 回リトライ）→ 再起動 → 自己削除
6. **失敗は非表示**：通信不通・404・検証失敗はログ 1 件のみ、ファイルは変更しません

```json
{
  "version": "1.6.0",
  "date": "2026-12-11",
  "size": 285184,
  "sha256": "10545716…",
  "notes": "what's new, shown in the update dialog (older clients read only this one)",
  "notes_i18n": {
    "zh": "新增 8 种界面语言，标题栏可一键切换",
    "en": "Added 8 UI languages, switchable from the title bar",
    "ja": "UI を 8 言語に拡張、タイトルバーから切り替え可能",
    "ko": "UI 언어 8개 추가, 제목 표시줄에서 전환 가능",
    "pt": "Adicionados 8 idiomas de interface, com troca na barra de título",
    "es": "Añadidos 8 idiomas de interfaz, con cambio desde la barra de título",
    "fr": "8 langues d'interface ajoutées, à basculer depuis la barre de titre",
    "it": "Aggiunte 8 lingue dell'interfaccia, selezionabili dalla barra del titolo",
    "ru": "Добавлены 8 языков интерфейса, переключение из заголовка"
  },
  "urls": [
    "https://cdn.jsdelivr.net/gh/zaowuhub/BinTimer@v1.6.1/dist/BinTimer.bin",
    "https://fastly.jsdelivr.net/gh/zaowuhub/BinTimer@v1.6.1/dist/BinTimer.bin",
    "https://raw.githubusercontent.com/zaowuhub/BinTimer/v1.6.1/dist/BinTimer.bin"
  ]
}
```

`notes_i18n` は UI 言語で選ばれ、無ければ `en` → `zh` → 単一の `notes` の順にフォールバックします。9 つのキーはすべて任意ですが、`zh` と `en` は入れてください（`verify.ps1` が検査します）。

> ミラーには `BinTimer.bin` を配置しています。jsDelivr は `.exe` を配布しないため、同じバイナリの拡張子違いです。SHA256 で内容が同一であることを確認できます。

通信を切りたい場合は `config.ini` で `Auto_Update=0`、またはファイアウォールで `BinTimer.exe` をブロックしてください。更新チェックは常にサイレントで、失敗しても通知せず清掃機能には影響しません。

</details>

## 管理者権限チャンネルが必要な理由

<details>
<summary>展開：セキュリティソフトによるごみ箱削除ブロックの仕組みと対策</summary>

一部のセキュリティソフト（360 の防御 + フィルタドライバを実測）は、**プロセス信頼度**で `$Recycle.Bin` への削除をブロックします。通常プロセス・昇格プロセス、さらに Windows 自身の `SHEmptyRecycleBin` でも「アクセス拒否」となります。

**ただしこの経路は万能ではありません。** 2026 年 12 月に同じマシンで再測定したところ、SYSTEM 権限でも拒否されました（結果ファイルの `Denied=3`、ブロッカーは 360 として記録）。ルールはバージョンごとに変わるため、SYSTEM を通過させる版と通さない版があります。通さない場合は、exe を信頼リストに入れるかごみ箱保護を切る以外に方法はなく、プログラム側は「誰に止められたか」を記録することしかできません。

本プロジェクトの方式（`src\SystemClean.cs`）：

1. 通常プロセスが `runas` で `BinTimer.exe --sysclean` を起動
2. 昇格プロセスが `schtasks` で**一度限り**の SYSTEM タスクを登録
3. SYSTEM プロセスが同じ `RecycleBin.EmptySilent()` で実削除、結果を一時ファイルに返却
4. 終了後すぐタスクを削除。スクリプト・タスクは残しません

代償は権限昇格です。通常権限から起動した場合は清掃ごとに 1 回の UAC 確認が必要ですが、「自動起動」が最高権限のスケジュール タスクに昇格していれば、ログオン時のプロセスがすでに管理者なので確認は出ません。権限をキャンセルすると失敗を記録し 30 分退避し、連続では弾きません。

</details>

## ディレクトリ構成

<details>
<summary>展開：リポジトリ構成（C#、1 ファイル 1 責務）</summary>

```
BinTimer/
├─ src/                  # 全ソース、1 ファイル 1 責務
│  ├─ Program.cs         # 入口 + 引数ディスパッチ + 単一インスタンス
│  ├─ TrayContext.cs     # トレイ・巡視タイマ・判定・清掃フロー
│  ├─ RecycleBin.cs      # ごみ箱クエリ / 削除 / 保護期 / リスト
│  ├─ SystemClean.cs     # SYSTEM チャンネル
│  ├─ Update.cs          # オンライン更新
│  ├─ SettingsForm.cs    # 設定パネル（288px）
│  ├─ HistoryForm.cs     # 履歴ウィンドウ
│  ├─ Ui.cs              # PS 風配色と自描画コントロール
│  ├─ Config.cs          # config.ini 読み書き
│  ├─ History.cs         # history.log 読み書き
│  ├─ AutoStart.cs       # 自動起動（HKCU Run）
│  ├─ Lang.cs            # 9 言語 UI 文字列テーブル
│  └─ ...
├─ assets/               # 静的リソース
├─ docs/                 # 言語別インデックス + 詳細マニュアル（中国語）
├─ build.ps1 / release.ps1 / make-icons.ps1
├─ version.json          # 更新マニフェスト（自動生成）
├─ tests/BinTimer.Tests/   # 純ロジックの単体テスト（dotnet test：解析／設定／履歴／言語）
├─ release-notes/<ver>/    # 版ごとの 9 言語の更新説明（release.ps1 が notes_i18n に書き込む）
├─ verify.ps1              # リリース整合性チェック（マニフェスト・ミラー・言語キー・README リンク）
├─ CONTRIBUTING.md         # コントリビュートとリリースの手引き
├─ .github/workflows/      # CI：push でビルド／テスト／自己チェック、タグで Release 公開
└─ LICENSE
```

</details>

## よくある質問

**まだ使うファイルを消しませんか？**
直後に削除した項目は自動で消しません。既定で直近 2 時間を保護し、期間は調整可。清掃前に `$I` の実削除時刻を読み、保護期間内はスキップします。

**通信してデータをアップロードしますか？**
アップロードは一切ありません。ネットワークを使うのは更新チェック（数百バイトの `version.json` 取得、必要なら新 exe を DL）だけで、テレメトリやユーザーデータは含みません。`Auto_Update=0` で完全に切れます。

**ファイル内容を読みますか？**
読みません。ごみ箱フォルダのメタデータ（削除時刻・元パス・サイズ・ファイル名）だけを読み、本体は開きません。

**清掃が失敗するのはなぜですか？**
権限拒否・使用中・セキュリティソフトによるブロックの 3 種類が代表的です。どの理由かを明記し対策を提示します。進展がなければ自動で一時停止し、空回りしません。

**exe を移動したら再設定が必要ですか？**
設定は `%APPDATA%\BinTimer` にありユーザーに追随するので、exe の移動は影響しません。自動起動も失われません。実現方法は 2 通りあります：既定ではレジストリの `Run` キーに書き込みます。「管理者としてクリーン」を有効にすると、ログオン時に起動するスケジュール タスク（`BinTimerStartup`、最高権限で実行）に切り替わります。これによりログオン時のプロセスがすでに管理者権限となり、自動クリーンで毎回 UAC の確認が出ることはありません。いずれの方法でも、記録されたパスが古ければ次回起動時に現在の exe へ書き換えます（`debug.log` に `autostart path repaired` または `autostart migrated to scheduled task` の 1 行が残ります）。

**「不明な発行元」と表示される／SmartScreen で止められるのは危険だから？**
いいえ。個人のオープンソースプロジェクトでコード署名証明書を購入していないため（無料ツールの利用者に負担をかける理由がありません）、未署名の exe には Windows が必ずこの警告を出します。確認したい場合は、[Releases](../../releases/latest) またはリポジトリ直下の [`version.json`](version.json) にある `sha256` と、次のコマンドの結果を見比べてください。

```powershell
(Get-FileHash .\BinTimer.exe -Algorithm SHA256).Hash.ToLower()
```

一致すれば転送中に改変されていません。「詳細情報 → 実行」で起動できます。

## 既知の制限

- ローカル接続ドライブの `$Recycle.Bin` のみ対応。占有中のファイルはスキップされ、再起動後に清掃されることが多いです
- より高い権限が必要な項目は、管理者モード ON 時以外は昇格せずスキップします
- 保護期は `$I` メタデータに依存します。`$I` のペアがない「半削除」残骸は時刻が読めず、清掃可能として扱われます
- UI は固定ピクセル描画で、モニターごとのスケーリングには未対応です。表示スケール 125%/150% でもレイアウトは崩れませんが、100% のサイズで描画されるため小さく見えます

## 更新履歴

- **v1.6.1** — 修正：ブロックされた清掃を成功と誤報告、タイムスタンプずれで更新チェックが永久停止、9 言語の文字切れ。高 DPI 対応、管理者モードの自動起動を最高権限タスクに変更（毎回の UAC が不要）、ごみ箱メタデータ欠如時は保護
- **v1.6.0** — 8 言語を追加（日 / 韓 / 葡 / 西 / 仏 / 伊 / 露）。タイトルバー言語メニュー。README を言語別ファイルに分割
- **v1.5.1** — パネル微調整：間隔ラベルの左揃え、UAC 注釈と下部ステータスバーを非表示、管理者清掃の名称変更、保存トーストで窓を閉じない
- **v1.5.0** — トレイ単クリックで開く、最小化ボタン、中英バイリンガル UI
- **v1.4.0** — オンライン更新（マルチミラー・SHA256・自己置換再起動）
- **v1.3.0** — 初回オープンソース版：三本ルール・保護期・リスト・`--dry-run`・管理者チャンネル

## 作者について

BinTimer は **[zaowuhub](https://zaowuhub.com)** 製の小ツールです。

zaowuhub は Windows 向けデスクトップ整理パネル。散らばったアイコンをグループ化し、端に自動隠し、画面端に触れると呼び出せます。SHA256 を自動検証するアプリ市場付き。サービス・ドライバ不使用、データはローカルのみ。

- 🌐 サイト：**[zaowuhub.com](https://zaowuhub.com)**
- 💬 質問・要望は [Issue](../../issues) へ

## 免責事項

ごみ箱の空化は**復元不能**な操作です。既定で 2 時間の保護期を有効にし、初回実行で既存のごみ箱は空にしませんが、リスクは自己判断し、重要なデータは事前にバックアップしてください。本ソフトの使用によるデータ損失について作者は責任を負いません。

## License

[MIT](LICENSE) © 2026 [zaowuhub](https://zaowuhub.com)
