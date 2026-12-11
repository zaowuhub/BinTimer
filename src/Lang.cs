using System;
using System.Collections.Generic;

namespace BinTimer
{
    /// <summary>
    /// 界面文案表：一个 key 一份多语言数组（顺序与 <see cref="Codes"/> 一致）。
    /// 语言切换只改 Lang.Code，然后由 Lang.Changed 通知各窗口重新取文案，
    /// 不需要重建控件、也不会丢掉用户正在编辑的数值。
    /// </summary>
    internal static class Lang
    {
        public const string Zh = "zh";
        public const string En = "en";

        /// <summary>受支持的语言代码（列顺序，所有文案数组按此顺序排列）。</summary>
        public static readonly string[] Codes = { "zh", "en", "ja", "ko", "pt", "es", "fr", "it", "ru" };

        /// <summary>语言在切换菜单里显示的名称。</summary>
        public static readonly string[] Names =
        {
            "简体中文", "English", "日本語", "한국어", "Português",
            "Español", "Français", "Italiano", "Русский"
        };

        /// <summary>标题栏语言按钮上显示的短标签。</summary>
        private static readonly string[] Shorts = { "中", "EN", "日", "한", "PT", "ES", "FR", "IT", "RU" };

        private static string _code = Zh;

        /// <summary>语言变化时触发（托盘菜单、设置窗口、记录窗口都靠它刷新）。</summary>
        public static event EventHandler Changed;

        public static string Code
        {
            get { return _code; }
        }

        public static bool IsEn
        {
            get { return _code == En; }
        }

        /// <summary>当前语言在 <see cref="Codes"/> 里的下标；未知语言回落到简体中文。</summary>
        public static int Index
        {
            get
            {
                int i = Array.IndexOf(Codes, _code);
                return i < 0 ? 0 : i;
            }
        }

        public static void Set(string code)
        {
            _code = Array.IndexOf(Codes, code) >= 0 ? code : Zh;
        }

        /// <summary>判断语言代码是否受支持。</summary>
        public static bool IsKnown(string code)
        {
            return Array.IndexOf(Codes, code) >= 0;
        }

        /// <summary>切换语言并通知所有窗口；返回值是切换后的语言代码。</summary>
        public static string SetAndNotify(string code)
        {
            Set(code);
            if (Changed != null) Changed(null, EventArgs.Empty);
            return _code;
        }

        public static string T(string key)
        {
            string[] v;
            if (!Map.TryGetValue(key, out v) || v == null) return key;
            int i = Index;
            if (v.Length > i) return v[i];
            if (v.Length > 1) return v[1]; // 缺译时先回落到英文
            return v[0];
        }

        public static string F(string key, params object[] args)
        {
            string s = T(key);
            for (int i = 0; i < args.Length; i++)
            {
                s = s.Replace("{" + i + "}", args[i] == null ? "" : args[i].ToString());
            }
            return s;
        }

        /// <summary>标题栏语言按钮的短标签。</summary>
        public static string SwitchLabel
        {
            get { return Shorts[Index]; }
        }

        private static readonly Dictionary<string, string[]> Map = BuildMap();

