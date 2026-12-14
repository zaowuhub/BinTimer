<div align="center">
  <img src="assets/logo.png" width="86" alt="Icône BinTimer" />

  <h1>BinTimer · Nettoyage planifié de la corbeille</h1>

  <b>Vide la Corbeille au moment voulu, discrètement dans la barre des tâches.</b>

  <p>
    <a href="../../releases/latest"><img src="https://img.shields.io/badge/Download-Windows-000000?style=for-the-badge&logo=windows&logoColor=white" alt="Télécharger pour Windows" /></a>
    <a href="docs/README.md"><img src="https://img.shields.io/badge/Docs-Manuel-1E90FF?style=for-the-badge" alt="Documentation" /></a>
    <a href="https://zaowuhub.com"><img src="https://img.shields.io/badge/Website-zaowuhub.com-1E90FF?style=for-the-badge" alt="Site zaowuhub.com" /></a>
    <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-3DA639?style=for-the-badge" alt="License MIT" /></a>
  </p>

  <p><a href="README.md">简体中文</a>·<a href="README.en.md">English</a>·<a href="README.ja.md">日本語</a>·<a href="README.ko.md">한국어</a>·<a href="README.pt.md">Português</a>·<a href="README.es.md">Español</a>·<b>Français</b>·<a href="README.it.md">Italiano</a>·<a href="README.ru.md">Русский</a></p>

  <sub>Conçu par <a href="https://zaowuhub.com">zaowuhub</a> · même auteur que le panneau d'organisation du bureau</sub>
</div>

---

## Aperçu

**BinTimer (Nettoyage planifié de la corbeille)** est un utilitaire léger résidant dans la barre des tâches Windows. Il vide automatiquement la corbeille selon vos règles, nettoie dès qu'une règle est atteinte et enregistre l'heure et le volume du nettoyage. Au quotidien il reste discret dans la barre des tâches : sans publicité, sans analyse du disque entier, sans service en arrière-plan.

Il résout deux tracas courants : d'une part la corbeille qui s'entasse avec des fichiers temporaires, des installateurs et des documents jetés qui occupent silencieusement le disque C: ; d'autre part l'envie d'éviter un nettoyeur lourd, résident, avec notifications et « optimisation approfondie », juste pour vider la corbeille. BinTimer ne surveille que la corbeille, les règles sont les vôtres et chaque nettoyage est traçable.

## Pourquoi il existe

La Corbeille de Windows ne se vide que lorsque vous le demandez. Des dizaines de milliers de fichiers temporaires grignotent peu à peu le disque C:, et quand on s'en rend compte, il est déjà trop tard.

La plupart des nettoyeurs installent un service, restent résidents, scannent tout le disque, affichent des publicités et proposent une « optimisation approfondie ». Vous vouliez juste que la Corbeille ne s'accumule pas, et vous obtenez quelque chose d'encore plus difficile à gérer.

BinTimer fait une seule chose : **il surveille la Corbeille, nettoie dès qu'une règle est atteinte, enregistre l'opération, puis reste discret dans la barre des tâches.**

- **Trois règles indépendantes** : taille ≥ X Mo, éléments ≥ Y, ancienneté ≥ Z heures ; l'une d'elles déclenche le nettoyage
- **Protection contre la suppression accidentelle** : les éléments supprimés depuis N heures sont ignorés ; avant le nettoyage, l'heure réelle de suppression est lue pour chaque élément et ceux de la période de protection sont conservés entiers
- **Historique traçable** : espace libéré, éléments supprimés et règle déclenchée sont enregistrés, avec la liste du dernier nettoyage consultable
- **Portable et léger** : un exe, lancement par double-clic, désinstallation en supprimant le fichier ; aucune écriture dans le dossier programme, aucun service ; config et journaux dans `%APPDATA%\BinTimer`
- **Quasi aucune mémoire au repos** : le jeu de travail est libéré après chaque passage (mesuré à 0,2 Mo)
- **Hors ligne par défaut** : aucun réseau hormis la vérification de mise à jour ; à vérifier avec `grep -r "Http\|Socket"` ; ne lit pas le contenu des fichiers, seulement les métadonnées de la corbeille
- **Neuf langues d'interface** : chinois, anglais, japonais, coréen, portugais, espagnol, français, italien et russe, bascule en un clic et choix mémorisé

