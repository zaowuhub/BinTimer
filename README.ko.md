<div align="center">
  <img src="assets/logo.png" width="86" alt="BinTimer 아이콘" />

  <h1>BinTimer · 휴지통 예약 청소 도구</h1>

  <b>휴지통을 정해진 시점에 자동으로 비우고, 트레이에 조용히 상주합니다.</b>

  <p>
    <a href="../../releases/latest"><img src="https://img.shields.io/badge/Download-Windows-000000?style=for-the-badge&logo=windows&logoColor=white" alt="Download for Windows" /></a>
    <a href="docs/README.md"><img src="https://img.shields.io/badge/Docs-매뉴얼-1E90FF?style=for-the-badge" alt="문서" /></a>
    <a href="https://zaowuhub.com"><img src="https://img.shields.io/badge/Website-zaowuhub.com-1E90FF?style=for-the-badge" alt="웹사이트 zaowuhub.com" /></a>
    <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-3DA639?style=for-the-badge" alt="License MIT" /></a>
  </p>

  <p><a href="README.md">简体中文</a>·<a href="README.en.md">English</a>·<a href="README.ja.md">日本語</a>·<b>한국어</b>·<a href="README.pt.md">Português</a>·<a href="README.es.md">Español</a>·<a href="README.fr.md">Français</a>·<a href="README.it.md">Italiano</a>·<a href="README.ru.md">Русский</a></p>

  <sub><a href="https://zaowuhub.com">zaowuhub</a> 제작 · 데스크톱 정리 패널과 같은 작성자</sub>
</div>

---

## 개요

**BinTimer（휴지통 예약 청소 도구）**는 Windows 시스템 트레이에 상주하는 경량 도구입니다. 설정한 규칙에 따라 휴지통을 자동으로 비우고, 조건을 만족하면 정리하며 정리 시각과 용량을 기록합니다. 평소 트레이에서 조용히 대기하며, 광고 팝업, 디스크 전체 스캔, 백그라운드 서비스가 없습니다.

두 가지 흔한 고민을 해결합니다. 하나는 휴지통을 오래 비우지 않아 임시 파일, 설치 패키지, 버린 문서가 쌓이며 C 드라이브를 조용히 차지하는 것이고, 다른 하나는 '휴지통 비우기' 같은 작은 일 때문에 상주하며 알림과 '심층 최적화'를 하는 무거운 정리 소프트웨어를 다시 설치하고 싶지 않다는 것입니다. BinTimer는 휴지통만 감시하고 규칙은 직접 정하며, 정리할 때마다 추적할 수 있습니다.

## 왜 필요한가

Windows 휴지통은 수동으로 '비우기'를 누르지 않으면 비워지지 않습니다. 수십만 개의 임시 파일이 C 드라이브를 조금씩 잠식하고, 뒤늦게 발견하면 이미 늦습니다.

대부분의 정리 소프트웨어는 서비스를 설치하고 상주하며 디스크를 전부 스캔하고 광고를 띄우고 '최적화'까지 권합니다. 휴지통만 안 쌓이면 되는데, 오히려 다루기 어려운 것을 얻게 됩니다.

BinTimer은 한 가지 일만 합니다. **휴지통을 감시하다가 조건에 도달하면 정리하고 기록을 남긴 뒤, 트레이에서 조용히 대기합니다.**

- **세 가지 독립 규칙**：용량 ≥ X MB, 항목 수 ≥ Y 개, 마지막 정리 후 Z 시간, 하나라도 만족하면 발동
- **실수 삭제 보호**：최근 N 시간 내 삭제한 파일을 자동으로 건너뜀. 정리 전 실제 삭제 시각을 하나씩 읽어 보호 기간 내 항목은 통째로 보존
- **정리 기록 추적 가능**：해제한 공간, 지운 항목 수, 발동한 규칙을 기록하며 이전 정리 목록도 확인 가능
- **녹색 휴대용**：하나의 exe, 더블 클릭 실행, 파일 삭제 시 설치 해제. 프로그램 폴더 기록·서비스 설치 없음, 설정과 로그는 `%APPDATA%\BinTimer`
- **유휴 시 거의 메모리 없음**：점검 후 작업 집합을 해제, 실측 0.2 MB까지 절감
- **기본 오프라인**：'업데이트 확인' 외 네트워크 요청 없음, `grep -r "Http\|Socket"` 으로 직접 확인 가능. 파일 내용을 읽지 않고 휴지통 메타데이터만 읽음
- **아홉 가지 인터페이스 언어**：중·영·일·한·포·스·불·이·러 한 번에 전환, 선택 자동 기억

## 스크린샷