        private static Dictionary<string, string[]> BuildMap()
        {
            Dictionary<string, string[]> m = new Dictionary<string, string[]>(StringComparer.Ordinal);

            // -------- 通用 --------
            m["rb"] = new string[]
            {
                "回收站", "Recycle bin", "ごみ箱", "휴지통", "Lixeira",
                "Papelera", "Corbeille", "Cestino", "Корзина"
            };

            // -------- 托盘 --------
            m["trayName"] = new string[]
            {
                "BinTimer 回收站自动清理", "BinTimer · recycle bin cleaner", "BinTimer · ごみ箱クリーナー",
                "BinTimer · 휴지통 정리기", "BinTimer · limpador de lixeira", "BinTimer · limpiador de papelera",
                "BinTimer · nettoyeur de corbeille", "BinTimer · pulitore cestino", "BinTimer · очистка корзины"
            };
            m["menuScanning"] = new string[]
            {
                "回收站：统计中…", "Recycle bin: scanning…", "ごみ箱：集計中…", "휴지통: 집계 중…",
                "Lixeira: contando…", "Papelera: contando…", "Corbeille : analyse…",
                "Cestino: conteggio…", "Корзина: подсчёт…"
            };
            m["menuCleanNow"] = new string[]
            {
                "立即清理回收站", "Empty recycle bin now", "今すぐごみ箱を空にする", "지금 휴지통 비우기",
                "Esvaziar lixeira agora", "Vaciar papelera ahora", "Vider la corbeille maintenant",
                "Svuota il cestino ora", "Очистить корзину"
            };
            m["menuSettings"] = new string[]
            {
                "设置…", "Settings…", "設定…", "설정…", "Configurações…",
                "Ajustes…", "Paramètres…", "Impostazioni…", "Настройки…"
            };
            m["menuHistory"] = new string[]
            {
                "清理记录…", "History…", "履歴…", "기록…", "Histórico…",
                "Historial…", "Historique…", "Cronologia…", "История…"
            };
            m["menuPreview"] = new string[]
            {
                "试运行（看看会清掉什么）", "Dry run (see what would go)", "試運転（何が消えるか確認）",
                "시험 실행 (삭제될 항목 확인)", "Simular (ver o que seria removido)",
                "Simulación (ver qué se borraría)", "Test (voir ce qui serait supprimé)",
                "Prova (cosa verrebbe eliminato)", "Пробный прогон (что удалится)"
            };
            m["menuLastPlan"] = new string[]
            {
                "上次清理清单", "Last clean list", "前回の清掃リスト", "마지막 정리 목록",
                "Lista da última limpeza", "Lista de la última limpieza", "Liste du dernier nettoyage",
                "Elenco ultima pulizia", "Список последней очистки"
            };
            m["menuOpenBin"] = new string[]
            {
                "打开回收站", "Open recycle bin", "ごみ箱を開く", "휴지통 열기",
                "Abrir lixeira", "Abrir papelera", "Ouvrir la corbeille",
                "Apri il cestino", "Открыть корзину"
            };
            m["menuAutoOn"] = new string[]
            {
                "启用自动清理", "Enable auto clean", "自動清掃を有効化", "자동 정리 켜기",
                "Ativar limpeza automática", "Activar limpieza automática", "Activer le nettoyage auto",
                "Attiva pulizia automatica", "Включить автоочистку"
            };
            m["menuAutoOff"] = new string[]
            {
                "已暂停自动清理（点击恢复）", "Auto clean paused (click to resume)", "自動清掃を停止中（クリックで再開）",
                "자동 정리 일시정지(클릭하여 재개)", "Limpeza automática pausada (clique para retomar)",
                "Limpieza automática en pausa (clic para reanudar)", "Nettoyage auto en pause (clic pour reprendre)",
                "Pulizia automatica in pausa (clic per riprendere)", "Автоочистка на паузе (нажмите, чтобы возобновить)"
            };
            m["menuStartup"] = new string[]
            {
                "开机自动启动", "Start with Windows", "Windows 起動時に開始", "Windows 시작 시 실행",
                "Iniciar com o Windows", "Iniciar con Windows", "Démarrer avec Windows",
                "Avvia con Windows", "Запускать с Windows"
            };
            m["menuConfigDir"] = new string[]
            {
                "打开配置目录", "Open config folder", "設定フォルダを開く", "설정 폴더 열기",
                "Abrir pasta de configuração", "Abrir carpeta de configuración", "Ouvrir le dossier de config",
                "Apri cartella config", "Открыть папку настроек"
            };
            m["menuUpdate"] = new string[]
            {
                "检查更新…", "Check for updates…", "更新を確認…", "업데이트 확인…",
                "Verificar atualizações…", "Buscar actualizaciones…", "Rechercher les mises à jour…",
                "Controlla aggiornamenti…", "Проверить обновления…"
            };
            m["menuExit"] = new string[]
            {
                "退出", "Exit", "終了", "종료", "Sair", "Salir", "Quitter", "Esci", "Выход"
            };
            m["menuUpdateChecking"] = new string[]
            {
                "正在检查更新…", "Checking for updates…", "更新を確認中…", "업데이트 확인 중…",
                "Verificando atualizações…", "Buscando actualizaciones…", "Recherche des mises à jour…",
                "Controllo aggiornamenti…", "Проверка обновлений…"
            };
            m["menuUpdateFound"] = new string[]
            {
                "发现新版本 v{0}，点击更新", "v{0} available — click to update", "新バージョン v{0} あり（クリックで更新）",
                "새 버전 v{0} 있음 (클릭하여 업데이트)", "Nova versão v{0} — clique para atualizar",
                "Nueva versión v{0} — clic para actualizar", "v{0} disponible — cliquer pour mettre à jour",
                "Nuova versione v{0} — clicca per aggiornare", "Доступна v{0} — нажмите для обновления"
            };
            m["menuUpdateDownload"] = new string[]
            {
                "正在下载 v{0}…", "Downloading v{0}…", "v{0} をダウンロード中…", "v{0} 다운로드 중…",
                "Baixando v{0}…", "Descargando v{0}…", "Téléchargement de v{0}…",
                "Download di v{0}…", "Загрузка v{0}…"
            };
            m["menuUpdateRestart"] = new string[]
            {
                "重启完成更新…", "Restarting to update…", "再起動して更新…", "재시작하여 업데이트…",
                "Reiniciando para atualizar…", "Reiniciando para actualizar…", "Redémarrage pour mise à jour…",
                "Riavvio per aggiornare…", "Перезапуск для обновления…"
            };

            m["tipCleaning"] = new string[]
            {
                "BinTimer｜正在清理回收站…", "BinTimer | cleaning recycle bin…", "BinTimer｜ごみ箱を清掃中…",
                "BinTimer｜휴지통 정리 중…", "BinTimer | limpando lixeira…", "BinTimer | limpiando papelera…",
                "BinTimer | nettoyage de la corbeille…", "BinTimer | pulizia cestino…", "BinTimer | очистка корзины…"
            };
            m["tipPaused"] = new string[]
            {
                "（自动清理已暂停）", " (auto clean paused)", "（自動清掃は停止中）", "(자동 정리 일시정지)",
                " (limpeza automática pausada)", " (limpieza automática en pausa)", " (nettoyage auto en pause)",
                " (pulizia automatica in pausa)", " (автоочистка на паузе)"
            };

            // -------- 清理提示 --------
            m["msgEmptyBin"] = new string[]
            {
                "回收站已经是空的了。", "The recycle bin is already empty.", "ごみ箱はすでに空です。",
                "휴지통이 이미 비어 있습니다.", "A lixeira já está vazia.", "La papelera ya está vacía.",
                "La corbeille est déjà vide.", "Il cestino è già vuoto.", "Корзина уже пуста."
            };
            m["msgConfirmClean"] = new string[]
            {
                "确定要清空回收站吗？\r\n\r\n当前：{0} / {1}\r\n此操作不可撤销。{2}",
                "Empty the recycle bin now?\r\n\r\nCurrent: {0} / {1}\r\nThis cannot be undone.{2}",
                "ごみ箱を空にしますか？\r\n\r\n現在：{0} / {1}\r\nこの操作は元に戻せません。{2}",
                "휴지통을 비울까요?\r\n\r\n현재: {0} / {1}\r\n이 작업은 되돌릴 수 없습니다.{2}",
                "Esvaziar a lixeira agora?\r\n\r\nAtual: {0} / {1}\r\nNão dá para desfazer.{2}",
                "¿Vaciar la papelera ahora?\r\n\r\nActual: {0} / {1}\r\nNo se puede deshacer.{2}",
                "Vider la corbeille maintenant ?\r\n\r\nActuel : {0} / {1}\r\nAction irréversible.{2}",
                "Vuoi svuotare il cestino?\r\n\r\nAttuale: {0} / {1}\r\nOperazione irreversibile.{2}",
                "Очистить корзину?\r\n\r\nСейчас: {0} / {1}\r\nДействие необратимо.{2}"
            };
            m["msgConfirmCleanSys"] = new string[]
            {
                "\r\n将以管理员身份执行（会弹出一次授权）。", "\r\nWill run as administrator (one elevation prompt).",
                "\r\n管理者権限で実行されます（一度権限確認が出ます）。", "\r\n관리자 권한으로 실행됩니다(권한 확인 한 번 표시).",
                "\r\nExecutará como administrador (uma autorização).", "\r\nSe ejecutará como administrador (un aviso).",
                "\r\nS'exécutera en administrateur (une demande d'autorisation).", "\r\nVerrà eseguito come amministratore (una richiesta).",
                "\r\nЗапуск от имени администратора (одно разрешение)."
            };

            m["balloonAutoTitle"] = new string[]
            {
                "已自动清理回收站", "Recycle bin cleaned automatically", "ごみ箱を自動で清掃しました",
                "휴지통이 자동으로 정리되었습니다", "Lixeira limpa automaticamente", "Papelera limpiada automáticamente",
                "Corbeille nettoyée automatiquement", "Cestino svuotato automaticamente", "Корзина очищена автоматически"
            };
            m["balloonManualTitle"] = new string[]
            {
                "已清理回收站", "Recycle bin cleaned", "ごみ箱を清掃しました", "휴지통이 정리되었습니다",
                "Lixeira limpa", "Papelera limpiada", "Corbeille nettoyée", "Cestino svuotato", "Корзина очищена"
            };
            m["balloonBody"] = new string[]
            {
                "释放 {0}，清除 {1}。", "Freed {0}, removed {1}.", "解放 {0}、{1} 件を削除しました。",
                "{0} 확보, {1}개 삭제.", "Libertado {0}, removido {1}.", "Liberado {0}, eliminado {1}.",
                "{0} libérés, {1} éléments supprimés.", "Liberato {0}, rimossi {1}.", "Освобождено {0}, удалено {1}."
            };
            m["balloonKeptLine"] = new string[]
            {
                "\r\n保留了最近删除的 {0} 项。", "\r\nKept {0} recently deleted item(s).",
                "\r\n最近削除の {0} 件を保護しました。", "\r\n최근 삭제 {0}개를 보호했습니다.",
                "\r\nMantidos {0} itens recentes.", "\r\nSe han conservado {0} elementos recientes.",
                "\r\n{0} éléments récents conservés.", "\r\nMantenuti {0} elementi recenti.",
                "\r\nСохранено {0} недавно удалённых."
            };
            m["balloonLeftLine"] = new string[]
            {
                "\r\n仍有 {0} 未清掉。", "\r\n{0} item(s) still remain.", "\r\n{0} 件が残っています。",
                "\r\n{0}개가 남아 있습니다.", "\r\nRestam {0}.", "\r\nQuedan {0}.",
                "\r\n{0} éléments restants.", "\r\n{0} elementi rimasti.", "\r\nОсталось {0}."
            };
            m["balloonKeepTitle"] = new string[]
            {
                "暂不清空回收站", "Recycle bin left alone", "ごみ箱は空にしませんでした",
                "휴지통을 비우지 않았습니다", "Lixeira mantida", "Papelera conservada",
                "Corbeille conservée", "Cestino conservato", "Корзина не тронута"
            };
            m["balloonKeepBody"] = new string[]
            {
                "回收站里的 {0} 项都是最近删除的，已按保护规则保留。",
                "{0} item(s) were deleted recently and kept by the protection rule.",
                "ごみ箱の {0} 件は最近削除されたため、保護ルールで残しました。",
                "휴지통의 {0}개는 최근 삭제되어 보호 규칙으로 보존했습니다.",
                "{0} itens foram excluídos recentemente e mantidos pela regra de proteção.",
                "{0} elementos se borraron recientemente y se conservaron por la regla.",
                "{0} éléments récents ont été conservés par la règle de protection.",
                "{0} elementi sono recenti e sono stati mantenuti dalla regola di protezione.",
                "{0} недавно удалённых сохранены по правилу защиты."
            };
            m["balloonSysFailTitle"] = new string[]
            {
                "以管理员身份清理失败", "Administrator clean failed", "管理者権限での清掃に失敗",
                "관리자 정리 실패", "Limpeza como administrador falhou", "Limpieza como administrador falló",
                "Nettoyage administrateur échoué", "Pulizia amministratore non riuscita", "Очистка от администратора не удалась"
            };
            m["balloonBlockTitle"] = new string[]
            {
                "清理被 {0} 拦截", "Cleaning blocked by {0}", "清掃が {0} にブロックされました",
                "정리가 {0}에 의해 차단되었습니다", "Limpeza bloqueada por {0}", "Limpieza bloqueada por {0}",
                "Nettoyage bloqué par {0}", "Pulizia bloccata da {0}", "Очистка заблокирована: {0}"
            };
            m["balloonBlockBody"] = new string[]
            {
                "删除请求被安全软件拒绝（连新建的测试文件都删不掉）。\r\n请把 BinTimer.exe 加入 {0} 的信任区，或在它的防护设置里关闭“回收站/文件保护”。",
                "The delete request was refused (even a freshly created test file could not be removed).\r\nAdd BinTimer.exe to the trusted list of {0}, or turn off its “recycle bin / file protection”.",
                "削除要求がセキュリティソフトに拒否されました（新規テストファイルも削除不可）。\r\nBinTimer.exe を {0} の信頼リストに追加するか、保護設定の「ごみ箱／ファイル保護」をオフにしてください。",
                "삭제 요청이 보안 소프트웨어에 거부되었습니다(새 테스트 파일도 삭제 불가).\r\nBinTimer.exe를 {0} 신뢰 목록에 추가하거나 보호 설정에서 “휴지통/파일 보호”를 끄세요.",
                "A exclusão foi recusada (nem mesmo um arquivo de teste novo pôde ser removido).\r\nAdicione o BinTimer.exe à lista confiável do {0} ou desative a “proteção da lixeira/arquivos”.",
                "La eliminación fue rechazada (ni siquiera un archivo de prueba nuevo pudo borrarse).\r\nAñade BinTimer.exe a la lista de confianza de {0} o desactiva su “protección de papelera/archivos”.",
                "La suppression a été refusée (même un fichier de test neuf n'a pas pu être effacé).\r\nAjoutez BinTimer.exe à la liste de confiance de {0}, ou désactivez sa « protection corbeille / fichiers ».",
                "L'eliminazione è stata rifiutata (non si è potuto cancellare nemmeno un file di prova nuovo).\r\nAggiungi BinTimer.exe all'elenco attendibile di {0} o disattiva la “protezione cestino/file”.",
                "Запрос на удаление отклонён защитой (не удалось удалить даже новый тестовый файл).\r\nДобавьте BinTimer.exe в доверенные {0} или отключите «защиту корзины/файлов» в его настройках."
            };
            m["balloonPausedTitle"] = new string[]
            {
                "已暂停自动清理", "Auto clean paused", "自動清掃を停止しました", "자동 정리가 일시정지되었습니다",
                "Limpeza automática pausada", "Limpieza automática en pausa", "Nettoyage auto en pause",
                "Pulizia automatica in pausa", "Автоочистка на паузе"
            };
            m["balloonPausedBody"] = new string[]
            {
                "多次清理都没有删掉任何项目，自动清理已暂停。\r\n右键托盘图标 → 设置 可重新开启。",
                "Several attempts removed nothing, so auto clean is paused.\r\nRight-click the tray icon → Settings to turn it back on.",
                "何度か清掃しても項目が削除できなかったため、自動清掃を停止しました。\r\nトレイアイコンを右クリック → 設定 で再開できます。",
                "여러 번 정리해도 항목이 삭제되지 않아 자동 정리가 일시정지되었습니다.\r\n트레이 아이콘 우클릭 → 설정에서 다시 켤 수 있습니다.",
                "Várias tentativas não removeram nada, então a limpeza automática pausou.\r\nClique com o botão direito no ícone → Configurações para reativar.",
                "Varios intentos no borraron nada, así que la limpieza automática está en pausa.\r\nClic derecho en el icono → Ajustes para reactivarla.",
                "Plusieurs tentatives n'ont rien supprimé, le nettoyage auto est en pause.\r\nClic droit sur l'icône → Paramètres pour le réactiver.",
                "Diversi tentativi non hanno eliminato nulla, la pulizia automatica è in pausa.\r\nFai clic con il tasto destro sull'icona → Impostazioni per riattivarla.",
                "Несколько попыток ничего не удалили, автоочистка поставлена на паузу.\r\nЩёлкните значок в трее правой кнопкой → Настройки, чтобы включить снова."
            };

            m["security"] = new string[]
            {
                "安全软件", "a security tool", "セキュリティソフト", "보안 소프트웨어", "antivírus",
                "antivirus", "un outil de sécurité", "antivirus", "антивирус"
            };
            m["unknown"] = new string[]
            {
                "未知原因", "unknown reason", "不明な理由", "알 수 없는 이유", "motivo desconhecido",
                "motivo desconocido", "raison inconnue", "motivo sconosciuto", "неизвестная причина"
            };

            // -------- 清理原因（写入记录） --------
            m["reasonSize"] = new string[]
            {
                "容量达到上限", "size limit", "容量が上限に到達", "용량 한도 도달", "limite de tamanho",
                "límite de tamaño", "limite de taille", "limite di dimensione", "лимит размера"
            };
            m["reasonCount"] = new string[]
            {
                "文件数量达到上限", "item limit", "件数が上限に到達", "개수 한도 도달", "limite de itens",
                "límite de elementos", "limite d'éléments", "limite di elementi", "лимит количества"
            };
            m["reasonTime"] = new string[]
            {
                "距上次清理已到时间", "time limit", "前回から時間経過", "마지막 정리 후 시간 경과", "tempo decorrido",
                "tiempo transcurrido", "délai atteint", "tempo trascorso", "прошло время"
            };
            m["reasonManual"] = new string[]
            {
                "手动清理", "manual clean", "手動清掃", "수동 정리", "limpeza manual",
                "limpieza manual", "nettoyage manuel", "pulizia manuale", "ручная очистка"
            };
            m["reasonAuto"] = new string[]
            {
                "自动清理", "auto clean", "自動清掃", "자동 정리", "limpeza automática",
                "limpieza automática", "nettoyage auto", "pulizia automatica", "автоочистка"
            };
            m["reasonSysTag"] = new string[]
            {
                "·管理员", "·ADMIN", "·管理者", "·관리자", "·ADMIN", "·ADMIN", "·ADMIN", "·ADMIN", "·ADMIN"
            };
            m["reasonSysFail"] = new string[]
            {
                "管理员清理失败", "Administrator clean failed", "管理者清掃に失敗", "관리자 정리 실패",
                "Limpeza administrador falhou", "Limpieza administrador falló", "Nettoyage administrateur échoué",
                "Pulizia amministratore fallita", "Очистка администратором не удалась"
            };
            m["reasonBlocked"] = new string[]
            {
                "被拦截：{0}", "Blocked by {0}", "ブロック：{0}", "차단: {0}", "Bloqueado por {0}",
                "Bloqueado por {0}", "Bloqué par {0}", "Bloccato da {0}", "Заблокировано: {0}"
            };
            m["reasonKeep"] = new string[]
            {
                "·保留{0}项", "·kept {0}", "·{0}件保護", "·{0}개 보호", "·mantidos {0}",
                "·conservados {0}", "·conservés {0}", "·mantenuti {0}", "·сохранено {0}"
            };

            // -------- 更新 --------
            m["updBusy"] = new string[]
            {
                "正在处理上一次的更新请求，请稍候。", "Another update is still running, please wait.",
                "前回の更新を処理中です。しばらくお待ちください。", "이전 업데이트를 처리 중입니다. 잠시 기다려 주세요.",
                "Outra atualização ainda está em andamento, aguarde.", "Otra actualización sigue en curso, espere.",
                "Une autre mise à jour est en cours, patientez.", "Un altro aggiornamento è in corso, attendere.",
                "Предыдущее обновление ещё выполняется, подождите."
            };
            m["updToDate"] = new string[]
            {
                "已经是最新版本（v{0}）。", "You are on the latest version (v{0}).",
                "最新バージョンです（v{0}）。", "최신 버전입니다(v{0}).", "Você está na versão mais recente (v{0}).",
                "Estás en la última versión (v{0}).", "Vous avez la dernière version (v{0}).",
                "Sei alla versione più recente (v{0}).", "У вас уже последняя версия (v{0})."
            };
            m["updBalloonTitle"] = new string[]
            {
                "BinTimer 有新版本 v{0}", "BinTimer v{0} is available", "BinTimer v{0} が利用可能",
                "BinTimer v{0} 사용 가능", "BinTimer v{0} disponível", "Hay BinTimer v{0}",
                "BinTimer v{0} disponible", "BinTimer v{0} disponibile", "Доступна BinTimer v{0}"
            };
            m["updBalloonBody"] = new string[]
            {
                "右键托盘图标 → 检查更新，可以一键升级（约 {0}）。",
                "Right-click the tray icon → Check for updates to upgrade in one click (about {0}).",
                "トレイアイコンを右クリック → 更新を確認 でワンクリック更新できます（約 {0}）。",
                "트레이 아이콘 우클릭 → 업데이트 확인으로 한 번에 업그레이드할 수 있습니다(약 {0}).",
                "Clique com o botão direito no ícone → Verificar atualizações para atualizar (cerca de {0}).",
                "Clic derecho en el icono → Buscar actualizaciones para actualizar (unos {0}).",
                "Clic droit sur l'icône → Rechercher les mises à jour pour mettre à jour (environ {0}).",
                "Clic destro sull'icona → Controlla aggiornamenti per aggiornare (circa {0}).",
                "Щёлкните значок в трее правой кнопкой → Проверить обновления (около {0})."
            };
            m["updFoundTitle"] = new string[]
            {
                "发现新版本", "Update available", "新バージョンあり", "새 버전 있음", "Nova versão disponível",
                "Actualización disponible", "Mise à jour disponible", "Aggiornamento disponibile", "Доступно обновление"
            };
            m["updLineCurrent"] = new string[]
            {
                "当前版本：v{0}", "Current: v{0}", "現在のバージョン：v{0}", "현재 버전: v{0}",
                "Atual: v{0}", "Actual: v{0}", "Version actuelle : v{0}", "Versione corrente: v{0}", "Текущая: v{0}"
            };
            m["updLineLatest"] = new string[]
            {
                "最新版本：v{0}", "Latest: v{0}", "最新バージョン：v{0}", "최신 버전: v{0}",
                "Mais recente: v{0}", "Última: v{0}", "Dernière : v{0}", "Ultima: v{0}", "Последняя: v{0}"
            };
            m["updLineSize"] = new string[]
            {
                "文件大小：{0}", "Size: {0}", "サイズ：{0}", "파일 크기: {0}", "Tamanho: {0}",
                "Tamaño: {0}", "Taille : {0}", "Dimensione: {0}", "Размер: {0}"
            };
            m["updNotes"] = new string[]
            {
                "更新内容：", "What's new:", "更新内容：", "업데이트 내용:", "Novidades:",
                "Novedades:", "Nouveautés :", "Novità:", "Что нового:"
            };
            m["updAsk"] = new string[]
            {
                "现在就下载并更新？（完成后程序会自动重启）",
                "Download and update now? (The app restarts when done.)",
                "今すぐダウンロードして更新しますか？（完了後に自動再起動します）",
                "지금 다운로드하여 업데이트할까요? (완료 후 자동 재시작됩니다)",
                "Baixar e atualizar agora? (O app reinicia ao concluir.)",
                "¿Descargar y actualizar ahora? (La app se reinicia al terminar.)",
                "Télécharger et mettre à jour maintenant ? (L'application redémarre après.)",
                "Scarica e aggiorna ora? (L'app si riavvia al termine.)",
                "Скачать и обновить сейчас? (Программа перезапустится после.)"
            };
            m["updFailTitle"] = new string[]
            {
                "更新失败", "Update failed", "更新に失敗", "업데이트 실패", "Atualização falhou",
                "Actualización fallida", "Mise à jour échouée", "Aggiornamento non riuscito", "Ошибка обновления"
            };
            m["updReadyTitle"] = new string[]
            {
                "更新就绪", "Ready to update", "更新の準備完了", "업데이트 준비 완료", "Atualização pronta",
                "Actualización lista", "Mise à jour prête", "Aggiornamento pronto", "Готово к обновлению"
            };
            m["updReadyBody"] = new string[]
            {
                "v{0} 已下载并通过 SHA256 校验。\r\n\r\n点“确定”后会立即退出并替换程序文件，约 3 秒后自动重新启动。",
                "v{0} downloaded and passed SHA256 verification.\r\n\r\nClick OK to exit, replace the program file, and restart in about 3 seconds.",
                "v{0} をダウンロードし、SHA256 検証を通過しました。\r\n\r\n「OK」で終了してプログラムファイルを置き換え、約 3 秒後に自動再起動します。",
                "v{0} 다운로드 및 SHA256 검증을 통과했습니다.\r\n\r\n확인을 누르면 종료하고 프로그램 파일을 교체한 뒤 약 3초 후 자동 재시작됩니다.",
                "v{0} baixado e verificado por SHA256.\r\n\r\nClique em OK para sair, substituir o arquivo e reiniciar em cerca de 3 segundos.",
                "v{0} descargado y verificado por SHA256.\r\n\r\nPulsa OK para salir, reemplazar el archivo y reiniciar en unos 3 segundos.",
                "v{0} téléchargé et vérifié par SHA256.\r\n\r\nCliquez sur OK pour quitter, remplacer le fichier et redémarrer dans environ 3 secondes.",
                "v{0} scaricato e verificato tramite SHA256.\r\n\r\nFai clic su OK per uscire, sostituire il file e riavviare dopo circa 3 secondi.",
                "v{0} загружена и проверена по SHA256.\r\n\r\nНажмите OK, чтобы выйти, заменить файл и перезапуститься примерно через 3 секунды."
            };

            // -------- 设置窗口 --------
            m["setTitle"] = new string[] { "BinTimer", "BinTimer", "BinTimer", "BinTimer", "BinTimer", "BinTimer", "BinTimer", "BinTimer", "BinTimer" };
            m["lnkHistory"] = new string[]
            {
                "清理记录", "History", "履歴", "기록", "Histórico", "Historial", "Historique", "Cronologia", "История"
            };
            m["secAuto"] = new string[]
            {
                "自动清理", "AUTO CLEAN", "自動清掃", "자동 정리", "LIMPEZA AUTO", "LIMPIEZA AUTO",
                "NETTOYAGE AUTO", "PULIZIA AUTO", "АВТООЧИСТКА"
            };
            m["secOpt"] = new string[]
            {
                "选项", "OPTIONS", "オプション", "옵션", "OPÇÕES", "OPCIONES", "OPTIONS", "OPZIONI", "ОПЦИИ"
            };
            m["ruleSize"] = new string[]
            {
                "占用容量达到", "Size over", "容量が", "용량이", "Tamanho acima de", "Tamaño superior a",
                "Taille au-delà de", "Dimensione oltre", "Размер свыше"
            };
            m["ruleCount"] = new string[]
            {
                "文件数量达到", "Items over", "件数が", "개수가", "Itens acima de", "Elementos superiores a",
                "Nombre au-delà de", "Elementi oltre", "Количество свыше"
            };
            m["ruleTime"] = new string[]
            {
                "距上次清理超过", "Last clean over", "前回から", "마지막 정리 후", "Última limpeza há",
                "Última limpieza hace", "Dernier nettoyage", "Ultima pulizia oltre", "С момента очистки"
            };
            m["unitItems"] = new string[]
            {
                "项", "items", "件", "개", "itens", "elementos", "éléments", "elementi", "шт"
            };
            m["unitHours"] = new string[]
            {
                "小时", "hours", "時間", "시간", "horas", "horas", "heures", "ore", "ч"
            };
            m["optNotify"] = new string[]
            {
                "清理后弹出通知", "Notify after cleaning", "清掃後に通知を表示", "정리 후 알림 표시",
                "Notificar após a limpeza", "Notificar tras la limpieza", "Notifier après le nettoyage",
                "Notifica dopo la pulizia", "Уведомлять после очистки"
            };
            m["optStartup"] = new string[]
            {
                "开机自动启动", "Start with Windows", "Windows 起動時に開始", "Windows 시작 시 실행",
                "Iniciar com o Windows", "Iniciar con Windows", "Démarrer avec Windows",
                "Avvia con Windows", "Запускать с Windows"
            };
            m["optSystem"] = new string[]
            {
                "以管理员身份清理", "Clean as administrator", "管理者権限で清掃", "관리자 권한으로 정리",
                "Limpar como administrador", "Limpiar como administrador", "Nettoyer en administrateur",
                "Pulisci come amministratore", "Очистка от админа"
            };
            m["hintUac"] = new string[] { "", "", "", "", "", "", "", "", "" };
            m["keepLabel"] = new string[]
            {
                "保护最近", "Protect last", "最近を保護", "최근 보호", "Proteger últimos", "Proteger últimos",
                "Protéger les derniers", "Proteggi ultimi", "Защита новых"
            };
            m["keepUnit"] = new string[]
            {
                "小时内删除", "hours", "時間以内に削除", "시간 이내 삭제", "horas", "horas",
                "heures", "ore", "ч"
            };
            m["intLabel"] = new string[]
            {
                "检查间隔", "Check interval", "チェック間隔", "확인 주기", "Intervalo",
                "Intervalo", "Intervalle", "Intervallo", "Интервал"
            };
            m["unitSec"] = new string[]
            {
                "秒", "sec", "秒", "초", "seg", "seg", "s", "sec", "сек"
            };
            m["btnCleanNow"] = new string[]
            {
                "立即清理", "Clean now", "今すぐ清掃", "지금 정리", "Limpar agora", "Limpiar ahora",
                "Nettoyer", "Pulisci ora", "Очистить"
            };
            m["btnCleaning"] = new string[]
            {
                "清理中…", "Cleaning…", "清掃中…", "정리 중…", "Limpando…", "Limpiando…",
                "Nettoyage…", "Pulizia…", "Очистка…"
            };
            m["btnCancel"] = new string[]
            {
                "取消", "Cancel", "キャンセル", "취소", "Cancelar", "Cancelar", "Annuler", "Annulla", "Отмена"
            };
            m["btnSave"] = new string[]
            {
                "保存", "Save", "保存", "저장", "Salvar", "Guardar", "Enregistrer", "Salva", "Сохранить"
            };
            m["msgSaved"] = new string[]
            {
                "保存成功", "Saved", "保存しました", "저장되었습니다", "Salvo", "Guardado",
                "Enregistré", "Salvato", "Сохранено"
            };
            m["rbStatus"] = new string[]
            {
                "回收站  {0} · {1}", "Recycle bin  {0} · {1}", "ごみ箱  {0} · {1}", "휴지통  {0} · {1}",
                "Lixeira  {0} · {1}", "Papelera  {0} · {1}", "Corbeille  {0} · {1}",
                "Cestino  {0} · {1}", "Корзина  {0} · {1}"
            };
            m["footNever"] = new string[]
            {
                "尚未清理", "Never cleaned", "未清掃", "정리한 적 없음", "Nunca limpa", "Nunca limpiada",
                "Jamais nettoyée", "Mai pulito", "Не очищалась"
            };
            m["footLast"] = new string[]
            {
                "上次清理 {0}", "Last clean {0}", "前回 {0}", "마지막 정리 {0}", "Última limpeza {0}",
                "Última limpieza {0}", "Dernier nettoyage {0}", "Ultima pulizia {0}", "Последняя очистка {0}"
            };
            m["modeSys"] = new string[]
            {
                "管理员模式", "Administrator mode", "管理者モード", "관리자 모드", "Modo administrador",
                "Modo administrador", "Mode administrateur", "Modalità amministratore", "Режим администратора"
            };
            m["modeOn"] = new string[]
            {
                "自动清理运行中", "Auto clean running", "自動清掃中", "자동 정리 실행 중", "Limpeza automática ativa",
                "Limpieza automática activa", "Nettoyage auto actif", "Pulizia automatica attiva", "Автоочистка работает"
            };
            m["modeOff"] = new string[]
            {
                "自动清理已暂停", "Auto clean paused", "自動清掃停止中", "자동 정리 일시정지", "Limpeza automática pausada",
                "Limpieza automática en pausa", "Nettoyage auto en pause", "Pulizia automatica in pausa", "Автоочистка на паузе"
            };
            m["msgNeedRule"] = new string[]
            {
                "请至少启用一条清理规则。\r\n如暂时不想自动清理，可在托盘菜单里暂停。",
                "Enable at least one rule.\r\nTo pause auto cleaning for a while, use the tray menu.",
                "少なくとも1つの清掃ルールを有効にしてください。\r\n自動清掃を止めたい場合はトレイメニューで一時停止できます。",
                "최소 한 가지 정리 규칙을 활성화하세요.\r\n자동 정리를 잠시 중단하려면 트레이 메뉴에서 일시정지하세요.",
                "Ative pelo menos uma regra.\r\nPara pausar a limpeza automática, use o menu da bandeja.",
                "Activa al menos una regla.\r\nPara pausar la limpieza automática, usa el menú de la bandeja.",
                "Activez au moins une règle.\r\nPour mettre le nettoyage auto en pause, utilisez le menu de la barre des tâches.",
                "Attiva almeno una regola.\r\nPer mettere in pausa la pulizia automatica, usa il menu nel vassoio.",
                "Включите хотя бы одно правило.\r\nЧтобы приостановить автоочистку, используйте меню в трее."
            };
            m["msgStartupFail"] = new string[]
            {
                "设置开机启动失败，可能被安全软件拦截。", "Could not change auto-start; a security tool may have blocked it.",
                "自動起動の設定に失敗しました。セキュリティソフトにブロックされた可能性があります。",
                "시작 프로그램 설정에 실패했습니다. 보안 소프트웨어가 차단했을 수 있습니다.",
                "Não foi possível definir o início automático; pode ter sido bloqueado por um antivírus.",
                "No se pudo cambiar el inicio automático; puede haberlo bloqueado un antivirus.",
                "Impossible de modifier le démarrage ; un outil de sécurité a peut-être bloqué.",
                "Impossibile impostare l'avvio automatico; un antivirus potrebbe averlo bloccato.",
                "Не удалось изменить автозапуск; возможно, заблокировано антивирусом."
            };
            m["footEmpty"] = new string[]
            {
                "回收站是空的，无需清理", "Recycle bin is empty — nothing to clean", "ごみ箱は空で清掃不要です",
                "휴지통이 비어 있어 정리할 것이 없습니다", "Lixeira vazia — nada a limpar",
                "Papelera vacía — nada que limpiar", "Corbeille vide — rien à nettoyer",
                "Cestino vuoto — niente da pulire", "Корзина пуста — очищать нечего"
            };
            m["footCleaning"] = new string[]
            {
                "正在清空回收站，请稍候…", "Emptying the recycle bin, please wait…", "ごみ箱を空にしています…",
                "휴지통을 비우는 중…", "Esvaziando a lixeira, aguarde…", "Vaciando la papelera, espere…",
                "Vidage de la corbeille, patientez…", "Svuotamento del cestino, attendere…",
                "Очистка корзины, подождите…"
            };
            m["footErr"] = new string[]
            {
                "清理出错：{0}", "Clean failed: {0}", "清掃エラー：{0}", "정리 오류: {0}",
                "Falha na limpeza: {0}", "Error de limpieza: {0}", "Échec du nettoyage : {0}",
                "Pulizia non riuscita: {0}", "Ошибка очистки: {0}"
            };
            m["footCleaned"] = new string[]
            {
                "已清理 {0} · {1}", "Cleaned {0} · {1}", "清掃済 {0} · {1}", "정리됨 {0} · {1}",
                "Limpo {0} · {1}", "Limpiado {0} · {1}", "Nettoyé {0} · {1}",
                "Pulito {0} · {1}", "Очищено {0} · {1}"
            };
            m["footKeptTail"] = new string[]
            {
                " · 保留 {0} 项", " · kept {0}", " · {0}件保護", " · {0}개 보호", " · mantidos {0}",
                " · conservados {0}", " · conservés {0}", " · mantenuti {0}", " · сохранено {0}"
            };
            m["footLeftTail"] = new string[]
            {
                " · 剩 {0}", " · {0} left", " · {0}件残り", " · {0}개 남음", " · restam {0}",
                " · quedan {0}", " · {0} restants", " · {0} rimasti", " · осталось {0}"
            };
            m["footKept"] = new string[]
            {
                "这 {0} 项都是最近删除的，已按保护规则保留",
                "All {0} item(s) were deleted recently and kept by the protection rule",
                "この {0} 件は最近削除され、保護ルールで残しました",
                "{0}개는 최근 삭제되어 보호 규칙으로 보존했습니다",
                "Os {0} itens foram excluídos recentemente e mantidos pela regra de proteção",
                "Los {0} elementos se borraron recientemente y se conservaron por la regla",
                "Les {0} éléments récents ont été conservés par la règle de protection",
                "I {0} elementi sono recenti e sono stati mantenuti dalla regola di protezione",
                "{0} недавно удалённых сохранены по правилу защиты"
            };
            m["footSysFail"] = new string[]
            {
                "以管理员身份清理失败：{0}", "Administrator clean failed: {0}", "管理者権限での清掃失敗：{0}",
                "관리자 정리 실패: {0}", "Limpeza como administrador falhou: {0}",
                "Limpieza como administrador falló: {0}", "Nettoyage administrateur échoué : {0}",
                "Pulizia amministratore fallita: {0}", "Очистка администратором не удалась: {0}"
            };
            m["footBlocked"] = new string[]
            {
                "清理被 {0} 拦截，请勾选上方“以管理员身份清理”后重试",
                "Blocked by {0}. Tick “Clean as administrator” above and retry.",
                "清掃が {0} にブロックされました。上の「管理者権限で清掃」にチェックして再試行してください。",
                "정리가 {0}에 의해 차단되었습니다. 위의 “관리자 권한으로 정리”를 선택하고 다시 시도하세요.",
                "Bloqueado por {0}. Marque “Limpar como administrador” acima e tente de novo.",
                "Bloqueado por {0}. Marca “Limpiar como administrador” arriba y reintenta.",
                "Bloqué par {0}. Cochez « Nettoyer en administrateur » ci-dessus et réessayez.",
                "Bloccato da {0}. Seleziona “Pulisci come amministratore” sopra e riprova.",
                "Заблокировано: {0}. Включите «Очистка от имени администратора» выше и повторите."
            };
            m["footNoDelete"] = new string[]
            {
                "没有删除任何项目，可能被占用或需要更高权限",
                "Nothing was deleted — in use, or needs higher privileges",
                "項目を削除できませんでした。使用中か、より高い権限が必要です。",
                "삭제된 항목이 없습니다. 사용 중이거나 더 높은 권한이 필요합니다.",
                "Nada foi excluído — em uso ou precisa de privilégios maiores",
                "No se borró nada — en uso o se necesitan más privilegios",
                "Rien n'a été supprimé — fichier utilisé ou droits insuffisants",
                "Nessun elemento eliminato — in uso o privilegi insufficienti",
                "Ничего не удалено — файл занят или нужны права выше"
            };

            // -------- 清理记录窗口 --------
            m["hisTitle"] = new string[]
            {
                "清理记录", "Clean history", "清掃履歴", "정리 기록", "Histórico de limpeza",
                "Historial de limpieza", "Historique de nettoyage", "Cronologia pulizia", "История очистки"
            };
            m["hisClear"] = new string[]
            {
                "清空记录", "Clear all", "履歴を消去", "기록 비우기", "Limpar histórico",
                "Borrar historial", "Effacer tout", "Cancella cronologia", "Очистить историю"
            };
            m["hisEmpty"] = new string[]
            {
                "还没有清理记录", "No records yet", "清掃履歴はまだありません", "정리 기록이 없습니다",
                "Sem histórico ainda", "Sin registros aún", "Aucun historique pour le moment",
                "Nessuna cronologia ancora", "Записей пока нет"
            };
            m["hisSumNone"] = new string[]
            {
                "暂无记录", "No records", "履歴なし", "기록 없음", "Sem registros", "Sin registros",
                "Aucun enregistrement", "Nessun record", "Нет записей"
            };
            m["hisSum"] = new string[]
            {
                "共 {0} 条   ·   累计释放 {1}   ·   {2}",
                "{0} records   ·   freed {1}   ·   {2}",
                "計 {0} 件   ·   解放 {1}   ·   {2}",
                "총 {0}건   ·   확보 {1}   ·   {2}",
                "{0} registros   ·   liberado {1}   ·   {2}",
                "{0} registros   ·   liberado {1}   ·   {2}",
                "{0} enregistrements   ·   {1} libérés   ·   {2}",
                "{0} record   ·   liberato {1}   ·   {2}",
                "{0} записей   ·   освобождено {1}   ·   {2}"
            };
            m["hisClearConfirm"] = new string[]
            {
                "确定清空全部清理记录吗？\r\n\r\n只删除记录文本，不会影响回收站里的文件。",
                "Clear the whole history?\r\n\r\nOnly the log text is deleted; files in the recycle bin are untouched.",
                "清掃履歴をすべて消去しますか？\r\n\r\n履歴テキストだけを削除し、ごみ箱のファイルには影響しません。",
                "모든 정리 기록을 지울까요?\r\n\r\n기록 텍스트만 삭제되며 휴지통 파일에는 영향을 주지 않습니다.",
                "Limpar todo o histórico?\r\n\r\nApenas o registro é excluído; os arquivos da lixeira não são tocados.",
                "¿Borrar todo el historial?\r\n\r\nSolo se elimina el registro; los archivos de la papelera no se tocan.",
                "Effacer tout l'historique ?\r\n\r\nSeul le journal est supprimé ; les fichiers de la corbeille restent intacts.",
                "Cancellare tutta la cronologia?\r\n\r\nViene eliminato solo il registro; i file del cestino restano integri.",
                "Очистить всю историю?\r\n\r\nУдаляется только журнал; файлы в корзине не затрагиваются."
            };
            m["hisClose"] = new string[]
            {
                "关闭", "Close", "閉じる", "닫기", "Fechar", "Cerrar", "Fermer", "Chiudi", "Закрыть"
            };
            m["hisFreed"] = new string[]
            {
                "释放 {0}   ·   清除 {1}", "Freed {0}   ·   removed {1}", "解放 {0}   ·   削除 {1}",
                "확보 {0}   ·   삭제 {1}", "Liberado {0}   ·   removido {1}", "Liberado {0}   ·   eliminado {1}",
                "{0} libérés   ·   {1} supprimés", "Liberato {0}   ·   rimossi {1}", "Освобождено {0}   ·   удалено {1}"
            };
            m["hisLeft"] = new string[]
            {
                "   ·   剩余 {0}", "   ·   {0} left", "   ·   {0}件残り", "   ·   {0}개 남음",
                "   ·   restam {0}", "   ·   quedan {0}", "   ·   {0} restants", "   ·   {0} rimasti",
                "   ·   осталось {0}"
            };
            m["hisKept"] = new string[]
            {
                "   ·   保留 {0}", "   ·   kept {0}", "   ·   {0}件保護", "   ·   {0}개 보호",
                "   ·   mantidos {0}", "   ·   conservados {0}", "   ·   conservés {0}",
                "   ·   mantenuti {0}", "   ·   сохранено {0}"
            };

            // -------- 标题栏 --------
            m["barLangTip"] = new string[]
            {
                "界面语言", "Interface language", "表示言語", "언어", "Idioma da interface",
                "Idioma de la interfaz", "Langue de l'interface", "Lingua interfaccia", "Язык интерфейса"
            };
            m["barMinTip"] = new string[]
            {
                "最小化到托盘", "Minimize to tray", "トレイに最小化", "트레이로 최소화",
                "Minimizar para a bandeja", "Minimizar a la bandeja", "Réduire dans la barre des tâches",
                "Minimizza nel vassoio", "Свернуть в трей"
            };

            // -------- 新增：提示气泡 / 内联文案 --------
            m["tipSystem"] = new string[]
            {
                "以管理员身份执行清理：由提权子进程注册一次性 SYSTEM 计划任务来完成删除。用于安全软件拦截普通进程删除回收站的情况。开启后每次清理都会弹出一次授权。",
                "Elevated cleaning: an elevated child process registers a one-shot SYSTEM scheduled task to do the deleting. Use this when a security tool blocks a normal process from emptying the recycle bin. Each clean then asks for one elevation prompt.",
                "管理者権限での清掃：昇格プロセスが一度限りの SYSTEM タスクで削除します。セキュリティソフトが通常プロセスのゴミ箱削除をブロックする場合に使用。清掃ごとに一度権限確認が出ます。",
                "관리자 권한으로 정리: 승격된 자식 프로세스가 일회성 SYSTEM 작업으로 삭제합니다. 보안 소프트웨어가 일반 프로세스의 휴지통 삭제를 차단할 때 사용합니다. 정리할 때마다 권한 확인이 한 번 뜹니다.",
                "Limpeza elevada: um processo elevado registra uma tarefa SYSTEM única para excluir. Use quando um antivírus bloqueia a limpeza da lixeira por processo comum. Cada limpeza pede uma autorização.",
                "Limpieza elevada: un proceso elevado registra una tarea SYSTEM única para borrar. Úsalo cuando un antivirus bloquee el vaciado de la papelera. Cada limpieza pide un permiso.",
                "Nettoyage élevé : un processus élevé enregistre une tâche SYSTEM unique pour supprimer. À utiliser si un antivirus bloque la vidange par processus normal. Chaque nettoyage demande une autorisation.",
                "Pulizia elevata: un processo elevato registra un'attività SYSTEM monouso per eliminare. Usala quando un antivirus blocca lo svuotamento del cestino. Ogni pulizia richiede un'autorizzazione.",
                "Очистка с правами администратора: повышенный процесс регистрирует одноразовую задачу SYSTEM для удаления. Используйте, если антивирус блокирует очистку корзины обычным процессом. При каждой очистке запрашивается разрешение."
            };
            m["tipKeep"] = new string[]
            {
                "保护最近删除的文件：这段时间内删除的条目会被跳过，避免刚误删就再也找不回来。设为 0 或取消勾选即为不保护（一次全清）。",
                "Protect recently deleted files: items deleted within this window are skipped, so an accidental delete can still be undone. 0 or unchecked means no protection (everything goes).",
                "最近削除ファイルを保護: この時間内に削除した項目はスキップし、誤削除を救済します。0 またはチェック解除で保護なし（全削除）。",
                "최근 삭제 파일 보호: 이 시간 안에 삭제한 항목은 건너뛰어 실수 삭제를 복구할 수 있게 합니다. 0 또는 체크 해제 시 보호 없음(전체 삭제).",
                "Proteger itens recentes: itens excluídos neste intervalo são pulados para evitar exclusão acidental. 0 ou desmarcado = sem proteção (limpa tudo).",
                "Proteger archivos recientes: los elementos borrados en este plazo se omiten para evitar un borrado accidental. 0 o sin marcar = sin protección (se borra todo).",
                "Protéger les fichiers récents : les éléments supprimés dans ce laps de temps sont ignorés pour éviter une suppression accidentelle. 0 ou décoché = aucune protection (tout est vidé).",
                "Proteggi i file recenti: gli elementi eliminati in questo intervallo vengono saltati per recuperare un'eliminazione accidentale. 0 o non selezionato = nessuna protezione (cancella tutto).",
                "Защита недавно удалённых: элементы, удалённые за этот период, пропускаются, чтобы случайное удаление можно было отменить. 0 или снято = без защиты (удалить всё)."
            };
            m["msgNoPlan"] = new string[]
            {
                "还没有清理清单，先清理或试运行一次。", "No clean list yet - clean once or run a dry run first.",
                "清掃リストがありません。先に清掃か試運転をしてください。", "정리 목록이 없습니다. 먼저 정리하거나 시험 실행하세요.",
                "Sem lista ainda — limpe ou simule primeiro.", "Sin lista todavía; limpie o haga una simulación primero.",
                "Pas de liste pour l'instant — nettoyez ou faites un essai d'abord.", "Nessun elenco ancora — pulisci o fai una prova prima.",
                "Списка пока нет — очистите или выполните пробный прогон."
            };
            m["sep"] = new string[]
            {
                "：", ": ", "：", ": ", ": ", ": ", " : ", ": ", ": "
            };
            m["msgPreviewFail"] = new string[]
            {
                "生成清单失败：", "Could not build the list: ", "リスト作成失敗：", "목록 생성 실패: ",
                "Falha ao gerar a lista: ", "No se pudo crear la lista: ", "Impossible de générer la liste : ",
                "Impossibile creare l'elenco: ", "Не удалось создать список: "
            };

            return m;
        }
    }
}