## Captures

<p align="center">
  <img src="assets/screenshot-settings-en.png" width="288" alt="Réglages (anglais)" />
  &nbsp;&nbsp;
  <img src="assets/screenshot-history-en.png" width="288" alt="Historique (anglais)" />
</p>

<p align="center"><sub>Panneau de réglages · 288px</sub>&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;<sub>Historique · date / espace libéré / éléments / motif</sub></p>

## Ce qu'il fait

| Fonctionnalité | Détail |
| --- | --- |
| Trois règles indépendantes | Taille ≥ X Mo, éléments ≥ Y, ancienneté ≥ Z heures ; l'une d'elles déclenche le nettoyage |
| Très faible empreinte | Ne parcourt pas la Corbeille à chaque passage ; compare d'abord les horodatages de `$Recycle.Bin\<SID>` et ne compte qu'en cas de changement |
| Protection anti-suppression | Les éléments supprimés dans les N dernières heures sont ignorés ; l'heure réelle est lue depuis les métadonnées `$I` |
| Traçable | Historique + dernière liste (nom, taille, chemin d'origine) ; `--dry-run` liste sans supprimer |
| Échecs clairs | Distingue refus de privilèges / fichier occupé / blocage par antivirus (360, Huorong, Tencent, Defender) |
| Nettoyage élevé optionnel | Si un antivirus bloque le processus normal, une tâche SYSTEM élevée et unique effectue la suppression (ne garantit pas de contourner un blocage au niveau du pilote) |
| Version portable | Aucune écriture dans le dossier du programme, aucun service ; config et journaux dans `%APPDATA%\BinTimer` |
| Mise à jour en ligne | Clic droit dans la barre des tâches → vérifier les mises à jour : miroirs multiples, SHA256, auto-remplacement et redémarrage |
| Ouverture en un clic | Un clic sur l'icône ouvre le panneau ; bouton de réduction, la saisie est conservée |
| Neuf langues | Chinois, anglais, japonais, coréen, portugais, espagnol, français, italien et russe depuis le menu de la barre de titre ; le choix est mémorisé |
| Instance unique | Relancer l'appli quitte simplement ; pas d'icône dupliquée |

## Démarrage en trois étapes

1. Téléchargez `BinTimer_v1.6.1.0.zip` depuis [Releases](../../releases/latest), décompressez où vous voulez ([lien direct](https://github.com/zaowuhub/BinTimer/releases/download/v1.6.1/BinTimer_v1.6.1.0.zip)) (ou l'[exe autonome](https://github.com/zaowuhub/BinTimer/releases/download/v1.6.1/BinTimer.exe))
2. Double-cliquez sur `BinTimer.exe` ; l'icône vert-bleu de la Corbeille apparaît dans la barre des tâches
3. **Cliquez** sur l'icône (ou clic droit → **Réglages**), ajustez les règles puis **Enregistrer**

Une nouvelle version : clic droit sur l'icône → **Vérifier les mises à jour…** pour mettre à jour en un clic.

Configuration requise : Windows 10 / 11 (8.1 fonctionne ; Win7 nécessite .NET Framework 4.x). Pas de SDK .NET, pas d'installateur ; la fonction principale n'écrit pas dans le registre (seul l'optionnel « Démarrer avec Windows » écrit la clé `Run`, ou utilise la tâche `BinTimerStartup` quand « Nettoyer en administrateur » est actif).

## Compiler depuis les sources

Il faut seulement .NET Framework 4.x (`csc.exe` est fourni avec Windows) :

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

Le script appelle d'abord `make-icons.ps1` pour générer les icônes (logique dans `tools\LogoGen.cs`), puis compile `BinTimer.exe`.

## Arguments en ligne de commande

| Argument | Rôle |
| --- | --- |
| (aucun) | Démarrage normal, résident dans la barre des tâches ; instance unique (Mutex), relancer quitte directement |
| `--dry-run [heures]` | Essai : liste ce qui serait nettoyé sans rien supprimer |
| `--sysclean [heures]` | Couche élevée : enregistre et exécute une tâche SYSTEM unique |
| `--sysclean-worker [heures]` | Suppression réelle côté SYSTEM (appelé par la tâche, ne pas lancer manuellement) |
| `--update-check` | Vérifie seulement la version, aucune fenêtre ; résultat dans `%APPDATA%\BinTimer\update-check.txt` |
| `--update-apply` | Mise à jour silencieuse : télécharger → vérifier → remplacer → redémarrer |
| `--diag` | Exporte un paquet de diagnostic sur le bureau ; le chemin va dans debug.log et diagnostics-path.txt (sans fenêtre) |

## Configuration

`%APPDATA%\BinTimer\config.ini` est du texte brut modifiable ; les changements prennent effet au passage suivant :

```ini
[General]
Enabled=1          ; commutateur général du nettoyage automatique
Interval=60        ; intervalle de vérification (secondes)
Notify=1           ; bulle après le nettoyage
SystemMode=0       ; 1 = nettoyer en administrateur (une demande d'élévation à chaque fois)
Auto_Update=1      ; 1 = vérification silencieuse quotidienne ; 0 = entièrement hors ligne
Language=zh        ; Langue de l'interface : zh / en / ja / ko / pt / es / fr / it / ru (le premier lancement suit la langue du système, ensuite votre choix est mémorisé)

[Rules]
Rule_Size=1        ; règle de taille on/off
Size_MB=1024       ; seuil (Mo)
Rule_Count=1       ; règle de nombre on/off
Count=1000         ; seuil (éléments)
Rule_Time=1        ; règle de temps on/off
Hours=168          ; seuil (heures)

[Safety]
Keep_Recent=1      ; protéger les suppressions récentes
Keep_Hours=2       ; fenêtre de protection (heures)

[State]
Last_Clean=...     ; dernier nettoyage (écrit par l'app)
Last_Update_Check=... ; dernière vérification (écrite par l'app)
```

## Comment fonctionne la mise à jour en ligne

Pas de serveur, pas d'installateur : un `version.json` dans le dépôt et un petit `.cmd` qui s'écrit lui-même.

<details>
<summary>Déplier : vérifier → télécharger → vérifier → auto-remplacement</summary>

1. **Manifest** : trois URL sont essayées dans l'ordre ; la première qui répond est la source (GitHub → jsDelivr → jsDelivr de secours)
2. **Comparaison** : il n'y a une nouvelle version que si le `version` du manifeste dépasse l'`AssemblyVersion`
3. **Téléchargement** : les `urls` sont essayés un par un ; arrêt au premier succès
4. **Vérification** : le SHA256 du fichier téléchargé est comparé au `sha256` ; écart = rejet (anti-piratage, téléchargement incomplet)
5. **Auto-remplacement** : le nouvel exe est écrit dans `%TEMP%` ; un `.cmd` attend 4 s → `move /y` écrase (jusqu'à 10 essais) → redémarre → s'auto-supprime
6. **Échec discret** : réseau coupé, 404, échec de vérification : une seule ligne de journal, aucun fichier modifié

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

`notes_i18n` est choisi selon la langue de l'interface, avec repli sur `en`, puis `zh`, puis le champ unique `notes`. Les neuf clés sont optionnelles, mais gardez au moins `zh` et `en` (`verify.ps1` le vérifie).

> Le miroir contient `BinTimer.bin` : jsDelivr refuse les `.exe`, le même binaire utilise une autre extension ; le SHA256 confirme un contenu identique.

Vous voulez le déconnecter ? `Auto_Update=0` dans `config.ini`, ou bloquez `BinTimer.exe` dans le pare-feu. La vérification est toujours silencieuse ; les échecs ne signalent rien et n'affectent pas le nettoyage.

</details>

## Pourquoi un canal élevé

<details>
<summary>Déplier : comment les antivirus bloquent la suppression de la Corbeille et la solution</summary>

Certains antivirus (testés : défense proactive 360 + pilote de filtre) bloquent la suppression de `$Recycle.Bin` selon le **niveau de confiance du processus** : processus normaux, élevés, même le `SHEmptyRecycleBin` de Windows obtiennent « accès refusé ».

**Cette voie n'est pas garantie.** En refaisant le test sur la même machine en décembre 2026, l'identité SYSTEM a elle aussi été refusée (`Denied=3` dans le fichier de résultat, bloqueur enregistré comme 360) : les règles changent selon les versions, certaines laissent passer SYSTEM, d'autres non. Quand elles ne le laissent pas, la seule issue est d'ajouter l'exe à la liste de confiance ou de désactiver la protection de la Corbeille — le programme ne peut pas contourner un pilote de filtre, seulement consigner qui a bloqué.

Approche de ce projet (`src\SystemClean.cs`) :

1. Un processus normal lance `BinTimer.exe --sysclean` via `runas`
2. Le processus élevé enregistre une tâche SYSTEM **unique** avec `schtasks`
3. Le travailleur SYSTEM appelle le même `RecycleBin.EmptySilent()` pour supprimer réellement, et écrit le résultat dans un fichier temporaire
4. La tâche est désenregistrée aussitôt ; aucun script, aucune tâche résiduelle

Le coût est l'élévation : lancé avec des privilèges normaux, chaque nettoyage demande une confirmation UAC ; si « Démarrer avec Windows » a été promu en tâche planifiée à privilèges maximaux, le processus lancé à la connexion est déjà administrateur et aucune invite n'apparaît. Annuler l'élévation enregistre l'échec et fait une pause de 30 minutes, sans relancer la demande.

</details>

## Structure du dépôt

<details>
<summary>Déplier : structure (C#, un fichier par responsabilité)</summary>

```
BinTimer/
├─ src/                  ; tout le code source
│  ├─ Program.cs         ; entrée + dispatch des arguments + instance unique
│  ├─ TrayContext.cs     ; barre des tâches, minuteur, règles, flux de nettoyage
│  ├─ RecycleBin.cs      ; requête / suppression / fenêtre de protection / liste
│  ├─ SystemClean.cs     ; canal SYSTEM
│  ├─ Update.cs          ; mise à jour en ligne
│  ├─ SettingsForm.cs     ; panneau de réglages (288px)
│  ├─ HistoryForm.cs      ; historique
│  ├─ Ui.cs               ; palette style PS et contrôles dessinés à la main
│  ├─ Config.cs           ; lecture/écriture du config.ini
│  ├─ History.cs          ; lecture/écriture du history.log
│  ├─ AutoStart.cs        ; démarrage avec Windows (HKCU Run)
│  ├─ Lang.cs             ; table des 9 langues
│  └─ ...
├─ assets/               ; ressources statiques
├─ docs/                 ; index par langue + manuel détaillé (chinois)
├─ build.ps1 / release.ps1 / make-icons.ps1
├─ version.json          ; manifeste de mise à jour (généré automatiquement)
├─ tests/BinTimer.Tests/   # tests unitaires de logique pure (dotnet test : parsing / config / historique / langue)
├─ release-notes/<ver>/    # notes de chaque version en 9 langues (release.ps1 génère notes_i18n)
├─ verify.ps1              # contrôle de cohérence de version (manifeste · miroir · clés · liens)
├─ CONTRIBUTING.md         # guide de contribution et de publication
├─ .github/workflows/      # CI : build/test/vérification au push, Release sur tag
└─ LICENSE
```

</details>

## Questions fréquentes

**Peut-il supprimer des fichiers encore utiles ?**
Les éléments récemment supprimés ne sont pas retirés automatiquement. Les 2 dernières heures sont protégées par défaut, réglable. Avant le nettoyage, l'heure réelle est lue depuis `$I` et les éléments dans la fenêtre sont ignorés.

**Se connecte-t-il ou envoie-t-il des données en secret ?**
Rien n'est envoyé : seul le contrôle de mise à jour utilise le réseau (un `version.json` de quelques centaines d'octets, puis le nouvel exe si besoin). Pas de télémétrie, pas de données utilisateur. `Auto_Update=0` désactive tout.

**Lit-il le contenu de mes fichiers ?**
Non. Il ne lit que les métadonnées du dossier de la Corbeille (heure de suppression, chemin d'origine, taille, nom), jamais le fichier lui-même.

**Pourquoi le nettoyage échoue parfois ?**
Trois causes courantes : privilèges refusés, fichier occupé, blocage par antivirus. L'app indique laquelle et donne la solution. Sans progrès, il se met en pause au lieu de tourner à vide.

**Faut-il reconfigurer après avoir déplacé l'exe ?**
La config vit dans `%APPDATA%\BinTimer` et suit l'utilisateur ; déplacer l'exe n'a aucun effet. Le démarrage avec Windows non plus, et il prend deux formes : par défaut l'app écrit la clé `Run` du registre ; si « Nettoyer en administrateur » est activé, elle bascule sur une tâche planifiée déclenchée à l'ouverture de session (`BinTimerStartup`, exécutée avec les privilèges les plus élevés), ce qui fait que le processus lancé à la connexion est déjà administrateur et que le nettoyage automatique n'a jamais à afficher d'invite UAC. Dans les deux cas, si le chemin enregistré est périmé, le lancement suivant le réécrit vers l'exe actuel (une ligne `autostart path repaired` ou `autostart migrated to scheduled task` dans `debug.log`).

**« Éditeur inconnu » / SmartScreen bloque : est-ce dangereux ?**
Non. C'est un projet open source individuel sans certificat de signature de code (inutile de faire payer ce coût aux utilisateurs d'un outil gratuit), et Windows affiche cet avertissement pour tout exe non signé. Pour vérifier, comparez le `sha256` de la page [Releases](../../releases/latest) ou du [`version.json`](version.json) à la racine avec :

```powershell
(Get-FileHash .\BinTimer.exe -Algorithm SHA256).Hash.ToLower()
```

S'ils correspondent, le fichier n'a pas été modifié en transit. Cliquez ensuite sur « Informations complémentaires → Exécuter quand même ».

## Limitations connues

- Ne traite que le `$Recycle.Bin` des lecteurs accessibles localement ; les fichiers verrouillés sont ignorés et partent généralement après un redémarrage
- Les éléments nécessitant des privilèges élevés sont ignorés plutôt qu'élevés (sauf si le mode administrateur est activé)
- La protection dépend des métadonnées `$I` de la Corbeille ; les restes « à moitié supprimés » sans couple `$I` n'ont pas d'heure lisible et sont traités comme nettoyables
- L'interface est dessinée en pixels fixes, sans mise à l'échelle par moniteur : en 125 %/150 %, la mise en page reste alignée, mais tout est dessiné à la taille 100 % et paraît petit

## Journal des modifications

- **v1.6.1** — Corrige : nettoyage bloqué rapporté comme réussi, vérification des mises à jour arrêtée par une dérive d'horodatage, libellés tronqués dans 9 langues ; mise à l'échelle DPI ; démarrage élevé via tâche à privilèges maximaux (plus d'UAC par nettoyage) ; métadonnées manquantes de la Corbeille désormais protégées
- **v1.6.0** — Ajout de 8 langues (japonais, coréen, portugais, espagnol, français, italien, russe) ; menu de langue dans la barre de titre ; README séparés par langue
- **v1.5.1** — Panneau peaufiné : étiquette d'intervalle alignée à gauche, astuce UAC et barre d'état masquées, nettoyage élevé renommé, toast d'enregistrement sans fermer la fenêtre
- **v1.5.0** — Ouverture en un clic, bouton de réduction, interface bilingue chinois/anglais
- **v1.4.0** — Mise à jour en ligne : miroirs multiples, SHA256, redémarrage par `.cmd`
- **v1.3.0** — Première version ouverte : trois règles, fenêtre de protection, liste, `--dry-run`, canal élevé

## À propos de l'auteur

BinTimer est un petit outil de **[zaowuhub](https://zaowuhub.com)**.

zaowuhub est un panneau d'organisation du bureau pour Windows : regroupe les icônes dispersées, se masque contre le bord, se rappelle en touchant le bord de l'écran, avec un marché d'apps qui vérifie le SHA256 automatiquement. Pas de service, pas de pilote, données locales uniquement.

- 🌐 Site : **[zaowuhub.com](https://zaowuhub.com)**
- 💬 Questions ou idées : ouvrez une [Issue](../../issues)

## Avertissement

Vider la Corbeille est une opération **irréversible**. L'app active une fenêtre de protection de 2 heures par défaut et ne vide pas une Corbeille existante au premier lancement, mais évaluez le risque vous-même et sauvegardez les données importantes. L'auteur ne saurait être tenu responsable de toute perte de données liée à l'utilisation de ce logiciel.

## License

[MIT](LICENSE) © 2026 [zaowuhub](https://zaowuhub.com)