<p align="center">
  <img src="assets/screenshot-settings-en.png" width="288" alt="설정 화면(영어)" />
  &nbsp;&nbsp;
  <img src="assets/screenshot-history-en.png" width="288" alt="정리 기록(영어)" />
</p>

<p align="center"><sub>설정 패널 · 288px 폭</sub>&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;<sub>정리 기록 · 시간 / 해제 공간 / 개수 / 사유</sub></p>

## 기능

| 기능 | 설명 |
| --- | --- |
| 세 가지 독립 규칙 | 용량 ≥ X MB, 개수 ≥ Y 개, 마지막 정리 후 Z 시간, 하나라도 충족하면 실행 |
| 낮은 부하 | 휴지통을 매번 순회하지 않고 `$Recycle.Bin\<SID>` 타임스탬프를 먼저 비교, 변화가 있을 때만 집계 |
| 실수 삭제 보호 | 최근 N 시간 내 삭제한 항목을 보호. 정리 전 `$I` 메타데이터의 실제 삭제 시각을 읽어 보호 기간 내 건너뜀 |
| 추적 가능 | 정리 기록 + 마지막 목록(파일명·크기·원래 경로). `--dry-run`은 목록만 표시 |
| 실패 사유 명확화 | 권한 거부 / 사용 중 / 보안 소프트웨어 차단을 구분하고 대책 제시(360, 화룡, 텐센트 관리자, Defender 식별) |
| 관리자 권한 채널 | 일반 프로세스 삭제가 차단되면, 상승 프로세스가 일회성 SYSTEM 작업으로 삭제（드라이버 수준 차단을 우회한다고 보장하지 않습니다） |
| 포터블 | 프로그램 폴더 쓰기·서비스 등록 없음. 설정과 로그는 `%APPDATA%\BinTimer` |
| 온라인 업데이트 | 트레이 우클릭 → 업데이트 확인. 다중 미러 다운로드 + SHA256 검증 + 자동 교체·재시작 |
| 트레이 클릭 한 번으로 열기 | 트레이 아이콘 클릭으로 패널 표시. 최소화 버튼 포함, 입력 내용 유지 |
| 9개 언어 UI | 제목 표시줄 메뉴로 중/영/일/한/포/스/불/이/러시아어 전환, 선택 기억 |
| 단일 인스턴스 | 중복 실행은 바로 종료, 트레이 아이콘은 하나만 표시 |

## 3단계 시작

