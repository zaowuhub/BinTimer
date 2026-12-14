<div align="center">
  <img src="assets/logo.png" width="86" alt="Ícone BinTimer" />

  <h1>BinTimer · Limpeza Agendada da Lixeira</h1>

  <b>Esvazia a Lixeira no horário certo, silencioso na bandeja do sistema.</b>

  <p>
    <a href="../../releases/latest"><img src="https://img.shields.io/badge/Download-Windows-000000?style=for-the-badge&logo=windows&logoColor=white" alt="Download para Windows" /></a>
    <a href="docs/README.md"><img src="https://img.shields.io/badge/Docs-Manual-1E90FF?style=for-the-badge" alt="Documentação" /></a>
    <a href="https://zaowuhub.com"><img src="https://img.shields.io/badge/Website-zaowuhub.com-1E90FF?style=for-the-badge" alt="Site zaowuhub.com" /></a>
    <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-3DA639?style=for-the-badge" alt="License MIT" /></a>
  </p>

  <p><a href="README.md">简体中文</a>·<a href="README.en.md">English</a>·<a href="README.ja.md">日本語</a>·<a href="README.ko.md">한국어</a>·<b>Português</b>·<a href="README.es.md">Español</a>·<a href="README.fr.md">Français</a>·<a href="README.it.md">Italiano</a>·<a href="README.ru.md">Русский</a></p>

  <sub>Feito por <a href="https://zaowuhub.com">zaowuhub</a> · mesmo autor do painel de organização da área de trabalho</sub>
</div>

---

## Visão geral

**BinTimer (Limpeza Agendada da Lixeira)** é um utilitário leve que fica na bandeja do sistema Windows. Ele esvazia a Lixeira automaticamente conforme as regras que você define, limpa quando uma regra é atingida e registra o horário e o volume da limpeza. No dia a dia fica quieto na bandeja: sem anúncios, sem varredura do disco inteiro, sem serviço em segundo plano.

Ele resolve dois incômodos comuns: um é a Lixeira acumulada por tempo demais, com arquivos temporários, instaladores e documentos descartados ocupando silenciosamente o disco C:; o outro é não querer instalar um limpador pesado, residente, com notificações e "otimização profunda", só para esvaziar a Lixeira. O BinTimer foca apenas na Lixeira, as regras são suas e cada limpeza é rastreável.

## Por que ele existe

A Lixeira do Windows só é esvaziada quando você manda. Aos poucos, dezenas de milhares de arquivos temporários comem o disco C:, e quando você percebe já é tarde demais.

A maioria dos limpadores instala um serviço, fica residente, varre o disco inteiro, mostra anúncios e ainda oferece "otimização profunda". Você só queria que a Lixeira não acumulasse — e acaba com algo ainda mais trabalhoso.

O BinTimer faz uma coisa só: **vigia a Lixeira, limpa quando uma regra é atingida, registra e volta a ficar quieto na bandeja.**

- **Três regras independentes**：tamanho ≥ X MB, itens ≥ Y, idade ≥ Z horas; qualquer uma aciona a limpeza
- **Proteção contra exclusão acidental**：itens excluídos nas últimas N horas são pulados; antes de limpar lê o horário real de exclusão de cada um e mantém intactos os da janela de proteção
- **Histórico rastreável**：espaço liberado, itens removidos e a regra acionada ficam registrados, com a lista da última limpeza disponível
- **Portátil e limpo**：um exe, abre com duplo clique, desinstala apagando o arquivo; sem escrita na pasta do programa, sem serviço; config e logs em `%APPDATA%\BinTimer`
- **Quase sem memória ociosa**：o conjunto de trabalho é liberado após cada passagem (medido em 0,2 MB)
- **Offline por padrão**：nenhuma rede além da checagem de atualização; verifique com `grep -r "Http\|Socket"`; não lê o conteúdo dos arquivos, só os metadados da Lixeira
- **Nove idiomas de interface**：chinês, inglês, japonês, coreano, português, espanhol, francês, italiano e russo, com troca em um clique e escolha memorizada

