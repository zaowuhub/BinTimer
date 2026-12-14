<div align="center">
  <img src="assets/logo.png" width="86" alt="Icona BinTimer" />

  <h1>BinTimer · Pulizia pianificata del Cestino</h1>

  <b>Svuota il Cestino al momento giusto, discreto nella barra delle applicazioni.</b>

  <p>
    <a href="../../releases/latest"><img src="https://img.shields.io/badge/Download-Windows-000000?style=for-the-badge&logo=windows&logoColor=white" alt="Scarica per Windows" /></a>
    <a href="docs/README.md"><img src="https://img.shields.io/badge/Docs-Manuale-1E90FF?style=for-the-badge" alt="Documentazione" /></a>
    <a href="https://zaowuhub.com"><img src="https://img.shields.io/badge/Website-zaowuhub.com-1E90FF?style=for-the-badge" alt="Sito zaowuhub.com" /></a>
    <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-3DA639?style=for-the-badge" alt="License MIT" /></a>
  </p>

  <p><a href="README.md">简体中文</a>·<a href="README.en.md">English</a>·<a href="README.ja.md">日本語</a>·<a href="README.ko.md">한국어</a>·<a href="README.pt.md">Português</a>·<a href="README.es.md">Español</a>·<a href="README.fr.md">Français</a>·<b>Italiano</b>·<a href="README.ru.md">Русский</a></p>

  <sub>Realizzato da <a href="https://zaowuhub.com">zaowuhub</a> · stesso autore del pannello di organizzazione del desktop</sub>
</div>

---

## Panoramica

**BinTimer (Pulizia pianificata del Cestino)** è un'utilità leggera residente nella barra delle applicazioni di Windows. Svuota il Cestino automaticamente secondo le regole che imposti, pulisce quando una regola è raggiunta e registra ora e volume della pulizia. Di giorno resta discreto nella barra: senza pubblicità, senza scansione dell'intero disco, senza servizio in background.

Risolve due fastidi comuni: uno è il Cestino che si accumula con file temporanei, installer e documenti scartati che occupano silenziosamente il disco C:; l'altro è non voler installare un pulitore pesante, residente, con notifiche e "ottimizzazione profonda", solo per svuotare il Cestino. BinTimer vigila solo il Cestino, le regole sono tue e ogni pulizia è tracciabile.

## Perché esiste

Il Cestino di Windows si svuota solo quando lo fai tu. Così decine di migliaia di file temporanei divorano poco a poco il disco C:, e quando te ne accorgi è già tardi.

La maggior parte dei programmi di pulizia installa un servizio, resta residente, scansiona tutto il disco, mostra pubblicità e propone una "ottimizzazione profonda". Volevi solo che il Cestino non si accumulasse, e ti ritrovi qualcosa di ancora più difficile da gestire.

BinTimer fa una sola cosa: **sorveglia il Cestino, pulisce quando una regola è raggiunta, registra l'operazione, poi resta discreto nella barra delle applicazioni.**

- **Tre regole indipendenti**：dimensione ≥ X MB, elementi ≥ Y, età ≥ Z ore; una qualsiasi attiva la pulizia
- **Protezione contro la cancellazione accidentale**：gli elementi cancellati nelle ultime N ore vengono saltati; prima della pulizia legge l'orario reale di cancellazione di ciascuno e conserva integri quelli nel periodo di protezione
- **Cronologia tracciabile**：spazio liberato, elementi rimossi e regola attivata vengono registrati, con l'elenco dell'ultima pulizia consultabile
- **Portatile e leggero**：un exe, si apre con doppio clic; si disinstalla cancellando il file; nessuna scrittura nella cartella programma, nessun servizio; config e log in `%APPDATA%\BinTimer`
- **Memoria quasi nulla a riposo**：il working set viene rilasciato dopo ogni passaggio (misurato a 0,2 MB)
- **Offline di default**：nessuna rete tranne il controllo aggiornamenti; verifica con `grep -r "Http\|Socket"`; non legge il contenuto dei file, solo i metadati del Cestino
- **Nove lingue di interfaccia**：cinese, inglese, giapponese, coreano, portoghese, spagnolo, francese, italiano e russo, cambio con un clic e scelta memorizzata