1. [Releases](../../releases/latest)에서 `BinTimer_v1.6.1.0.zip`을 다운로드해 임의 폴더에 압축 해제([직링크](https://github.com/zaowuhub/BinTimer/releases/download/v1.6.1/BinTimer_v1.6.1.0.zip))（또는 [단일 exe](https://github.com/zaowuhub/BinTimer/releases/download/v1.6.1/BinTimer.exe) 직접 받기）
2. `BinTimer.exe`를 더블 클릭. 트레이에 청록색 휴지통 아이콘이 보이면 실행 중입니다
3. 트레이 아이콘을 **클릭**(또는 우클릭 → **설정…**)해 규칙을 조정 → **저장**

새 버전이 나오면 트레이 우클릭 → **업데이트 확인…**으로 한 번에 업그레이드할 수 있습니다.

요구 사항: Windows 10 / 11(8.1 가능, Win7은 .NET Framework 4.x 필요). .NET SDK, 설치 프로그램은 필요 없고, 본체 기능은 레지스트리에 쓰지 않습니다(선택 사항인 "자동 시작"만 `Run` 키 또는 "관리자 권한으로 정리" 사용 시 `BinTimerStartup` 예약 작업을 사용합니다).

## 소스에서 빌드

.NET Framework 4.x만 있으면 됩니다(`csc.exe`는 Windows 기본 포함):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

스크립트는 먼저 `make-icons.ps1`로 아이콘을 생성(그리기 로직은 `tools\LogoGen.cs`)한 뒤 `BinTimer.exe`를 컴파일합니다.

## 명령줄 인수

| 인수 | 기능 |
| --- | --- |
| (없음) | 정상 시작, 트레이 상주. 단일 인스턴스(Mutex), 중복 시작은 바로 종료 |
| `--dry-run [시간]` | 시험 실행: 삭제하지 않고 정리 대상만 나열 |
| `--sysclean [시간]` | 관리자 중간 계층: 일회성 SYSTEM 작업 등록·실행 |
| `--sysclean-worker [시간]` | SYSTEM 측 실제 삭제(작업에서 호출, 수동 실행 권장하지 않음) |
| `--update-check` | 업데이트만 확인, 창 없음. 결과는 `%APPDATA%\BinTimer\update-check.txt` |
| `--update-apply` | 자동 업데이트: 다운로드 → 검증 → 교체 → 재시작, 일괄 업그레이드용 |
| `--diag` | 진단 패키지를 바탕 화면에 내보내고 경로는 debug.log 와 diagnostics-path.txt 에 기록 (창 없음) |

## 설정

`%APPDATA%\BinTimer\config.ini`는 텍스트로 직접 편집 가능. 저장 후 다음 점검부터 적용됩니다:

```ini
[General]
Enabled=1          ; 자동 정리 마스터 스위치
Interval=60        ; 점검 간격(초)
Notify=1           ; 정리 후 알림풍선
SystemMode=0       ; 1 = 관리자 권한으로 정리(매번 권한 확인)
Auto_Update=1      ; 1 = 시작 후 하루 한 번 자동 업데이트 확인 / 0 = 완전 오프라인
Language=zh        ; UI 언어: zh / en / ja / ko / pt / es / fr / it / ru (첫 실행은 시스템 언어를 따르고, 이후에는 선택을 기억)

[Rules]
Rule_Size=1        ; 용량 규칙 ON/OFF
Size_MB=1024       ; 임계값(MB)
Rule_Count=1       ; 개수 규칙 ON/OFF
Count=1000         ; 임계값(개)
Rule_Time=1        ; 시간 규칙 ON/OFF
Hours=168          ; 임계값(시간)

[Safety]
Keep_Recent=1      ; 최근 삭제 보호
Keep_Hours=2       ; 보호 기간(시간)

[State]
Last_Clean=...     ; 마지막 정리 시각(자동 기록)
Last_Update_Check=... ; 마지막 업데이트 확인 시각(자동 기록)
```

## 온라인 업데이트 방식

서버도 설치 프로그램도 없고, 저장소의 `version.json`과 스스로 쓰는 작은 `.cmd`만으로 이뤄집니다.

<details>
<summary>펼치기: 확인 → 다운로드 → 검증 → 자체 교체 흐름</summary>

1. **매니페스트 조회**: URL 3개를 순서대로 시도하고 처음 응답한 것을 사용합니다 (GitHub 원본 → jsDelivr → jsDelivr 예비)
2. **버전 비교**: 목록의 `version`이 `AssemblyVersion`보다 클 때만 새 버전으로 간주
3. **다운로드**: `urls`를 순서대로 시도, 성공하면 중단
4. **검증**: 다운로드 파일의 SHA256을 `sha256`과 비교, 불일치 시 폐기(탈취·중간 절단 방지)
5. **자체 교체**: 새 exe를 `%TEMP%`에 쓰고 `.cmd` 생성. 4초 대기 → `move /y`로 덮어쓰기(최대 10회 재시도) → 재시작 → 자기 삭제
6. **실패 시 방해 없음**: 네트워크 불통·404·검증 실패는 로그 한 줄만 남기고 파일을 바꾸지 않음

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

`notes_i18n` 은 UI 언어로 선택되며, 없으면 `en` → `zh` → 단일 `notes` 순으로 대체됩니다. 9개 키는 모두 선택 사항이지만 `zh` 와 `en` 은 넣어 주세요(`verify.ps1` 이 검사합니다).

> 미러에는 `BinTimer.bin`을 둡니다. jsDelivr이 `.exe`를 배포하지 않아 같은 바이너리의 확장자만 바꾼 것으로, SHA256으로 내용이 동일함을 확인할 수 있습니다.

네트워크를 끄려면 `config.ini`에서 `Auto_Update=0`으로 하거나 방화벽에서 `BinTimer.exe`를 차단하세요. 업데이트 확인은 항상 조용히 진행되며 실패해도 알림이 없고 정리 기능에 영향을 주지 않습니다.

</details>

## 관리자 권한 채널이 필요한 이유

<details>
<summary>펼치기: 보안 소프트웨어의 휴지통 삭제 차단 원리와 대책</summary>

일부 보안 소프트웨어(360 능동 방어 + 필터 드라이버 실측)는 **프로세스 신뢰도** 기준으로 `$Recycle.Bin` 삭제를 차단합니다. 일반 프로세스, 관리자 프로세스, 심지어 Windows 자체 `SHEmptyRecycleBin`도 '접근 거부'를 받습니다.

**이 경로가 항상 통하는 것은 아닙니다.** 2026년 12월 같은 PC에서 다시 측정한 결과 SYSTEM 신원도 거부되었습니다(결과 파일의 `Denied=3`, 차단자는 360으로 기록). 규칙이 버전마다 달라 SYSTEM을 통과시키는 빌드도 있고 아닌 빌드도 있습니다. 통과하지 않을 때는 exe를 신뢰 목록에 넣거나 휴지통 보호를 끄는 방법밖에 없으며, 프로그램은 "누가 막았는지"를 기록할 수만 있습니다.

이 프로젝트의 방식(`src\SystemClean.cs`):

1. 일반 프로세스가 `runas`로 `BinTimer.exe --sysclean` 실행
2. 상승 프로세스가 `schtasks`로**일회성** SYSTEM 작업 등록
3. SYSTEM worker가 동일한 `RecycleBin.EmptySilent()`로 실제 삭제, 결과를 임시 파일로 반환
4. 종료 후 즉시 작업을 해제. 스크립트·작업을 남기지 않음

대가는 권한 상승입니다. 일반 권한으로 시작하면 정리할 때마다 UAC 확인이 필요하지만, "자동 시작"이 최고 권한 예약 작업으로 승격되어 있으면 로그온 시 프로세스가 이미 관리자이므로 확인 창이 뜨지 않습니다. 권한을 취소하면 실패를 기록하고 30분간 대기하며 반복해서 팝업하지 않습니다.

</details>

## 디렉터리 구조

<details>
<summary>펼치기: 저장소 구조(C#, 파일당 단일 책임)</summary>

```
BinTimer/
├─ src/                  # 전체 소스, 파일당 단일 책임
│  ├─ Program.cs         # 입구 + 인수 분배 + 단일 인스턴스
│  ├─ TrayContext.cs     # 트레이·점검 타이머·판정·정리 흐름
│  ├─ RecycleBin.cs      # 휴지통 조회 / 삭제 / 보호 기간 / 목록
│  ├─ SystemClean.cs     # SYSTEM 채널
│  ├─ Update.cs          # 온라인 업데이트
│  ├─ SettingsForm.cs    # 설정 패널(288px)
│  ├─ HistoryForm.cs     # 기록 창
│  ├─ Ui.cs              # PS 스타일 색상과 자체 그리기 컨트롤
│  ├─ Config.cs          # config.ini 읽기/쓰기
│  ├─ History.cs         # history.log 읽기/쓰기
│  ├─ AutoStart.cs       # 시작 프로그램(HKCU Run)
│  ├─ Lang.cs            # 9개 언어 UI 문구표
│  └─ ...
├─ assets/               # 정적 자산
├─ docs/                 # 언어별 색인 + 상세 매뉴얼(중국어)
├─ build.ps1 / release.ps1 / make-icons.ps1
├─ version.json          # 업데이트 목록(자동 생성)
├─ tests/BinTimer.Tests/   # 순수 로직 단위 테스트 (dotnet test: 파싱 / 설정 / 기록 / 언어)
├─ release-notes/<ver>/    # 버전별 9개 언어 업데이트 설명 (release.ps1이 notes_i18n에 기록)
├─ verify.ps1              # 릴리스 일관성 검사 (매니페스트 · 미러 · 언어 키 · README 링크)
├─ CONTRIBUTING.md         # 기여 및 릴리스 안내
├─ .github/workflows/      # CI: push 시 빌드/테스트/검사, 태그 시 Release 게시
└─ LICENSE
```

</details>

## 자주 묻는 질문

**쓸 파일을 지우지 않나요?**
방금 삭제한 항목은 자동으로 지우지 않습니다. 기본적으로 최근 2시간을 보호하며 기간은 조절 가능합니다. 정리 전 `$I`의 실제 삭제 시각을 읽어 보호 기간 내 항목을 건너뜁니다.

**몰래 네트워크에 연결해 데이터를 업로드하나요?**
업로드는 전혀 없습니다. 네트워크를 쓰는 건 업데이트 확인(수백 바이트의 `version.json`을 받고 필요 시 새 exe 다운로드)뿐이며 원격 분석이나 사용자 데이터는 실어 보내지 않습니다. `Auto_Update=0`으로 완전히 끌 수 있습니다.

**파일 내용을 읽나요?**
읽지 않습니다. 휴지통 폴더의 메타데이터(삭제 시각·원래 경로·크기·파일명)만 읽고 본문은 열지 않습니다.

**왜 정리가 실패할 때가 있나요?**
권한 거부·파일 사용 중·보안 소프트웨어 차단이 대표적입니다. 어떤 사유인지 명시하고 대책을 제시합니다. 진전이 없으면 자동으로 일시 정지하며 빈 회전하지 않습니다.

**exe를 옮기면 다시 설정해야 하나요?**
설정은 `%APPDATA%\BinTimer`에 있어 사용자를 따라다니므로 exe 이동은 영향을 주지 않습니다. 자동 시작도 유지되며 방식은 두 가지입니다. 기본은 레지스트리 `Run` 키에 기록하고, "관리자 권한으로 정리"를 켜면 로그온 시 실행되는 예약 작업(`BinTimerStartup`, 최고 권한 실행)으로 전환합니다. 그러면 로그온 시 시작되는 프로세스가 이미 관리자 권한이라 자동 정리 때마다 UAC 확인 창이 뜨지 않습니다. 어느 방식이든 기록된 경로가 오래되면 다음 실행 때 현재 exe 로 고쳐 씁니다(`debug.log` 에 `autostart path repaired` 또는 `autostart migrated to scheduled task` 한 줄 기록).

**「알 수 없는 게시자」라고 나오거나 SmartScreen 이 막는 것은 위험해서인가요?**
아닙니다. 개인 오픈소스 프로젝트라 코드 서명 인증서를 구매하지 않았고(무료 도구 사용자에게 비용을 떠넘길 이유가 없습니다), 서명되지 않은 exe 에는 Windows 가 항상 이 경고를 표시합니다. 확인하려면 [Releases](../../releases/latest) 또는 저장소 루트의 [`version.json`](version.json) 에 있는 `sha256` 과 아래 명령 결과를 비교하세요.

```powershell
(Get-FileHash .\BinTimer.exe -Algorithm SHA256).Hash.ToLower()
```

값이 같으면 전송 중에 변경되지 않았습니다. 「추가 정보 → 실행」으로 시작하면 됩니다.

## 알려진 제한

- 로컬 접근 드라이브의 `$Recycle.Bin`만 처리합니다. 독점 잠금 파일은 건너뛰며 재부팅 후 정리되는 경우가 많습니다
- 더 높은 권한이 필요한 항목은 관리자 모드를 켠 경우가 아니면 상승 없이 건너뜁니다
- 보호 기간은 휴지통 자체의 `$I` 메타데이터에 의존합니다. `$I` 짝이 없는 '반삭제' 잔류물은 시각을 읽을 수 없어 정리 가능으로 처리됩니다
- UI는 고정 픽셀로 직접 그리며 모니터별 배율을 지원하지 않습니다. 125%/150% 배율에서도 레이아웃은 틀어지지 않지만 100% 크기로 그려져 작게 보입니다

## 업데이트 기록

- **v1.6.1** — 수정: 차단된 정리를 성공으로 잘못 보고, 타임스탬프 드리프트로 업데이트 확인 영구 중단, 9개 언어 텍스트 잘림. 고 DPI 대응, 관리자 모드 자동 시작을 최고 권한 작업으로 변경(매번 UAC 없음), 휴지통 메타데이터 없으면 보호
- **v1.6.0** — 8개 언어 추가(일/한/포/스/불/이/러시아어). 제목 표시줄 언어 메뉴. README를 언어별 파일로 분리
- **v1.5.1** — 패널 미세 조정: 간격 라벨 좌측 정렬, UAC 주석과 하단 상태 표시줄 숨김, 관리자 정리 이름 변경, 저장 토스트로 창을 닫지 않음
- **v1.5.0** — 트레이 클릭 한 번으로 열기, 최소화 버튼, 한영 바이링귀얼 UI
- **v1.4.0** — 온라인 업데이트(다중 미러·SHA256·자체 교체 재시작)
- **v1.3.0** — 첫 오픈소스 버전: 세 규칙·보호 기간·목록·`--dry-run`·관리자 채널

## 작성자

BinTimer은 **[zaowuhub](https://zaowuhub.com)**의 작은 도구입니다.

zaowuhub은 Windows 데스크톱 정리 패널입니다. 흩어진 아이콘을 그룹으로 묶고 가장자리에 자동 숨김, 화면 가장자리를 건드리면 호출됩니다. SHA256을 자동 검증하는 앱 마켓 포함. 서비스·드라이버 불사용, 데이터는 로컬에만 보관합니다.

- 🌐 웹사이트: **[zaowuhub.com](https://zaowuhub.com)**
- 💬 질문·기능 요청은 [Issue](../../issues)

## 면책 조항

휴지통 비우기는 **복구 불가능**한 작업입니다. 기본적으로 2시간 보호 기간을 켜두고 처음 실행 시 기존 휴지통을 비우지 않지만, 위험은 직접 판단하고 중요한 데이터는 먼저 백업하세요. 본 소프트웨어 사용으로 인한 데이터 손실에 대해 작성자는 책임을 지지 않습니다.

## License

[MIT](LICENSE) © 2026 [zaowuhub](https://zaowuhub.com)