## Capturas

<p align="center">
  <img src="assets/screenshot-settings-en.png" width="288" alt="Configurações (inglês)" />
  &nbsp;&nbsp;
  <img src="assets/screenshot-history-en.png" width="288" alt="Histórico (inglês)" />
</p>

<p align="center"><sub>Painel de configurações · 288px</sub>&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;<sub>Histórico · data / espaço liberado / itens / motivo</sub></p>

## O que faz

| Recurso | Detalhe |
| --- | --- |
| Três regras independentes | Tamanho ≥ X MB, itens ≥ Y, idade ≥ Z horas; qualquer uma dispara a limpeza |
| Pouco consumo | Não percorre a Lixeira a todo momento; compara os carimbos de data e hora de `$Recycle.Bin\<SID>` e só conta se houve mudança |
| Proteção anti-exclusão | Itens excluídos nas últimas N horas são pulados; o tempo real é lido dos metadados `$I` |
| Rastreável | Histórico + última lista (nome, tamanho, caminho original); `--dry-run` lista sem apagar |
| Falhas claras | Distingue permissão negada / arquivo em uso / bloqueio por antivírus (360, Huorong, Tencent, Defender) |
| Limpeza elevada opcional | Quando o antivírus bloqueia o processo comum, uma tarefa SYSTEM única elevada faz a exclusão (não garante contornar bloqueio em nível de driver) |
| Portátil | Não escreve na pasta do programa, não instala serviço; config e logs em `%APPDATA%\BinTimer` |
| Atualização em linha | Clique com o botão direito na bandeja → verificar atualizações: múltiplos espelhos, SHA256, auto-substituição e reinício |
| Abrir com um clique na bandeja | Um clique abre o painel; botão de minimizar, mantendo os dados digitados |
| Nove idiomas | Troque chinês, inglês, japonês, coreano, português, espanhol, francês, italiano e russo pelo menu da barra de título; a escolha é lembrada |
| Instância única | Abrir de novo apenas encerra; sem ícone duplicado na bandeja |

## Início em três passos