## Screenshot

<p align="center">
  <img src="assets/screenshot-settings-en.png" width="288" alt="Impostazioni (inglese)" />
  &nbsp;&nbsp;
  <img src="assets/screenshot-history-en.png" width="288" alt="Cronologia (inglese)" />
</p>

<p align="center"><sub>Pannello impostazioni · 288px</sub>&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;<sub>Cronologia · data / spazio liberato / elementi / motivo</sub></p>

## Cosa fa

| Funzione | Dettaglio |
| --- | --- |
| Tre regole indipendenti | Dimensione ≥ X MB, elementi ≥ Y, età ≥ Z ore; una qualsiasi attiva la pulizia |
| Bassissimo consumo | Non scandaglia il Cestino a ogni passaggio; confronta prima le marche temporali di `$Recycle.Bin\<SID>` e conta solo se c'è stato un cambiamento |
| Protezione anti-cancellazione | Gli elementi eliminati nelle ultime N ore vengono saltati; l'orario reale è letto dai metadati `$I` |
| Tracciabile | Cronologia + ultima lista (nome, dimensione, percorso originale); `--dry-run` elenca senza cancellare |
| Errori chiari | Distingue permesso negato / file in uso / blocco antivirus (360, Huorong, Tencent, Defender) |
| Pulizia elevata opzionale | Se un antivirus blocca il processo normale, un'attività SYSTEM elevata e singola esegue la cancellazione (non garantisce di aggirare il blocco a livello driver) |
| Portatile | Nessuna scrittura nella cartella del programma, nessun servizio; config e log in `%APPDATA%\BinTimer` |
| Aggiornamento in linea | Clic destro sull'icona → controlla aggiornamenti: specchi multipli, SHA256, auto-sostituzione e riavvio |
| Apertura con un clic | Un clic sull'icona apre il pannello; pulsante di riduzione, la digitazione viene conservata |
| Nove lingue | Cambia cinese, inglese, giapponese, coreano, portoghese, spagnolo, francese, italiano e russo dal menu della barra del titolo; la scelta viene ricordata |
| Istanza singola | Riaprire l'app la chiude; nessuna icona duplicata |

## In tre passaggi

