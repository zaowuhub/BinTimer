using System;
using System.Collections.Generic;
using System.Globalization;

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

        /// <summary>
        /// 首次运行（还没有 config.ini）时按系统界面语言挑一个：中文系统给中文，
        /// 其余有译文的语言跟着系统走，都不匹配就给英文——总比让英文用户先看一屏中文好。
        /// </summary>
        public static string SystemDefault()
        {
            try
            {
                string ui = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
                if (ui == "zh") return Zh;
                if (IsKnown(ui)) return ui;
            }
            catch
            {
                // 取系统语言失败不值得影响启动
            }
            return En;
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

        /// <summary>文案条数（自检/诊断用）。</summary>
        public static int Count
        {
            get { return Map.Count; }
        }

        /// <summary>
        /// 自检：每条文案都必须有 <see cref="Codes"/>.Length 个译文，且不含空串。
        /// 新增 key 时忘了补语言，构建/单测会直接报出是哪个 key。
        /// </summary>
        public static void Validate()
        {
            List<string> bad = new List<string>();
            foreach (KeyValuePair<string, string[]> kv in Map)
            {
                string[] v = kv.Value;
                if (v == null || v.Length != Codes.Length)
                {
                    bad.Add(kv.Key + "(count)");
                    continue;
                }
                for (int i = 0; i < v.Length; i++)
                {
                    if (string.IsNullOrEmpty(v[i])) { bad.Add(kv.Key + "[" + Codes[i] + "]"); break; }
                }
            }
            if (bad.Count > 0)
            {
                throw new InvalidOperationException("Lang: missing translation -> " + string.Join(", ", bad.ToArray()));
            }
        }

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
            // 首次运行：双击 exe 不会出现窗口，这里告诉用户东西在托盘里
            m["firstRunTip"] = new string[]
            {
                "BinTimer 已在托盘运行。单击托盘图标打开设置，右键看更多菜单。",
                "BinTimer is running in the notification area. Click the tray icon for settings, right-click for more.",
                "BinTimer は通知領域で動作中です。トレイアイコンをクリックで設定、右クリックでメニュー。",
                "BinTimer이 알림 영역에서 실행 중입니다. 트레이 아이콘을 클릭하면 설정, 오른쪽 클릭하면 메뉴가 열립니다.",
                "O BinTimer está em execução na área de notificação. Clique no ícone para as configurações, botão direito para mais.",
                "BinTimer se está ejecutando en el área de notificación. Haz clic en el icono para ajustes, clic derecho para más.",
                "BinTimer s'exécute dans la zone de notification. Cliquez sur l'icône pour les réglages, clic droit pour plus.",
                "BinTimer è in esecuzione nell'area di notifica. Fai clic sull'icona per le impostazioni, clic destro per altro.",
                "BinTimer работает в области уведомлений. Щёлкните значок, чтобы открыть настройки; правый клик — меню."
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
            m["menuDiag"] = new string[]
            {
                "导出诊断包…", "Export diagnostics…", "診断パッケージを書き出す…", "진단 패키지 내보내기…",
                "Exportar diagnóstico…", "Exportar diagnóstico…", "Exporter un diagnostic…",
                "Esporta diagnostica…", "Экспортировать диагностику…"
            };
            m["msgDiagSaved"] = new string[]
            {
                "诊断包已保存到桌面：\r\n{0}\r\n\r\n里面有本机配置、日志和清理记录（含被删文件名），发给别人前自己先看一眼。",
                "Diagnostics saved to your desktop:\r\n{0}\r\n\r\nIt contains your settings, logs and clean history (including deleted file names) — review it before sharing.",
                "診断パッケージをデスクトップに保存しました：\r\n{0}\r\n\r\n設定・ログ・清掃履歴（削除したファイル名を含む）が入っています。共有前に中身をご確認ください。",
                "진단 패키지를 바탕 화면에 저장했습니다:\r\n{0}\r\n\r\n설정, 로그, 정리 기록(삭제된 파일 이름 포함)이 들어 있습니다. 공유 전에 내용을 확인하세요.",
                "Diagnóstico salvo na área de trabalho:\r\n{0}\r\n\r\nContém configurações, logs e histórico (com nomes de arquivos). Revise antes de compartilhar.",
                "Diagnóstico guardado en el escritorio:\r\n{0}\r\n\r\nIncluye configuración, registros e historial (con nombres de archivo). Revísalo antes de compartirlo.",
                "Diagnostic enregistré sur le bureau :\r\n{0}\r\n\r\nIl contient la configuration, les journaux et l'historique (noms de fichiers inclus). Vérifiez-le avant de le partager.",
                "Diagnostica salvata sul desktop:\r\n{0}\r\n\r\nContiene impostazioni, log e cronologia (con i nomi dei file). Controllala prima di condividerla.",
                "Диагностика сохранена на рабочий стол:\r\n{0}\r\n\r\nВнутри настройки, журналы и история очистки (с именами файлов). Просмотрите перед отправкой."
            };
            m["msgDiagFail"] = new string[]
            {
                "导出诊断包失败：{0}", "Could not export diagnostics: {0}", "診断パッケージの書き出しに失敗：{0}",
                "진단 패키지 내보내기 실패: {0}", "Falha ao exportar o diagnóstico: {0}",
                "No se pudo exportar el diagnóstico: {0}", "Échec de l'export du diagnostic : {0}",
                "Esportazione della diagnostica non riuscita: {0}", "Не удалось выгрузить диагностику: {0}"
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
            // 未捕获异常兜底提示：程序不退出，但要让用户知道出事了、以及去哪里取日志
            m["msgCrash"] = new string[]
            {
                "BinTimer 遇到一个未预期的问题，已写入日志。你可以继续使用；如果反复出现，请用托盘菜单的「导出诊断包…」反馈。\r\n\r\n{0}",
                "BinTimer hit an unexpected problem and wrote it to the log. You can keep using it; if this repeats, send the bundle from “Export diagnostic bundle…” in the tray menu.\r\n\r\n{0}",
                "BinTimer で想定外の問題が発生し、ログに記録しました。そのまま使い続けられます。繰り返す場合はトレイメニューの「診断パッケージを書き出す…」で送ってください。\r\n\r\n{0}",
                "BinTimer에서 예기치 않은 문제가 발생해 로그에 기록했습니다. 계속 사용할 수 있으며, 반복되면 트레이 메뉴의 '진단 패키지 내보내기…'로 보내 주세요.\r\n\r\n{0}",
                "O BinTimer encontrou um problema inesperado e registrou no log. Você pode continuar usando; se repetir, envie o pacote de “Exportar pacote de diagnóstico…” no menu da bandeja.\r\n\r\n{0}",
                "BinTimer encontró un problema inesperado y lo registró en el log. Puedes seguir usándolo; si se repite, envía el paquete de «Exportar paquete de diagnóstico…» del menú de la bandeja.\r\n\r\n{0}",
                "BinTimer a rencontré un problème inattendu et l'a inscrit dans le journal. Vous pouvez continuer à l'utiliser ; si cela se répète, envoyez le paquet « Exporter le paquet de diagnostic… » du menu de la zone de notification.\r\n\r\n{0}",
                "BinTimer ha incontrato un problema imprevisto e l'ha scritto nel log. Puoi continuare a usarlo; se si ripete, invia il pacchetto da «Esporta pacchetto di diagnostica…» nel menu della tray.\r\n\r\n{0}",
                "BinTimer столкнулся с непредвиденной ошибкой и записал её в журнал. Программой можно пользоваться дальше; если ошибка повторяется, пришлите пакет из пункта «Экспорт пакета диагностики…» в меню трея.\r\n\r\n{0}"
            };
            m["msgSaveDiskFail"] = new string[]
            {
                "设置已生效，但配置文件写不进去（权限或磁盘问题），重启后会回到原来的值",
                "Settings applied, but the config file could not be written (permissions or disk); they will revert after a restart",
                "設定は反映されましたが、設定ファイルを書き込めません（権限またはディスク）。再起動すると元に戻ります",
                "설정은 적용되었지만 설정 파일을 쓸 수 없습니다(권한 또는 디스크). 다시 시작하면 원래 값으로 돌아갑니다",
                "As configurações foram aplicadas, mas não foi possível gravar o arquivo (permissão ou disco); voltam ao valor anterior após reiniciar",
                "Los ajustes se aplicaron, pero no se pudo escribir el archivo (permisos o disco); volverán a los valores anteriores al reiniciar",
                "Les réglages sont appliqués, mais le fichier de configuration n'a pas pu être écrit (droits ou disque) ; ils reviendront aux anciennes valeurs au redémarrage",
                "Le impostazioni sono attive, ma non è stato possibile scrivere il file (permessi o disco); al riavvio torneranno ai valori precedenti",
                "Настройки применены, но файл конфигурации записать не удалось (права или диск); после перезапуска вернутся прежние значения"
            };
            m["rbStatus"] = new string[]
            {
                "回收站  {0} · {1}", "Recycle bin  {0} · {1}", "ごみ箱  {0} · {1}", "휴지통  {0} · {1}",
                "Lixeira  {0} · {1}", "Papelera  {0} · {1}", "Corbeille  {0} · {1}",
                "Cestino  {0} · {1}", "Корзина  {0} · {1}"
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

            // -------- 失败路径 / 后台消息（同样走 9 语，避免英文界面突然蹦中文） --------
            m["errUnknown"] = new string[]
            {
                "未知错误", "Unknown error", "不明なエラー", "알 수 없는 오류", "Erro desconhecido",
                "Error desconocido", "Erreur inconnue", "Errore sconosciuto", "Неизвестная ошибка"
            };
            m["cleanNoAdmin"] = new string[]
            {
                "没有取得管理员权限", "Administrator rights not granted", "管理者権限を取得できませんでした",
                "관리자 권한을 얻지 못했습니다", "Permissão de administrador não obtida",
                "No se obtuvieron permisos de administrador", "Droits d'administrateur non obtenus",
                "Permessi di amministratore non ottenuti", "Права администратора не получены"
            };
            m["cleanStartFail"] = new string[]
            {
                "无法启动提权进程", "Could not start the elevated process", "昇格プロセスを開始できません",
                "권한 상승 프로세스를 시작할 수 없습니다", "Não foi possível iniciar o processo elevado",
                "No se pudo iniciar el proceso elevado", "Impossible de lancer le processus élevé",
                "Impossibile avviare il processo elevato", "Не удалось запустить процесс с правами администратора"
            };
            m["cleanUacCancel"] = new string[]
            {
                "已取消管理员授权（UAC）", "Administrator permission was cancelled (UAC)",
                "管理者権限の承認がキャンセルされました（UAC）", "관리자 권한 승인이 취소되었습니다(UAC)",
                "Autorização de administrador cancelada (UAC)", "Permiso de administrador cancelado (UAC)",
                "Autorisation administrateur annulée (UAC)", "Autorizzazione amministratore annullata (UAC)",
                "Запрос прав администратора отменён (UAC)"
            };
            m["cleanTimeout"] = new string[]
            {
                "管理员权限清理超时", "Elevated clean timed out", "管理者権限の清掃がタイムアウトしました",
                "관리자 권한 정리 시간 초과", "Tempo esgotado na limpeza elevada",
                "Se agotó el tiempo de la limpieza elevada", "Délai dépassé pour le nettoyage élevé",
                "Timeout della pulizia elevata", "Истекло время очистки с правами администратора"
            };
            m["cleanTaskCreateFail"] = new string[]
            {
                "创建管理员任务失败：{0}", "Could not create the elevated task: {0}", "管理者タスクの作成に失敗：{0}",
                "관리자 작업 생성 실패: {0}", "Falha ao criar a tarefa elevada: {0}",
                "No se pudo crear la tarea elevada: {0}", "Impossible de créer la tâche élevée : {0}",
                "Impossibile creare l'attività elevata: {0}", "Не удалось создать задачу с правами администратора: {0}"
            };
            m["cleanTaskRunFail"] = new string[]
            {
                "启动管理员任务失败：{0}", "Could not start the elevated task: {0}", "管理者タスクの起動に失敗：{0}",
                "관리자 작업 시작 실패: {0}", "Falha ao iniciar a tarefa elevada: {0}",
                "No se pudo iniciar la tarea elevada: {0}", "Impossible de démarrer la tâche élevée : {0}",
                "Impossibile avviare l'attività elevata: {0}", "Не удалось запустить задачу с правами администратора: {0}"
            };
            m["cleanNoResult"] = new string[]
            {
                "管理员清理没有返回结果（可能被安全软件拦截了计划任务）",
                "The elevated clean returned no result (a security tool may have blocked the scheduled task)",
                "管理者清掃の結果が返りません（セキュリティソフトがタスクをブロックした可能性）",
                "관리자 정리 결과가 없습니다(보안 소프트웨어가 작업을 차단했을 수 있음)",
                "A limpeza elevada não retornou resultado (um antivírus pode ter bloqueado a tarefa)",
                "La limpieza elevada no devolvió resultado (un antivirus pudo bloquear la tarea)",
                "Le nettoyage élevé n'a rien renvoyé (un antivirus a pu bloquer la tâche)",
                "La pulizia elevata non ha restituito risultati (forse un antivirus ha bloccato l'attività)",
                "Очистка с правами администратора не вернула результат (возможно, антивирус заблокировал задачу)"
            };
            m["cleanBlockedBy"] = new string[]
            {
                "管理员身份删除仍被 {0} 拒绝", "Deleting as administrator was still blocked by {0}",
                "管理者権限でも {0} に拒否されました", "관리자 권한 삭제도 {0} 에서 거부되었습니다",
                "A exclusão como administrador ainda foi bloqueada por {0}",
                "El borrado como administrador siguió bloqueado por {0}",
                "La suppression en administrateur reste bloquée par {0}",
                "L'eliminazione da amministratore è ancora bloccata da {0}",
                "Удаление с правами администратора по-прежнему блокирует {0}"
            };
            m["cleanDenied"] = new string[]
            {
                "管理员身份删除被拒绝（{0} 次）", "Deleting as administrator was denied ({0} times)",
                "管理者権限の削除が拒否されました（{0} 回）", "관리자 권한 삭제가 거부되었습니다({0}회)",
                "A exclusão como administrador foi negada ({0} vezes)",
                "El borrado como administrador fue denegado ({0} veces)",
                "Suppression en administrateur refusée ({0} fois)",
                "Eliminazione da amministratore negata ({0} volte)",
                "В удалении с правами администратора отказано ({0} раз)"
            };
            m["cleanNothing"] = new string[]
            {
                "管理员清理未删掉任何项目", "The elevated clean deleted nothing",
                "管理者清掃では何も削除できませんでした", "관리자 정리에서 아무것도 삭제하지 못했습니다",
                "A limpeza elevada não excluiu nada", "La limpieza elevada no borró nada",
                "Le nettoyage élevé n'a rien supprimé", "La pulizia elevata non ha eliminato nulla",
                "Очистка с правами администратора ничего не удалила"
            };
            m["cleanFailed"] = new string[]
            {
                "管理员清理没有成功", "The elevated clean failed", "管理者清掃は成功しませんでした",
                "관리자 정리가 실패했습니다", "A limpeza elevada falhou", "La limpieza elevada falló",
                "Le nettoyage élevé a échoué", "La pulizia elevata non è riuscita",
                "Очистка с правами администратора не удалась"
            };

            // -------- 在线更新：失败原因 --------
            m["upCheckFail"] = new string[]
            {
                "检查更新失败（网络不通或地址失效）。", "Update check failed (no network or dead address).",
                "更新確認に失敗しました（ネットワーク不通またはアドレス無効）。",
                "업데이트 확인 실패(네트워크 불통 또는 주소 만료).",
                "Falha ao verificar atualizações (sem rede ou endereço inválido).",
                "No se pudo comprobar si hay actualizaciones (sin red o dirección inválida).",
                "Échec de la vérification des mises à jour (réseau coupé ou adresse invalide).",
                "Controllo aggiornamenti non riuscito (rete assente o indirizzo non valido).",
                "Не удалось проверить обновления (нет сети или адрес недоступен)."
            };
            m["upBadVersion"] = new string[]
            {
                "版本信息格式不对：version = {0}", "Malformed version info: version = {0}",
                "バージョン情報の形式が不正：version = {0}", "버전 정보 형식이 잘못되었습니다: version = {0}",
                "Informação de versão inválida: version = {0}", "Información de versión incorrecta: version = {0}",
                "Informations de version invalides : version = {0}", "Informazioni di versione non valide: version = {0}",
                "Неверный формат сведений о версии: version = {0}"
            };
            m["upNoUrls"] = new string[]
            {
                "版本信息里没有下载地址（urls）。", "The version info has no download URLs (urls).",
                "バージョン情報にダウンロード先（urls）がありません。",
                "버전 정보에 다운로드 주소(urls)가 없습니다.",
                "A informação de versão não tem endereços de download (urls).",
                "La información de versión no tiene direcciones de descarga (urls).",
                "Les informations de version n'ont aucune adresse de téléchargement (urls).",
                "Le informazioni di versione non contengono URL di download (urls).",
                "В сведениях о версии нет адресов загрузки (urls)."
            };
            m["upDownloadFail"] = new string[]
            {
                "下载失败，已尝试 {0} 个地址：", "Download failed after trying {0} address(es):",
                "ダウンロード失敗（{0} 件のアドレスを試行）：", "다운로드 실패({0}개 주소 시도):",
                "Falha no download após tentar {0} endereço(s):", "Error de descarga tras probar {0} dirección(es):",
                "Échec du téléchargement après {0} adresse(s) :", "Download non riuscito dopo {0} indirizzi:",
                "Не удалось скачать после {0} адрес(ов):"
            };
            m["upBroken"] = new string[]
            {
                "文件不完整（{0} 字节）", "incomplete file ({0} bytes)", "ファイルが不完全（{0} バイト）",
                "파일이 불완전함({0} 바이트)", "arquivo incompleto ({0} bytes)", "archivo incompleto ({0} bytes)",
                "fichier incomplet ({0} octets)", "file incompleto ({0} byte)", "файл неполный ({0} байт)"
            };
            m["upSizeMismatch"] = new string[]
            {
                "文件大小不一致（清单 {0}，实际 {1} 字节）", "size mismatch (manifest {0}, got {1} bytes)",
                "サイズ不一致（マニフェスト {0}、実際 {1} バイト）", "크기 불일치(목록 {0}, 실제 {1} 바이트)",
                "tamanho divergente (lista {0}, recebido {1} bytes)", "tamaño distinto (lista {0}, recibido {1} bytes)",
                "taille différente (manifeste {0}, reçu {1} octets)", "dimensione diversa (manifesto {0}, ricevuti {1} byte)",
                "размер не совпадает (в манифесте {0}, получено {1} байт)"
            };
            m["upShaMismatch"] = new string[]
            {
                "SHA256 不一致", "SHA256 mismatch", "SHA256 が一致しません", "SHA256 불일치",
                "SHA256 divergente", "SHA256 no coincide", "SHA256 différent", "SHA256 diverso",
                "SHA256 не совпадает"
            };
            m["upNoSha"] = new string[]
            {
                "清单里的 SHA256 缺失或不合法，已拒绝安装（不校验就不替换）",
                "The manifest has no valid SHA256; install refused (no verification, no replacement)",
                "マニフェストの SHA256 が無い／不正なためインストールを中止しました（検証できない限り置換しません）",
                "매니페스트의 SHA256 이 없거나 잘못되어 설치를 거부했습니다(검증 없이는 교체하지 않음)",
                "O manifesto não traz um SHA256 válido; instalação recusada (sem verificação, sem substituição)",
                "El manifiesto no tiene un SHA256 válido; instalación rechazada (sin verificación no se sustituye)",
                "SHA256 absent ou invalide dans le manifeste ; installation refusée (pas de vérification, pas de remplacement)",
                "SHA256 assente o non valido nel manifest; installazione rifiutata (senza verifica non si sostituisce)",
                "В манифесте нет корректного SHA256 — установка отклонена (без проверки не заменяем)"
            };
            m["upTooLarge"] = new string[]
            {
                "响应过大", "response too large", "応答が大きすぎます", "응답이 너무 큽니다",
                "resposta muito grande", "respuesta demasiado grande", "réponse trop volumineuse",
                "risposta troppo grande", "слишком большой ответ"
            };
            m["upNoWriteSaved"] = new string[]
            {
                "当前目录没有写入权限（多半在 Program Files 下）。\r\n\r\n新版已另存到桌面：\r\n{0}\r\n\r\n手动替换同名文件即可。",
                "This folder is not writable (probably under Program Files).\r\n\r\nThe new version was saved to your desktop:\r\n{0}\r\n\r\nReplace the file with the same name manually.",
                "このフォルダに書き込み権限がありません（多くの場合 Program Files 配下）。\r\n\r\n新しいバージョンはデスクトップに保存しました：\r\n{0}\r\n\r\n同名ファイルを手動で置き換えてください。",
                "이 폴더에 쓰기 권한이 없습니다(대개 Program Files 아래).\r\n\r\n새 버전을 바탕 화면에 저장했습니다:\r\n{0}\r\n\r\n같은 이름의 파일을 직접 바꿔 주세요.",
                "Esta pasta não tem permissão de escrita (provavelmente em Program Files).\r\n\r\nA nova versão foi salva na área de trabalho:\r\n{0}\r\n\r\nSubstitua o arquivo de mesmo nome manualmente.",
                "Esta carpeta no tiene permiso de escritura (probablemente en Program Files).\r\n\r\nLa nueva versión se guardó en el escritorio:\r\n{0}\r\n\r\nSustituya el archivo del mismo nombre a mano.",
                "Ce dossier n'est pas accessible en écriture (souvent sous Program Files).\r\n\r\nLa nouvelle version a été enregistrée sur le bureau :\r\n{0}\r\n\r\nRemplacez le fichier du même nom manuellement.",
                "Questa cartella non è scrivibile (di solito sotto Program Files).\r\n\r\nLa nuova versione è stata salvata sul desktop:\r\n{0}\r\n\r\nSostituisci manualmente il file con lo stesso nome.",
                "Нет прав на запись в эту папку (обычно это Program Files).\r\n\r\nНовая версия сохранена на рабочий стол:\r\n{0}\r\n\r\nЗамените одноимённый файл вручную."
            };
            m["upNoWriteFail"] = new string[]
            {
                "当前目录没有写入权限，另存到桌面也失败了：{0}",
                "This folder is not writable and saving to the desktop also failed: {0}",
                "書き込み権限がなく、デスクトップへの保存も失敗しました：{0}",
                "쓰기 권한이 없고 바탕 화면 저장도 실패했습니다: {0}",
                "Sem permissão de escrita e falha ao salvar na área de trabalho: {0}",
                "Sin permiso de escritura y también falló el guardado en el escritorio: {0}",
                "Dossier non accessible en écriture et échec de l'enregistrement sur le bureau : {0}",
                "Cartella non scrivibile e salvataggio sul desktop non riuscito: {0}",
                "Нет прав на запись, и сохранить на рабочий стол тоже не удалось: {0}"
            };
            m["upScriptFail"] = new string[]
            {
                "启动更新脚本失败：{0}", "Could not start the update script: {0}", "更新スクリプトの起動に失敗：{0}",
                "업데이트 스크립트 시작 실패: {0}", "Falha ao iniciar o script de atualização: {0}",
                "No se pudo iniciar el script de actualización: {0}", "Impossible de lancer le script de mise à jour : {0}",
                "Impossibile avviare lo script di aggiornamento: {0}", "Не удалось запустить скрипт обновления: {0}"
            };
            m["valEmpty"] = new string[]
            {
                "（空）", "(empty)", "（空）", "(비어 있음)", "(vazio)", "(vacío)", "(vide)", "(vuoto)", "(пусто)"
            };

            // -------- 文本清单（托盘“查看清单”/ 试运行） --------
            m["planDry"] = new string[]
            {
                "BinTimer 试运行清单（未删除任何文件）", "BinTimer dry run — nothing was deleted",
                "BinTimer 試運転リスト（ファイルは削除していません）", "BinTimer 시험 실행 목록(아무것도 삭제하지 않음)",
                "BinTimer — simulação (nada foi excluído)", "BinTimer — simulación (no se borró nada)",
                "BinTimer — essai à blanc (aucune suppression)", "BinTimer — prova (nessun file eliminato)",
                "BinTimer — пробный прогон (ничего не удалено)"
            };
            m["planClean"] = new string[]
            {
                "BinTimer 清理清单", "BinTimer clean list", "BinTimer 清掃リスト", "BinTimer 정리 목록",
                "BinTimer — lista de limpeza", "BinTimer — lista de limpieza", "BinTimer — liste de nettoyage",
                "BinTimer — elenco di pulizia", "BinTimer — список очистки"
            };
            m["planTime"] = new string[]
            {
                "时间：{0}", "Time: {0}", "日時：{0}", "시간: {0}", "Hora: {0}", "Hora: {0}",
                "Date : {0}", "Ora: {0}", "Время: {0}"
            };
            m["planHead"] = new string[]
            {
                "可清理：{0}  共 {1} 项", "Reclaimable: {0}  ·  {1} items", "削除可能：{0}　計 {1} 件",
                "정리 가능: {0}  총 {1}개", "Liberável: {0}  ·  {1} itens", "Recuperable: {0}  ·  {1} elementos",
                "Récupérable : {0}  ·  {1} éléments", "Recuperabile: {0}  ·  {1} elementi",
                "Можно освободить: {0}  ·  элементов: {1}"
            };
            m["planKept"] = new string[]
            {
                "　保留 {0} 项（最近 {1} 小时内删除）", "  ·  kept {0} (deleted in the last {1} h)",
                "　{0} 件を保持（直近 {1} 時間以内に削除）", "  ·  {0}개 보존(최근 {1}시간 내 삭제)",
                "  ·  {0} mantidos (excluídos nas últimas {1} h)", "  ·  {0} conservados (borrados en las últimas {1} h)",
                "  ·  {0} conservés (supprimés dans les {1} dernières h)",
                "  ·  {0} conservati (eliminati nelle ultime {1} h)",
                "  ·  сохранено {0} (удалены за последние {1} ч)"
            };
            m["planUnknown"] = new string[]
            {
                "　{0} 项缺少删除时间记录（半删残留）", "  ·  {0} without a delete-time record (half-deleted leftovers)",
                "　{0} 件は削除日時の記録なし（半削除の残骸）", "  ·  {0}개는 삭제 시간 기록 없음(반쯤 삭제된 잔여물)",
                "  ·  {0} sem registro de data de exclusão (restos de exclusão parcial)",
                "  ·  {0} sin registro de fecha de borrado (restos de borrado parcial)",
                "  ·  {0} sans date de suppression (résidus de suppression partielle)",
                "  ·  {0} senza data di eliminazione (residui di eliminazione parziale)",
                "  ·  {0} без даты удаления (остатки частичного удаления)"
            };
            m["planEmpty"] = new string[]
            {
                "（没有需要清理的项目）", "(nothing to clean)", "（清掃が必要な項目はありません）",
                "（정리할 항목이 없습니다）", "(nada para limpar)", "(nada que limpiar)",
                "(rien à nettoyer)", "(niente da pulire)", "(нечего очищать)"
            };
            m["planMore"] = new string[]
            {
                "…… 另有 {0} 项未列出", "… {0} more not listed", "…… ほか {0} 件は未表示",
                "…… 그 외 {0}개는 표시하지 않음", "… mais {0} não listados", "… otros {0} sin listar",
                "… {0} autres non listés", "… altri {0} non elencati", "… ещё {0} не показаны"
            };

            // -------- 安全软件名称（拦截提示里用） --------
            m["av360"] = new string[]
            {
                "360 安全卫士", "360 Total Security", "360 セキュリティ", "360 세이프티",
                "360 Total Security", "360 Total Security", "360 Total Security", "360 Total Security",
                "360 Total Security"
            };
            m["avTencent"] = new string[]
            {
                "腾讯电脑管家", "Tencent PC Manager", "Tencent PC Manager", "Tencent PC Manager",
                "Tencent PC Manager", "Tencent PC Manager", "Tencent PC Manager", "Tencent PC Manager",
                "Tencent PC Manager"
            };
            m["avHuorong"] = new string[]
            {
                "火绒安全", "Huorong Security", "Huorong Security", "Huorong Security",
                "Huorong Security", "Huorong Security", "Huorong Security", "Huorong Security",
                "Huorong Security"
            };
            m["avKingsoft"] = new string[]
            {
                "金山毒霸", "Kingsoft Antivirus", "Kingsoft Antivirus", "Kingsoft Antivirus",
                "Kingsoft Antivirus", "Kingsoft Antivirus", "Kingsoft Antivirus", "Kingsoft Antivirus",
                "Kingsoft Antivirus"
            };

            // -------- 命令行自检 / 静默更新日志 --------
            m["chkTitle"] = new string[]
            {
                "BinTimer 当前版本: {0}", "BinTimer current version: {0}", "BinTimer 現在のバージョン: {0}",
                "BinTimer 현재 버전: {0}", "BinTimer versão atual: {0}", "BinTimer versión actual: {0}",
                "BinTimer version actuelle : {0}", "BinTimer versione attuale: {0}", "BinTimer текущая версия: {0}"
            };
            m["chkTime"] = new string[]
            {
                "时间: {0}", "Time: {0}", "日時: {0}", "시간: {0}", "Hora: {0}", "Hora: {0}",
                "Date : {0}", "Ora: {0}", "Время: {0}"
            };
            m["chkLatest"] = new string[]
            {
                "最新版本: {0}", "Latest version: {0}", "最新バージョン: {0}", "최신 버전: {0}",
                "Versão mais recente: {0}", "Última versión: {0}", "Dernière version : {0}",
                "Ultima versione: {0}", "Последняя версия: {0}"
            };
            m["chkSize"] = new string[]
            {
                "大小: {0} 字节", "Size: {0} bytes", "サイズ: {0} バイト", "크기: {0} 바이트",
                "Tamanho: {0} bytes", "Tamaño: {0} bytes", "Taille : {0} octets", "Dimensione: {0} byte",
                "Размер: {0} байт"
            };
            m["chkUrls"] = new string[]
            {
                "下载源: {0}", "Download sources: {0}", "ダウンロード元: {0}", "다운로드 소스: {0}",
                "Fontes de download: {0}", "Orígenes de descarga: {0}", "Sources de téléchargement : {0}",
                "Sorgenti di download: {0}", "Источники загрузки: {0}"
            };
            m["chkManifest"] = new string[]
            {
                "清单源: {0}", "Manifest: {0}", "マニフェスト: {0}", "매니페스트: {0}",
                "Manifesto: {0}", "Manifiesto: {0}", "Manifeste : {0}", "Manifesto: {0}", "Манифест: {0}"
            };
            m["chkResult"] = new string[]
            {
                "结论: {0}", "Result: {0}", "結果: {0}", "결과: {0}", "Resultado: {0}", "Resultado: {0}",
                "Résultat : {0}", "Esito: {0}", "Итог: {0}"
            };
            m["chkNotes"] = new string[]
            {
                "更新说明: {0}", "Release notes: {0}", "更新内容: {0}", "업데이트 내용: {0}",
                "Novidades: {0}", "Novedades: {0}", "Nouveautés : {0}", "Novità: {0}", "Что нового: {0}"
            };
            m["chkHasUpdate"] = new string[]
            {
                "有新版本", "update available", "新しいバージョンあり", "새 버전 있음",
                "há nova versão", "hay nueva versión", "mise à jour disponible", "aggiornamento disponibile",
                "доступно обновление"
            };
            m["chkUpToDate"] = new string[]
            {
                "已是最新", "up to date", "最新です", "최신 상태", "já está atualizado", "ya está al día",
                "à jour", "già aggiornato", "обновлений нет"
            };
            m["chkFailed"] = new string[]
            {
                "检查失败", "check failed", "確認失敗", "확인 실패", "falha na verificação",
                "fallo en la comprobación", "échec de la vérification", "controllo non riuscito",
                "проверка не удалась"
            };
            m["updHead"] = new string[]
            {
                "BinTimer 静默更新 {0}", "BinTimer silent update {0}", "BinTimer サイレント更新 {0}",
                "BinTimer 자동 업데이트 {0}", "BinTimer atualização silenciosa {0}",
                "BinTimer actualización silenciosa {0}", "BinTimer mise à jour silencieuse {0}",
                "BinTimer aggiornamento silenzioso {0}", "BinTimer тихое обновление {0}"
            };
            m["updCurrent"] = new string[]
            {
                "当前版本: {0}", "Current version: {0}", "現在のバージョン: {0}", "현재 버전: {0}",
                "Versão atual: {0}", "Versión actual: {0}", "Version actuelle : {0}", "Versione attuale: {0}",
                "Текущая версия: {0}"
            };
            m["updFailed"] = new string[]
            {
                "检查失败: {0}", "Check failed: {0}", "確認失敗: {0}", "확인 실패: {0}",
                "Falha na verificação: {0}", "Fallo en la comprobación: {0}", "Échec de la vérification : {0}",
                "Controllo non riuscito: {0}", "Проверка не удалась: {0}"
            };
            m["updLatest"] = new string[]
            {
                "已是最新版本（远端 {0}）。", "Already up to date (remote {0}).", "最新バージョンです（リモート {0}）。",
                "이미 최신 버전입니다(원격 {0}).", "Já está atualizado (remoto {0}).",
                "Ya está al día (remoto {0}).", "Déjà à jour (distant {0}).",
                "Già aggiornato (remoto {0}).", "Уже последняя версия (удалённо {0})."
            };
            m["updFound"] = new string[]
            {
                "发现新版本: {0}", "New version found: {0}", "新しいバージョンを検出: {0}", "새 버전 발견: {0}",
                "Nova versão encontrada: {0}", "Nueva versión encontrada: {0}", "Nouvelle version trouvée : {0}",
                "Nuova versione trovata: {0}", "Найдена новая версия: {0}"
            };
            m["updDownloadFail"] = new string[]
            {
                "下载失败: {0}", "Download failed: {0}", "ダウンロード失敗: {0}", "다운로드 실패: {0}",
                "Falha no download: {0}", "Error de descarga: {0}", "Échec du téléchargement : {0}",
                "Download non riuscito: {0}", "Не удалось скачать: {0}"
            };
            m["updDownloaded"] = new string[]
            {
                "下载完成: {0}", "Downloaded: {0}", "ダウンロード完了: {0}", "다운로드 완료: {0}",
                "Download concluído: {0}", "Descarga completada: {0}", "Téléchargement terminé : {0}",
                "Download completato: {0}", "Загрузка завершена: {0}"
            };
            m["updApplyOk"] = new string[]
            {
                "已启动替换脚本，准备重启。", "Replace script started; restarting.", "置換スクリプトを起動しました。再起動します。",
                "교체 스크립트를 시작했습니다. 다시 시작합니다.", "Script de substituição iniciado; reiniciando.",
                "Script de reemplazo iniciado; reiniciando.", "Script de remplacement lancé ; redémarrage.",
                "Script di sostituzione avviato; riavvio.", "Скрипт замены запущен, перезапуск."
            };
            m["updApplyFail"] = new string[]
            {
                "替换失败: {0}", "Replace failed: {0}", "置換失敗: {0}", "교체 실패: {0}",
                "Falha na substituição: {0}", "Fallo al reemplazar: {0}", "Échec du remplacement : {0}",
                "Sostituzione non riuscita: {0}", "Не удалось заменить: {0}"
            };
            m["updLeftoverTitle"] = new string[]
            {
                "上次更新没装上去", "Last update was not applied", "前回の更新は適用されていません",
                "지난 업데이트가 적용되지 않았습니다", "A atualização anterior não foi aplicada",
                "La actualización anterior no se aplicó", "La mise à jour précédente n'a pas été appliquée",
                "L'aggiornamento precedente non è stato applicato", "Прошлое обновление не применилось"
            };
            m["updLeftover"] = new string[]
            {
                "新版本没能覆盖旧程序（通常是 exe 正被占用）。现在跑的仍是旧版本，可在托盘「检查更新」里重试。",
                "The new version could not replace the old exe (usually because the file was in use). You are still on the old build — retry via \"Check for updates\" in the tray menu.",
                "新しい exe が旧ファイルを置き換えられませんでした（多くの場合、使用中だったため）。現在は旧バージョンのままです。トレイの「更新を確認」から再試行してください。",
                "새 exe 가 기존 파일을 교체하지 못했습니다(대부분 사용 중이었기 때문). 지금은 이전 버전으로 실행 중이며, 트레이의 \"업데이트 확인\"에서 다시 시도할 수 있습니다.",
                "O novo exe não conseguiu substituir o antigo (normalmente porque o arquivo estava em uso). Você continua na versão antiga — tente de novo em \"Verificar atualizações\" no menu da bandeja.",
                "El nuevo exe no pudo reemplazar al anterior (normalmente porque el archivo estaba en uso). Sigues en la versión antigua: reintenta desde \"Buscar actualizaciones\" en el menú de la bandeja.",
                "Le nouvel exe n'a pas pu remplacer l'ancien (souvent parce que le fichier était utilisé). Vous êtes toujours sur l'ancienne version — réessayez via « Rechercher des mises à jour » dans le menu.",
                "Il nuovo exe non ha potuto sostituire il vecchio (di solito perché il file era in uso). Stai ancora usando la versione precedente: riprova da \"Verifica aggiornamenti\" nel menu.",
                "Новый exe не смог заменить старый (обычно потому, что файл был занят). Сейчас работает прежняя версия — повторите через «Проверить обновления» в меню в трее."
            };
            m["nameUnknown"] = new string[]
            {
                "（名称未知）", "(name unknown)", "（名前不明）", "(이름 알 수 없음)", "(nome desconhecido)",
                "(nombre desconocido)", "(nom inconnu)", "(nome sconosciuto)", "(имя неизвестно)"
            };
            m["noDeleteTime"] = new string[]
            {
                "〔无删除时间记录〕", "[no delete-time record]", "〔削除日時の記録なし〕", "〔삭제 시간 기록 없음〕",
                "[sem registro de data de exclusão]", "[sin registro de fecha de borrado]",
                "[sans date de suppression]", "[nessuna data di eliminazione]", "[нет даты удаления]"
            };
            m["cfgHeader"] = new string[]
            {
                "BinTimer 配置文件，保存后立即生效", "BinTimer config file - changes apply immediately after saving",
                "BinTimer 設定ファイル（保存後すぐ反映）", "BinTimer 설정 파일(저장 후 즉시 적용)",
                "Arquivo de configuração do BinTimer - aplica ao salvar",
                "Archivo de configuración de BinTimer - se aplica al guardar",
                "Fichier de configuration BinTimer - appliqué dès l'enregistrement",
                "File di configurazione di BinTimer - applicato al salvataggio",
                "Файл настроек BinTimer - применяется сразу после сохранения"
            };

            return m;
        }
    }
}