1. Baixe `BinTimer_v1.6.1.0.zip` em [Releases](../../releases/latest) e descompacte em qualquer lugar ([link direto](https://github.com/zaowuhub/BinTimer/releases/download/v1.6.1/BinTimer_v1.6.1.0.zip)) (ou baixe o [exe avulso](https://github.com/zaowuhub/BinTimer/releases/download/v1.6.1/BinTimer.exe))
2. Dê duplo clique em `BinTimer.exe`; o ícone verde-azulado da Lixeira aparece na bandeja
3. **Clique** no ícone da bandeja (ou botão direito → **Configurações**), ajuste as regras e **Salve**

Quando houver versão nova, botão direito na bandeja → **Verificar atualizações…** para atualizar em um clique.

Requisitos: Windows 10 / 11 (8.1 funciona; Win7 precisa do .NET Framework 4.x). Sem SDK .NET, sem instalador; a função principal não escreve no registro (apenas o opcional "Iniciar com o Windows" grava a chave `Run`, ou usa a tarefa `BinTimerStartup` quando "Limpar como administrador" está ativo).

## Compilar a partir do código

Basta o .NET Framework 4.x (`csc.exe` já vem no Windows):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

O script primeiro chama `make-icons.ps1` para gerar os ícones (lógica em `tools\LogoGen.cs`) e depois compila o `BinTimer.exe`.

## Argumentos de linha de comando

| Argumento | Função |
| --- | --- |
| (nenhum) | Início normal, residente na bandeja; instância única (Mutex), relançamento encerra direto |
| `--dry-run [horas]` | Teste: lista o que seria limpo sem apagar nada |
| `--sysclean [horas]` | Camada elevada: registra e executa uma tarefa SYSTEM única |
| `--sysclean-worker [horas]` | Exclusão efetiva no lado SYSTEM (chamado pela tarefa, não para uso manual) |
| `--update-check` | Só verifica versão, sem janelas; resultado em `%APPDATA%\BinTimer\update-check.txt` |
| `--update-apply` | Atualização silenciosa: baixar → verificar → trocar → reiniciar |
| `--diag` | Exporta um pacote de diagnóstico para a área de trabalho; o caminho vai para debug.log e diagnostics-path.txt (sem janelas) |

## Configuração

`%APPDATA%\BinTimer\config.ini` é texto puro e editável; as mudanças valem na próxima passagem:

```ini
[General]
Enabled=1          ; interruptor geral da limpeza automática
Interval=60        ; intervalo de checagem (segundos)
Notify=1           ; balão após a limpeza
SystemMode=0       ; 1 = limpar como administrador (um pedido de elevação por vez)
Auto_Update=1      ; 1 = checar atualização silenciosa uma vez ao dia; 0 = sem rede
Language=zh        ; Idioma da interface: zh / en / ja / ko / pt / es / fr / it / ru (a primeira execução segue o idioma do sistema; depois a escolha fica guardada)

[Rules]
Rule_Size=1        ; regra de tamanho on/off
Size_MB=1024       ; limite (MB)
Rule_Count=1       ; regra de quantidade on/off
Count=1000         ; limite (itens)
Rule_Time=1        ; regra de tempo on/off
Hours=168          ; limite (horas)

[Safety]
Keep_Recent=1      ; proteger excluídos recentes
Keep_Hours=2       ; janela de proteção (horas)

[State]
Last_Clean=...     ; última limpeza (gravado pelo app)
Last_Update_Check=... ; última checagem de atualização (gravado pelo app)
```

## Como funciona a atualização em linha

Sem servidor e sem instalador: um `version.json` no repositório e um pequeno `.cmd` que se escreve sozinho.

<details>
<summary>Expandir: checar → baixar → verificar → auto-substituição</summary>

1. **Buscar manifesto**: três URLs são tentadas em ordem; a primeira que responder é a fonte (GitHub → jsDelivr → jsDelivr reserva)
2. **Comparar versão**: só há novidade se o `version` do manifesto for maior que o `AssemblyVersion`
3. **Download**: os `urls` são testados um a um; para no primeiro sucesso
4. **Verificação**: SHA256 do arquivo baixado é comparado com o `sha256`; divergência descarta (anti-sequestro, corte pela metade)
5. **Auto-substituição**: o exe novo vai para `%TEMP%`; um `.cmd` aguarda 4 s → `move /y` sobrescreve (até 10 tentativas) → reinicia → auto-exclui
6. **Falha silenciosa**: rede fora, 404, falha de verificação: só um registro em log, sem alterar arquivos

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

`notes_i18n` é escolhido pelo idioma da interface, com retorno a `en`, depois `zh`, depois o campo único `notes`. As nove chaves são opcionais, mas mantenha ao menos `zh` e `en` (o `verify.ps1` confere).

> No espelho fica o `BinTimer.bin`: o jsDelivr rejeita `.exe`, então o mesmo binário usa outra extensão; o SHA256 confirma o conteúdo idêntico.

Quer ficar sem rede? `Auto_Update=0` no `config.ini` ou bloqueie `BinTimer.exe` no firewall. A checagem é sempre silenciosa; falhas não avisam e não afetam a limpeza.

</details>

## Por que existe o canal elevado

<details>
<summary>Expandir: como antivírus bloqueiam a exclusão da Lixeira e a solução</summary>

Alguns antivírus (testado: defesa ativa do 360 + driver de filtro) bloqueiam a exclusão de `$Recycle.Bin` por **nível de confiança do processo**: processos comuns, elevados e até o `SHEmptyRecycleBin` do Windows levam "acesso negado".

**Esse caminho não é garantido.** Repetindo o teste na mesma máquina em dezembro de 2026, a identidade SYSTEM também foi recusada (`Denied=3` no arquivo de resultado, bloqueador registrado como 360), ou seja, as regras mudam entre versões: algumas deixam o SYSTEM passar, outras não. Quando não deixam, só resta colocar o exe na lista de confiança ou desligar a proteção da Lixeira — o programa não tem como contornar um driver de filtro, apenas registrar quem bloqueou.

Abordagem deste projeto (`src\SystemClean.cs`):

1. Um processo comum inicia `BinTimer.exe --sysclean` via `runas`
2. O processo elevado registra uma tarefa SYSTEM **única** com `schtasks`
3. O processo SYSTEM chama o mesmo `RecycleBin.EmptySilent()` para excluir de verdade e grava o resultado num arquivo temporário
4. A tarefa é removida logo depois; sem script, sem tarefa sobrando

O custo é a elevação: iniciado com privilégios normais, cada limpeza pede uma confirmação UAC; se o "Iniciar com o Windows" já foi promovido para a tarefa agendada de privilégio máximo, o processo iniciado no logon já é administrador e nenhum aviso aparece. Cancelar a elevação registra a falha e entra em recuo de 30 minutos, sem repetir o pedido.

</details>

## Estrutura do repositório

<details>
<summary>Expandir: estrutura (C#, um arquivo por responsabilidade)</summary>

```
BinTimer/
├─ src/                  ; todo o código-fonte
│  ├─ Program.cs         ; entrada + distribuição de argumentos + instância única
│  ├─ TrayContext.cs     ; bandeja, timer, regras, fluxo de limpeza
│  ├─ RecycleBin.cs      ; consulta / exclusão / janela de proteção / lista
│  ├─ SystemClean.cs     ; canal SYSTEM
│  ├─ Update.cs          ; atualização em linha
│  ├─ SettingsForm.cs    ; painel de configurações (288px)
│  ├─ HistoryForm.cs     ; histórico
│  ├─ Ui.cs              ; paleta estilo PS e controles desenhados à mão
│  ├─ Config.cs         ; leitura/escrita do config.ini
│  ├─ History.cs         ; leitura/escrita do history.log
│  ├─ AutoStart.cs       ; iniciar com Windows (HKCU Run)
│  ├─ Lang.cs            ; tabela de idiomas (9)
│  └─ ...
├─ assets/               ; recursos estáticos
├─ docs/                 ; índice por idioma + manual detalhado (chinês)
├─ build.ps1 / release.ps1 / make-icons.ps1
├─ version.json          ; manifesto de atualização (gerado automaticamente)
├─ tests/BinTimer.Tests/   # testes unitários de lógica pura (dotnet test: parsing / config / histórico / idioma)
├─ release-notes/<ver>/    # notas de cada versão em 9 idiomas (release.ps1 gera notes_i18n)
├─ verify.ps1              # verificação de consistência da versão (manifesto · espelho · chaves · links)
├─ CONTRIBUTING.md         # guia de contribuição e de release
├─ .github/workflows/      # CI: build/teste/verificação no push, Release na tag
└─ LICENSE
```

</details>

## Perguntas frequentes

**Apaga arquivos que ainda preciso?**
Itens recém-excluídos não são removidos automaticamente. As últimas 2 horas são protegidas por padrão, ajustável. Antes de limpar, o tempo real de exclusão é lido dos metadados `$I` e os itens na janela são pulados.

**Se conecta ou envia dados escondido?**
Nada é enviado: a única rede é a checagem de atualização (um `version.json` de algumas centenas de bytes e, se preciso, o exe novo). Sem telemetria, sem dados do usuário. `Auto_Update=0` desliga tudo.

**Lê o conteúdo dos meus arquivos?**
Não. Lê apenas metadados da pasta da Lixeira (hora de exclusão, caminho original, tamanho, nome), nunca abre o arquivo.

**Por que às vezes a limpeza falha?**
Três causas comuns: permissão negada, arquivo em uso, bloqueio por antivírus. O app indica qual é e orienta a solução. Sem progresso, ele pausa sozinho em vez de ficar girando.

**Preciso reconfigurar depois de mover o exe?**
A config fica em `%APPDATA%\BinTimer` e segue o usuário; mover o exe não afeta. O início com o Windows também sobrevive, e tem duas formas: por padrão grava a chave `Run` do registro; se "Limpar como administrador" estiver ativo, passa a usar uma tarefa agendada disparada no logon (`BinTimerStartup`, executada com privilégios máximos), então o processo iniciado no logon já é administrador e a limpeza automática nunca precisa mostrar um aviso do UAC. De qualquer forma, se o caminho gravado estiver desatualizado, a próxima execução o reescreve para o exe atual (uma linha `autostart path repaired` ou `autostart migrated to scheduled task` no `debug.log`).

**Aparece "editor desconhecido" / o SmartScreen bloqueia — é inseguro?**
Não. É um projeto open-source individual, sem certificado de assinatura de código (não faz sentido repassar esse custo a quem usa uma ferramenta gratuita), e o Windows mostra esse aviso para qualquer exe não assinado. Para conferir, compare o `sha256` da página de [Releases](../../releases/latest) ou do [`version.json`](version.json) na raiz do repositório com:

```powershell
(Get-FileHash .\BinTimer.exe -Algorithm SHA256).Hash.ToLower()
```

Se bater, o arquivo não foi alterado no caminho. Depois use "Mais informações → Executar assim mesmo".

## Limitações conhecidas

- Só trata de `$Recycle.Bin` em discos acessíveis localmente; arquivos travados são pulados e geralmente saem após reiniciar
- Itens que precisam de privilégios maiores são pulados em vez de elevados (a menos que o modo administrador esteja ligado)
- A proteção depende dos metadados `$I` da Lixeira; restos "meio apagados" sem par `$I` não têm horário legível e são tratados como limpáveis
- A interface é desenhada em pixels fixos, sem escala por monitor: em escala de 125%/150% o layout continua alinhado, mas tudo é desenhado no tamanho de 100% e parece pequeno

## Changelog

- **v1.6.1** — Corrige: limpeza bloqueada reportada como sucesso, verificação de atualização parando após desvio de timestamp, rótulos cortados em 9 idiomas; escala em DPI alto; início elevado via tarefa de privilégio máximo (sem UAC por limpeza); metadados ausentes da Lixeira agora protegidos
- **v1.6.0** — Adicionados 8 idiomas (japonês, coreano, português, espanhol, francês, italiano, russo); menu de idioma na barra de título; README dividido por idioma
- **v1.5.1** — Ajustes no painel: rótulo do intervalo alinhado à esquerda, dica UAC e barra de status inferior ocultos, renomeada a limpeza elevada, toast ao salvar sem fechar a janela
- **v1.5.0** — Abrir pelo clique na bandeja, botão minimizar, interface bilíngue chinês/inglês
- **v1.4.0** — Atualização em linha: múltiplos espelhos, SHA256, reinício por `.cmd`
- **v1.3.0** — Primeira versão aberta: três regras, janela de proteção, lista, `--dry-run`, canal elevado

## Sobre o autor

O BinTimer é uma pequena ferramenta de **[zaowuhub](https://zaowuhub.com)**.

O zaowuhub é um painel de organização da área de trabalho para Windows: agrupa ícones espalhados, esconde junto à borda, traz ao toque na extremidade da tela, com um app market que verifica SHA256 automaticamente. Sem serviço, sem driver, dados só no local.

- 🌐 Site: **[zaowuhub.com](https://zaowuhub.com)**
- 💬 Dúvidas ou ideias: abra uma [Issue](../../issues)

## Aviso

Esvaziar a Lixeira é uma operação **irreversível**. O app ativa uma janela de proteção de 2 horas por padrão e não esvazia a Lixeira existente na primeira execução, mas avalie o risco e faça backup dos dados importantes. O autor não se responsabiliza por perda de dados causada pelo uso deste software.

## License

[MIT](LICENSE) © 2026 [zaowuhub](https://zaowuhub.com)