1. Scarica `BinTimer_v1.6.1.0.zip` da [Releases](../../releases/latest) ed estrai dove vuoi ([link diretto](https://github.com/zaowuhub/BinTimer/releases/download/v1.6.1/BinTimer_v1.6.1.0.zip)) (oppure l'[exe singolo](https://github.com/zaowuhub/BinTimer/releases/download/v1.6.1/BinTimer.exe))
2. Doppio clic su `BinTimer.exe`; l'icona verde-blu del Cestino appare nella barra delle applicazioni
3. **Clic** sull'icona (o clic destro → **Impostazioni**), regola le regole e **Salva**

Quando c'è una versione nuova, clic destro sull'icona → **Controlla aggiornamenti…** per aggiornare in un clic.

Requisiti: Windows 10 / 11 (8.1 funziona; Win7 richiede .NET Framework 4.x). Nessun SDK .NET, nessun installer; la funzione principale non scrive nel registro (solo l'opzionale "Avvia con Windows" scrive la chiave `Run`, oppure usa l'attività `BinTimerStartup` quando "Pulisci come amministratore" è attivo).

## Compilare dal codice

Basta .NET Framework 4.x (`csc.exe` è incluso in Windows):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

Lo script chiama prima `make-icons.ps1` per generare le icone (logica in `tools\LogoGen.cs`), poi compila `BinTimer.exe`.

## Argomenti da riga di comando

| Argomento | Funzione |
| --- | --- |
| (nessuno) | Avvio normale, residente nella barra; istanza singola (Mutex), rilanciando esce subito |
| `--dry-run [ore]` | Prova: elenca cosa verrebbe pulito senza cancellare nulla |
| `--sysclean [ore]` | Livello elevato: registra ed esegue un'attività SYSTEM singola |
| `--sysclean-worker [ore]` | Cancellazione effettiva lato SYSTEM (chiamata dall'attività, non da usare manualmente) |
| `--update-check` | Solo controllo versione, nessuna finestra; risultato in `%APPDATA%\BinTimer\update-check.txt` |
| `--update-apply` | Aggiornamento silenzioso: scarica → verifica → sostituisce → riavvia |
| `--diag` | Esporta un pacchetto di diagnostica sul desktop; il percorso va in debug.log e diagnostics-path.txt (senza finestre) |

## Configurazione

`%APPDATA%\BinTimer\config.ini` è testo modificabile; le modifiche valgono dal passaggio successivo:

```ini
[General]
Enabled=1          ; interruttore generale della pulizia automatica
Interval=60        ; intervallo di controllo (secondi)
Notify=1           ; notifica dopo la pulizia
SystemMode=0       ; 1 = pulisci come amministratore (una richiesta di elevazione alla volta)
Auto_Update=1      ; 1 = controllo aggiornamenti silenzioso una volta al giorno; 0 = senza rete
Language=zh        ; Lingua dell'interfaccia: zh / en / ja / ko / pt / es / fr / it / ru (al primo avvio segue la lingua di sistema, poi ricorda la scelta)

[Rules]
Rule_Size=1        ; regola dimensione on/off
Size_MB=1024       ; soglia (MB)
Rule_Count=1       ; regola numero on/off
Count=1000         ; soglia (elementi)
Rule_Time=1        ; regola tempo on/off
Hours=168          ; soglia (ore)

[Safety]
Keep_Recent=1      ; proteggi eliminati recenti
Keep_Hours=2       ; finestra di protezione (ore)

[State]
Last_Clean=...     ; ultima pulizia (scritto dall'app)
Last_Update_Check=... ; ultimo controllo aggiornamenti (scritto dall'app)
```

## Come funziona l'aggiornamento in linea

Nessun server, nessun installer: un `version.json` nel repository e un piccolo `.cmd` che si scrive da solo.

<details>
<summary>Espandi: controllo → download → verifica → auto-sostituzione</summary>

1. **Manifesto**: si provano tre URL in ordine; la prima che risponde è la fonte (GitHub → jsDelivr → jsDelivr di riserva)
2. **Confronto versione**: c'è aggiornamento solo se il `version` del manifesto supera l'`AssemblyVersion`
3. **Download**: gli `urls` vengono provati uno a uno; stop al primo successo
4. **Verifica**: lo SHA256 del file scaricato viene confrontato con `sha256`; mancando la corrispondenza si scarta (anti-dirottamento, download incompleto)
5. **Auto-sostituzione**: il nuovo exe viene scritto in `%TEMP%`; un `.cmd` aspetta 4 s → `move /y` sovrascrive (fino a 10 tentativi) → riavvia → si auto-cancella
6. **Errore discreto**: rete assente, 404, verifica fallita: una sola riga di log, nessun file modificato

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

`notes_i18n` viene scelto in base alla lingua dell'interfaccia, con fallback a `en`, poi `zh`, poi il campo singolo `notes`. Le nove chiavi sono opzionali, ma tieni almeno `zh` e `en` (lo controlla `verify.ps1`).

> Sullo specchio c'è `BinTimer.bin`: jsDelivr rifiuta gli `.exe`, quindi lo stesso binario usa un'estensione diversa; lo SHA256 conferma il contenuto identico.

Vuoi tenerlo senza rete? `Auto_Update=0` nel `config.ini`, oppure blocca `BinTimer.exe` nel firewall. Il controllo è sempre silenzioso; gli errori non avvisano e non influiscono sulla pulizia.

</details>

## Perché esiste il canale elevato

<details>
<summary>Espandi: come gli antivirus bloccano la cancellazione del Cestino e la soluzione</summary>

Alcuni antivirus (testati: difesa proattiva 360 + driver filtro) bloccano la cancellazione di `$Recycle.Bin` in base al **livello di fiducia del processo**: processi normali, elevati e persino il `SHEmptyRecycleBin` di Windows ricevono "accesso negato".

**Questa via non è garantita.** Ripetendo il test sulla stessa macchina a dicembre 2026, anche l'identità SYSTEM è stata rifiutata (`Denied=3` nel file di risultato, bloccante registrato come 360): le regole cambiano tra versioni, alcune lasciano passare SYSTEM, altre no. Quando non lo fanno, l'unica strada è aggiungere l'exe alla lista di fiducia o disattivare la protezione del Cestino: il programma non può aggirare un driver di filtro, può solo registrare chi ha bloccato.

Approccio di questo progetto (`src\SystemClean.cs`):

1. Un processo normale avvia `BinTimer.exe --sysclean` con `runas`
2. Il processo elevato registra un'attività SYSTEM **singola** con `schtasks`
3. Il processo SYSTEM chiama lo stesso `RecycleBin.EmptySilent()` per cancellare davvero e scrive il risultato in un file temporaneo
4. L'attività viene deregistrata subito; nessuno script, nessuna attività residua

Il costo è l'elevazione: avviato con privilegi normali, ogni pulizia richiede una conferma UAC; se "Avvia con Windows" è già stato promosso ad attività pianificata a privilegi massimi, il processo avviato all'accesso è già amministratore e nessun avviso compare. Annullare l'elevazione registra l'errore e attende 30 minuti, senza ripetere la richiesta.

</details>

## Struttura del repository

<details>
<summary>Espandi: struttura (C#, un file per responsabilità)</summary>

```
BinTimer/
├─ src/                  ; tutto il codice sorgente
│  ├─ Program.cs         ; ingresso + dispatch argomenti + istanza singola
│  ├─ TrayContext.cs     ; barra, timer, regole, flusso di pulizia
│  ├─ RecycleBin.cs      ; query / cancellazione / finestra di protezione / lista
│  ├─ SystemClean.cs     ; canale SYSTEM
│  ├─ Update.cs          ; aggiornamento in linea
│  ├─ SettingsForm.cs    ; pannello impostazioni (288px)
│  ├─ HistoryForm.cs     ; cronologia
│  ├─ Ui.cs              ; palette stile PS e controlli disegnati a mano
│  ├─ Config.cs          ; lettura/scrittura config.ini
│  ├─ History.cs         ; lettura/scrittura history.log
│  ├─ AutoStart.cs       ; avvio con Windows (HKCU Run)
│  ├─ Lang.cs            ; tabella delle 9 lingue
│  └─ ...
├─ assets/               ; risorse statiche
├─ docs/                 ; indice per lingua + manuale dettagliato (cinese)
├─ build.ps1 / release.ps1 / make-icons.ps1
├─ version.json          ; manifesto aggiornamenti (generato automaticamente)
├─ tests/BinTimer.Tests/   # test unitari di logica pura (dotnet test: parsing / config / cronologia / lingua)
├─ release-notes/<ver>/    # note di ogni versione in 9 lingue (release.ps1 genera notes_i18n)
├─ verify.ps1              # controllo di coerenza della versione (manifest · mirror · chiavi · link)
├─ CONTRIBUTING.md         # guida al contributo e al rilascio
├─ .github/workflows/      # CI: build/test/verifica al push, Release al tag
└─ LICENSE
```

</details>

## Domande frequenti

**Può cancellare file che mi servono ancora?**
Gli elementi appena eliminati non vengono rimossi automaticamente. Le ultime 2 ore sono protette di default, e la finestra è regolabile. Prima della pulizia l'orario reale viene letto da `$I` e gli elementi nella finestra vengono saltati.

**Si connette o invia dati di nascosto?**
Non viene inviato nulla: l'unica rete è il controllo aggiornamenti (un `version.json` di poche centinaia di byte, poi il nuovo exe se serve). Nessuna telemetria, nessun dato utente. `Auto_Update=0` disattiva tutto.

**Legge il contenuto dei miei file?**
No. Legge solo i metadati della cartella del Cestino (orario di eliminazione, percorso originale, dimensione, nome), non apre mai il file.

**Perché a volte la pulizia fallisce?**
Tre cause comuni: permesso negato, file in uso, blocco antivirus. L'app indica quale e fornisce la soluzione. Senza progressi si mette in pausa invece di girare a vuoto.

**Devo riconfigurare dopo aver spostato l'exe?**
La config vive in `%APPDATA%\BinTimer` e segue l'utente; spostare l'exe non ha effetti. Anche l'avvio con Windows resta, e ha due forme: per impostazione predefinita scrive la chiave `Run` del registro; se «Pulisci come amministratore» è attivo, passa a un'attività pianificata attivata all'accesso (`BinTimerStartup`, eseguita con privilegi massimi), così il processo avviato all'accesso è già amministratore e la pulizia automatica non deve mai mostrare un prompt UAC. In entrambi i casi, se il percorso salvato è obsoleto, l'avvio successivo lo riscrive sull'exe attuale (una riga `autostart path repaired` o `autostart migrated to scheduled task` in `debug.log`).

**Windows dice "autore sconosciuto" / SmartScreen blocca: è pericoloso?**
No. È un progetto open source individuale senza certificato di firma del codice (non ha senso far pagare questo costo a chi usa uno strumento gratuito), e Windows mostra l'avviso per qualsiasi exe non firmato. Per verificare, confronta lo `sha256` della pagina [Releases](../../releases/latest) o del [`version.json`](version.json) nella radice con:

```powershell
(Get-FileHash .\BinTimer.exe -Algorithm SHA256).Hash.ToLower()
```

Se coincidono, il file non è stato modificato durante il trasferimento. Poi scegli "Ulteriori informazioni → Esegui comunque".

## Limiti noti

- Gestisce solo il `$Recycle.Bin` dei dischi accessibili localmente; i file bloccati vengono saltati e di solito si puliscono dopo un riavvio
- Gli elementi che servono privilegi maggiori vengono saltati invece di essere elevati (a meno che la modalità amministratore sia attiva)
- La protezione dipende dai metadati `$I` del Cestino; i residui "mezzi eliminati" senza coppia `$I` non hanno orario leggibile e vengono trattati come pulibili
- L'interfaccia è disegnata in pixel fissi, senza ridimensionamento per monitor: con scala 125%/150% il layout resta allineato, ma tutto è disegnato al 100% e appare piccolo

## Changelog

- **v1.6.1** — Corregge: pulizia bloccata riportata come riuscita, controllo aggiornamenti interrotto da scostamento di timestamp, etichette troncate in 9 lingue; ridimensionamento ad alto DPI; avvio elevato con attività a privilegi massimi (niente UAC per pulizia); metadati mancanti del Cestino ora protetti
- **v1.6.0** — Aggiunte 8 lingue (giapponese, coreano, portoghese, spagnolo, francese, italiano, russo); menu lingua nella barra del titolo; README divisi per lingua
- **v1.5.1** — Pannello rifinito: etichetta intervallo allineata a sinistra, suggerimento UAC e barra di stato nascosti, rinominata la pulizia elevata, toast al salvataggio senza chiudere la finestra
- **v1.5.0** — Apertura con clic sull'icona, pulsante di riduzione, interfaccia bilingue cinese/inglese
- **v1.4.0** — Aggiornamento in linea: specchi multipli, SHA256, riavvio tramite `.cmd`
- **v1.3.0** — Prima versione open source: tre regole, finestra di protezione, lista, `--dry-run`, canale elevato

## Autore

BinTimer è un piccolo strumento di **[zaowuhub](https://zaowuhub.com)**.

zaowuhub è un pannello di organizzazione del desktop per Windows: raggruppa le icone sparse, si nasconde contro il bordo, si richiama toccando il bordo dello schermo, con un market di app che verifica automaticamente lo SHA256. Nessun servizio, nessun driver, dati solo in locale.

- 🌐 Sito: **[zaowuhub.com](https://zaowuhub.com)**
- 💬 Domande o idee: apri una [Issue](../../issues)

## Avvertenza

Svuotare il Cestino è un'operazione **irreversibile**. L'app attiva una finestra di protezione di 2 ore di default e non svuota un Cestino esistente al primo avvio, ma valuta tu il rischio e fai un backup dei dati importanti. L'autore non è responsabile per eventuali perdite di dati causate dall'uso di questo software.

## License

[MIT](LICENSE) © 2026 [zaowuhub](https://zaowuhub.com)
