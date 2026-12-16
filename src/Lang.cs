// Interface language. Vietnamese and English are written in the code (I18n.L("vi", "en")),
// other languages are looked up from the table below using the English text as the key.
// Auto: Vietnamese if the user has Vietnamese installed or lives in Vietnam, otherwise the
// Windows display language if supported, otherwise English. Can be changed in the panel or
// the tray menu (saved in HKCU\Software\ScreenTime).
using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Win32;

static class I18n
{
    public const string Key = @"Software\ScreenTime";
    // code, native name
    public static readonly string[][] Langs = {
        new[] { "vi", "Tiếng Việt" }, new[] { "en", "English" }, new[] { "zh", "中文" }, new[] { "ja", "日本語" },
        new[] { "ko", "한국어" }, new[] { "es", "Español" }, new[] { "fr", "Français" } };
    static readonly string[] Others = { "zh", "ja", "ko", "es", "fr" };   // column order of the table

    public static string Lang = Detect();
    public static bool Vi { get { return Lang == "vi"; } }

    public static string L(string vi, string en)
    {
        if (Lang == "vi") return vi;
        if (Lang == "en") return en;
        int i = Array.IndexOf(Others, Lang);
        string[] row;
        return i >= 0 && Table.TryGetValue(en, out row) && row[i] != null ? row[i] : en;
    }
    public static string F(string vi, string en, params object[] args) { return string.Format(L(vi, en), args); }

    public static string DM(DateTime d)
    {
        switch (Lang) { case "en": case "zh": case "ja": case "ko": return d.ToString("M/d"); default: return d.ToString("dd/MM"); }
    }

    public static string[] Dow
    {
        get
        {
            switch (Lang)
            {
                case "vi": return new[] { "CN", "T2", "T3", "T4", "T5", "T6", "T7" };
                case "zh": return new[] { "周日", "周一", "周二", "周三", "周四", "周五", "周六" };
                case "ja": return new[] { "日", "月", "火", "水", "木", "金", "土" };
                case "ko": return new[] { "일", "월", "화", "수", "목", "금", "토" };
                case "es": return new[] { "dom", "lun", "mar", "mié", "jue", "vie", "sáb" };
                case "fr": return new[] { "dim", "lun", "mar", "mer", "jeu", "ven", "sam" };
                default: return new[] { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
            }
        }
    }
    public static string[] DowLong
    {
        get
        {
            switch (Lang)
            {
                case "vi": return new[] { "Chủ nhật", "Thứ Hai", "Thứ Ba", "Thứ Tư", "Thứ Năm", "Thứ Sáu", "Thứ Bảy" };
                case "zh": return new[] { "星期日", "星期一", "星期二", "星期三", "星期四", "星期五", "星期六" };
                case "ja": return new[] { "日曜日", "月曜日", "火曜日", "水曜日", "木曜日", "金曜日", "土曜日" };
                case "ko": return new[] { "일요일", "월요일", "화요일", "수요일", "목요일", "금요일", "토요일" };
                case "es": return new[] { "domingo", "lunes", "martes", "miércoles", "jueves", "viernes", "sábado" };
                case "fr": return new[] { "dimanche", "lundi", "mardi", "mercredi", "jeudi", "vendredi", "samedi" };
                default: return new[] { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };
            }
        }
    }

    // "auto" or a language code
    public static string Setting
    {
        get
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(Key))
                {
                    var v = k != null ? k.GetValue("Lang") as string : null;
                    if (v != null && Supported(v)) return v;
                }
            }
            catch { }
            return "auto";
        }
        set
        {
            try { using (var k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue("Lang", value); } catch { }
            Lang = Detect();
        }
    }

    // re-read the setting (another Screen Time process may have changed it); true if it changed
    public static bool Refresh() { string old = Lang; Lang = Detect(); return old != Lang; }

    static bool Supported(string c) { foreach (var l in Langs) if (l[0] == c) return true; return false; }

    static string Detect()
    {
        var env = Environment.GetEnvironmentVariable("SCREENTIME_LANG");
        if (env != null && Supported(env)) return env;
        var s = Setting;
        return s != "auto" ? s : Auto();
    }

    public static string Auto()
    {
        try
        {
            if (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "vi" || CultureInfo.CurrentCulture.TwoLetterISOLanguageName == "vi") return "vi";
            using (var k = Registry.CurrentUser.OpenSubKey(@"Control Panel\International\User Profile"))
            {
                var langs = k != null ? k.GetValue("Languages") as string[] : null;
                if (langs != null) foreach (var l in langs) if (l != null && l.StartsWith("vi", StringComparison.OrdinalIgnoreCase)) return "vi";
            }
            using (var k = Registry.CurrentUser.OpenSubKey(@"Control Panel\International\Geo"))
                if (k != null && (k.GetValue("Nation") as string) == "251") return "vi";   // 251 = Vietnam
            string ui = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            if (Supported(ui)) return ui;
        }
        catch { }
        return "en";
    }

    // English -> { 中文, 日本語, 한국어, Español, Français }
    static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]> {
        // install / uninstall
        {"See how this PC is used", new[]{"查看电脑使用情况", "PCの使用状況を確認", "PC 사용 현황 보기", "Ver cómo se usa este PC", "Voir comment ce PC est utilisé"}},
        {"Remove Screen Time from this PC?\n\nAll recorded usage history will be deleted too.", new[]{"要从这台电脑移除 Screen Time 吗？\n\n所有已记录的使用历史也会被删除。", "この PC から Screen Time を削除しますか？\n\n記録された使用履歴もすべて削除されます。", "이 PC에서 Screen Time을 제거할까요?\n\n기록된 사용 기록도 모두 삭제됩니다.", "¿Quitar Screen Time de este PC?\n\nTambién se borrará todo el historial de uso.", "Supprimer Screen Time de ce PC ?\n\nTout l'historique d'utilisation sera aussi effacé."}},
        {"Uninstall Screen Time", new[]{"卸载 Screen Time", "Screen Time をアンインストール", "Screen Time 제거", "Desinstalar Screen Time", "Désinstaller Screen Time"}},
        {"Screen Time has been removed.", new[]{"Screen Time 已移除。", "Screen Time を削除しました。", "Screen Time이 제거되었습니다.", "Screen Time se ha quitado.", "Screen Time a été supprimé."}},
        {"Install Screen Time", new[]{"安装 Screen Time", "Screen Time をインストール", "Screen Time 설치", "Instalar Screen Time", "Installer Screen Time"}},
        {"Create a Desktop shortcut", new[]{"创建桌面快捷方式", "デスクトップにショートカットを作成", "바탕 화면 바로 가기 만들기", "Crear acceso directo en el escritorio", "Créer un raccourci sur le Bureau"}},
        {"Run in the background at sign-in (to record usage)", new[]{"登录时在后台运行（用于记录使用情况）", "サインイン時にバックグラウンドで実行（使用状況を記録）", "로그인 시 백그라운드에서 실행 (사용 기록)", "Ejecutar en segundo plano al iniciar sesión (para registrar el uso)", "Lancer en arrière-plan à l'ouverture de session (pour enregistrer l'usage)"}},
        {"Update", new[]{"更新", "更新", "업데이트", "Actualizar", "Mettre à jour"}},
        {"Install", new[]{"安装", "インストール", "설치", "Instalar", "Installer"}},
        {"Cancel", new[]{"取消", "キャンセル", "취소", "Cancelar", "Annuler"}},
        {"Installing…", new[]{"正在安装…", "インストール中…", "설치 중…", "Instalando…", "Installation…"}},
        {"Could not install: ", new[]{"无法安装：", "インストールできません: ", "설치할 수 없음: ", "No se pudo instalar: ", "Installation impossible : "}},
        {"Retry", new[]{"重试", "再試行", "다시 시도", "Reintentar", "Réessayer"}},
        {"Version 3.4", new[]{"版本 3.4", "バージョン 3.4", "버전 3.4", "Versión 3.4", "Version 3.4"}},
        {"Records when this PC is turned on, how long it is used and which apps.\nData stays on this PC and is never sent anywhere.", new[]{"记录电脑何时开机、使用多久、用了哪些应用。\n数据只保存在这台电脑上，不会发送到任何地方。", "PC がいつ起動され、どれくらい、どのアプリで使われたかを記録します。\nデータはこの PC にだけ保存され、外部に送信されません。", "PC가 언제 켜졌는지, 얼마나, 어떤 앱으로 사용됐는지 기록합니다.\n데이터는 이 PC에만 저장되며 어디에도 전송되지 않습니다.", "Registra cuándo se enciende este PC, cuánto se usa y qué apps.\nLos datos se quedan en este PC y nunca se envían.", "Enregistre quand ce PC est allumé, combien de temps et avec quelles apps.\nLes données restent sur ce PC et ne sont jamais envoyées."}},
        // tracker / tray
        {"idle", new[]{"无操作", "操作なし", "입력 없음", "inactivo", "inactif"}},
        {"locked", new[]{"已锁屏", "ロック中", "잠김", "bloqueado", "verrouillé"}},
        {"Settings", new[]{"设置", "設定", "설정", "Configuración", "Paramètres"}},
        {"Desktop", new[]{"桌面", "デスクトップ", "바탕 화면", "Escritorio", "Bureau"}},
        {"Lock screen", new[]{"锁屏", "ロック画面", "잠금 화면", "Pantalla de bloqueo", "Écran de verrouillage"}},
        {"Open Screen Time", new[]{"打开 Screen Time", "Screen Time を開く", "Screen Time 열기", "Abrir Screen Time", "Ouvrir Screen Time"}},
        {"Language", new[]{"语言", "言語", "언어", "Idioma", "Langue"}},
        {"Automatic", new[]{"自动", "自動", "자동", "Automático", "Automatique"}},
        {"Quit Screen Time (stop recording)", new[]{"退出 Screen Time（停止记录）", "Screen Time を終了（記録を停止）", "Screen Time 종료 (기록 중지)", "Salir de Screen Time (dejar de registrar)", "Quitter Screen Time (arrêter l'enregistrement)"}},
        {"today {0}", new[]{"今天 {0}", "今日 {0}", "오늘 {0}", "hoy {0}", "aujourd'hui {0}"}},
        {"Light", new[]{"浅色", "ライト", "밝게", "Claro", "Clair"}},
        {"Dark", new[]{"深色", "ダーク", "어둡게", "Oscuro", "Sombre"}},
        {"Switch to dark mode", new[]{"切换到深色模式", "ダークモードに切り替え", "어두운 모드로 전환", "Cambiar a modo oscuro", "Passer en mode sombre"}},
        {"Switch to light mode", new[]{"切换到浅色模式", "ライトモードに切り替え", "밝은 모드로 전환", "Cambiar a modo claro", "Passer en mode clair"}},
        // time units
        {" sec", new[]{"秒", "秒", "초", " s", " s"}},
        {" hr", new[]{"小时", "時間", "시간", " h", " h"}},
        {" min", new[]{"分钟", "分", "분", " min", " min"}},
        // panel
        {"Loading…", new[]{"加载中…", "読み込み中…", "불러오는 중…", "Cargando…", "Chargement…"}},
        {"No data yet", new[]{"暂无数据", "データなし", "데이터 없음", "Sin datos aún", "Pas encore de données"}},
        {"Screen Time is off\nClick to turn it back on", new[]{"Screen Time 已关闭\n点击重新开启", "Screen Time はオフです\nクリックしてオンに戻す", "Screen Time이 꺼져 있음\n클릭하여 다시 켜기", "Screen Time está apagado\nHaz clic para activarlo", "Screen Time est désactivé\nCliquez pour le réactiver"}},
        {"Day", new[]{"日", "日", "일", "Día", "Jour"}},
        {"Week", new[]{"周", "週", "주", "Semana", "Semaine"}},
        {"Today", new[]{"今天", "今日", "오늘", "Hoy", "Aujourd'hui"}},
        {"Yesterday", new[]{"昨天", "昨日", "어제", "Ayer", "Hier"}},
        {"Click to go back to today", new[]{"点击回到今天", "クリックで今日に戻る", "클릭하여 오늘로 이동", "Clic para volver a hoy", "Cliquez pour revenir à aujourd'hui"}},
        {"Tic — Screen Time's analysis assistant\nLearns usage habits from the last {0} days\nRuns on this PC: no internet, no data sent anywhere", new[]{"Tic — Screen Time 的分析助手\n从最近 {0} 天学习使用习惯\n在本机运行：无需联网，不发送任何数据", "Tic — Screen Time の分析アシスタント\n直近 {0} 日間から使い方の習慣を学習\nこの PC 上で動作：ネット不要、データ送信なし", "Tic — Screen Time 분석 도우미\n최근 {0}일 동안의 사용 습관을 학습\n이 PC에서 실행: 인터넷 불필요, 데이터 전송 없음", "Tic — asistente de análisis de Screen Time\nAprende tus hábitos de los últimos {0} días\nFunciona en este PC: sin internet, sin enviar datos", "Tic — l'assistant d'analyse de Screen Time\nApprend tes habitudes sur les {0} derniers jours\nFonctionne sur ce PC : sans internet, aucune donnée envoyée"}},
        {"Tic's insights", new[]{"Tic 的分析", "Tic のひとこと", "Tic의 분석", "Análisis de Tic", "Les conseils de Tic"}},
        {"learned {0} day", new[]{"已学习 {0} 天", "{0} 日分を学習", "{0}일 학습", "{0} día aprendido", "{0} jour appris"}},
        {"learned {0} days", new[]{"已学习 {0} 天", "{0} 日分を学習", "{0}일 학습", "{0} días aprendidos", "{0} jours appris"}},
        {"Show less", new[]{"收起", "閉じる", "접기", "Ver menos", "Moins"}},
        {"Show {0} more", new[]{"再看 {0} 条", "あと {0} 件", "{0}개 더 보기", "Ver {0} más", "Voir {0} de plus"}},
        {"Screen Time was off {0} – {1}", new[]{"Screen Time 被关闭 {0} – {1}", "Screen Time がオフ {0} – {1}", "Screen Time 꺼짐 {0} – {1}", "Screen Time apagado {0} – {1}", "Screen Time arrêté {0} – {1}"}},
        {"The PC was on but nothing was recorded: someone closed the app.", new[]{"电脑开着但没有记录：有人关闭了应用。", "PC は起動していたのに記録がありません。誰かがアプリを終了しました。", "PC는 켜져 있었지만 기록되지 않음: 누군가 앱을 종료했습니다.", "El PC estaba encendido pero no se registró nada: alguien cerró la app.", "Le PC était allumé mais rien n'a été enregistré : quelqu'un a fermé l'app."}},
        {"used", new[]{"已使用", "使用", "사용함", "de uso", "utilisé"}},
        {"no data yet", new[]{"暂无数据", "データなし", "데이터 없음", "sin datos", "aucune donnée"}},
        {"Usage time: ", new[]{"使用时间：", "使用時間: ", "사용 시간: ", "Tiempo de uso: ", "Temps d'utilisation : "}},
        {" left on without input)", new[]{"开着但无操作）", "操作なしで起動）", " 입력 없이 켜져 있음)", " encendido sin uso)", " allumé sans utilisation)"}},
        {"Turned on at", new[]{"开机时间", "起動時刻", "켠 시각", "Encendido a las", "Allumé à"}},
        {"Last used", new[]{"最近使用", "最終使用", "마지막 사용", "Último uso", "Dernier usage"}},
        {"In use", new[]{"使用中", "使用中", "사용 중", "En uso", "En cours"}},
        {"PC on for", new[]{"开机时长", "起動時間", "켜진 시간", "Encendido", "Allumé depuis"}},
        {"Times turned on", new[]{"开机次数", "起動回数", "켠 횟수", "Veces encendido", "Allumages"}},
        {"Apps", new[]{"应用", "アプリ", "앱", "Apps", "Apps"}},
        {"total ", new[]{"共 ", "合計 ", "합계 ", "total ", "total "}},
        {"On since yesterday", new[]{"昨天起开机", "昨日から起動中", "어제부터 켜짐", "Encendido desde ayer", "Allumé depuis hier"}},
        {"On since", new[]{"开机自", "起動開始", "켜진 시각", "Encendido desde", "Allumé depuis"}},
        {"Longest stretch", new[]{"最长连续使用", "最長連続使用", "최장 연속 사용", "Uso más largo", "Plus longue session"}},
        {"not turned on", new[]{"未开机", "起動なし", "켜지 않음", "sin encender", "pas allumé"}},
        {"unusual hour", new[]{"不常用时段", "珍しい時間", "드문 시간", "hora inusual", "heure inhabituelle"}},
        {"· unusual hour", new[]{"· 不常用时段", "· 珍しい時間", "· 드문 시간", "· hora inusual", "· heure inhabituelle"}},
        {"PC on in total ", new[]{"开机总计 ", "起動合計 ", "총 켜진 시간 ", "Encendido en total ", "Allumé au total "}},
        {"The PC was not turned on this day", new[]{"这天电脑没有开机", "この日は PC が起動されていません", "이 날은 PC가 켜지지 않았습니다", "El PC no se encendió este día", "Le PC n'a pas été allumé ce jour-là"}},
        {"Day before", new[]{"前一天", "前日", "전날", "Día anterior", "Veille"}},
        {"now", new[]{"现在", "現在", "지금", "ahora", "maintenant"}},
        {"Woke up", new[]{"唤醒", "復帰", "깨어남", "Reanudado", "Réveil"}},
        {"Woke from sleep", new[]{"从睡眠唤醒", "スリープから復帰", "절전에서 깨어남", "Reanudado tras suspensión", "Sortie de veille"}},
        {"Turned on", new[]{"开机", "起動", "켜짐", "Encendido", "Allumé"}},
        {" · shut down", new[]{" · 关机", " · シャットダウン", " · 종료", " · apagado", " · éteint"}},
        {" · slept", new[]{" · 睡眠", " · スリープ", " · 절전", " · suspendido", " · veille"}},
        {" · cut off", new[]{" · 异常断电", " · 強制終了", " · 강제 종료", " · cortado", " · coupé"}},
        {"· no input", new[]{"· 无操作", "· 操作なし", "· 입력 없음", "· sin uso", "· aucune activité"}},
        {"· not recorded yet", new[]{"· 尚未记录", "· 未記録", "· 아직 기록 없음", "· aún sin registrar", "· pas encore enregistré"}},
        {"{0} apps", new[]{"{0} 个应用", "{0} 個のアプリ", "앱 {0}개", "{0} apps", "{0} apps"}},
        {" · click for details", new[]{" · 点击查看详情", " · クリックで詳細", " · 클릭하여 자세히", " · clic para detalles", " · cliquez pour détails"}},
        {"{0}×", new[]{"{0} 次", "{0} 回", "{0}회", "{0} veces", "{0} fois"}},
        {" · used ", new[]{" · 使用 ", " · 使用 ", " · 사용 ", " · uso ", " · utilisé "}},
        {" idle)", new[]{" 无操作）", " 操作なし）", " 입력 없음)", " inactivo)", " inactif)"}},
        {"Show {0} more apps", new[]{"再看 {0} 个应用", "他 {0} 個のアプリ", "앱 {0}개 더 보기", "Ver {0} apps más", "Voir {0} apps de plus"}},
        {"Daily average", new[]{"日均", "1日平均", "일 평균", "Promedio diario", "Moyenne par jour"}},
        {"PC on per day (avg)", new[]{"日均开机时长", "1日平均起動時間", "일 평균 켜진 시간", "Encendido por día (prom.)", "Allumé par jour (moy.)"}},
        {"7-day total", new[]{"7 天合计", "7日間の合計", "7일 합계", "Total 7 días", "Total sur 7 jours"}},
        {"\nUsed: ", new[]{"\n使用：", "\n使用: ", "\n사용: ", "\nUso: ", "\nUtilisé : "}},
        {"not recorded", new[]{"未记录", "未記録", "기록 없음", "sin registrar", "non enregistré"}},
        {"\nPC on: ", new[]{"\n开机：", "\n起動: ", "\n켜진 시간: ", "\nEncendido: ", "\nAllumé : "}},
        {"\nClick to open this day", new[]{"\n点击查看这一天", "\nクリックでこの日を開く", "\n클릭하여 이 날 보기", "\nClic para ver este día", "\nCliquez pour voir ce jour"}},
        {"Avg", new[]{"均", "平均", "평균", "Prom", "Moy"}},
        {"Dashed = PC on (not recorded)", new[]{"虚线 = 开机（未记录）", "点線 = 起動（未記録）", "점선 = 켜짐 (기록 없음)", "Línea = encendido (sin registro)", "Pointillés = allumé (non enreg.)"}},
        {"Dashed bars = time the PC was on (days not recorded)", new[]{"虚线柱 = 开机时间（未记录的日子）", "点線の棒 = 起動時間（未記録の日）", "점선 막대 = 켜진 시간 (기록 없는 날)", "Barras punteadas = tiempo encendido (días sin registro)", "Barres pointillées = temps allumé (jours non enregistrés)"}},
        {"not", new[]{"未", "未", "기록", "sin", "pas"}},
        {"rec.", new[]{"记录", "記録", "없음", "reg.", "enreg."}},
        {"Faded bar = time the PC was on", new[]{"浅色背景 = 开机时间", "薄い背景 = 起動時間", "옅은 막대 = 켜진 시간", "Barra clara = tiempo encendido", "Barre claire = temps allumé"}},
        {"No usage recorded this week, only PC on time", new[]{"本周还没有记录使用时间，只有开机时间", "今週は使用時間の記録がなく、起動時間のみです", "이번 주는 사용 기록이 없고 켜진 시간만 있어요", "Sin uso registrado esta semana, solo tiempo encendido", "Aucun usage enregistré cette semaine, seulement le temps allumé"}},
        {"Apps this week", new[]{"本周应用", "今週のアプリ", "이번 주 앱", "Apps de la semana", "Apps de la semaine"}},
        {"Most used apps this week", new[]{"本周最常用的应用", "今週よく使ったアプリ", "이번 주 많이 쓴 앱", "Apps más usadas de la semana", "Apps les plus utilisées cette semaine"}},
        // categories
        {"Games", new[]{"游戏", "ゲーム", "게임", "Juegos", "Jeux"}},
        {"Entertainment", new[]{"娱乐", "エンタメ", "엔터테인먼트", "Entretenimiento", "Divertissement"}},
        {"Web", new[]{"网页", "Web", "웹", "Web", "Web"}},
        {"Chat", new[]{"聊天", "チャット", "채팅", "Chat", "Discussion"}},
        {"Study / work", new[]{"学习 / 工作", "勉強 / 仕事", "공부 / 업무", "Estudio / trabajo", "Études / travail"}},
        {"Music / video", new[]{"音乐 / 视频", "音楽 / 動画", "음악 / 동영상", "Música / vídeo", "Musique / vidéo"}},
        {"System", new[]{"系统", "システム", "시스템", "Sistema", "Système"}},
        {"Other", new[]{"其他", "その他", "기타", "Otros", "Autre"}},
        // Tic's insights
        {"There's no data for this day yet.", new[]{"这一天还没有可分析的数据。", "この日はまだ分析できるデータがありません。", "이 날은 아직 분석할 데이터가 없어요.", "Aún no hay datos de este día.", "Pas encore de données pour ce jour."}},
        {"The PC has barely been used today.", new[]{"今天电脑几乎还没用过。", "今日は PC がほとんど使われていません。", "오늘은 PC를 거의 쓰지 않았어요.", "Hoy casi no se ha usado el PC.", "Le PC a très peu servi aujourd'hui."}},
        {"The PC was barely used this day.", new[]{"这一天电脑几乎没用过。", "この日は PC がほとんど使われませんでした。", "이 날은 PC를 거의 쓰지 않았어요.", "Ese día casi no se usó el PC.", "Le PC a très peu servi ce jour-là."}},
        {"The PC was used at {0}, a time it has never been used before.", new[]{"电脑在 {0} 被使用，这个时段以前从未有人用过。", "{0} に PC が使われました。これまで一度も使われなかった時間帯です。", "{0}에 PC가 사용됐어요. 지금까지 한 번도 쓰지 않던 시간대예요.", "El PC se usó a las {0}, una hora en la que nunca se había usado.", "Le PC a été utilisé à {0}, un créneau jamais utilisé auparavant."}},
        {"The PC was used at {0}, a time it's rarely used (only {1} of {2} days).", new[]{"电脑在 {0} 被使用，这个时段平时很少有人用（{2} 天中仅 {1} 天）。", "{0} に PC が使われました。普段ほとんど使わない時間帯です（{2} 日中 {1} 日のみ）。", "{0}에 PC가 사용됐어요. 평소 거의 쓰지 않는 시간대예요 ({2}일 중 {1}일).", "El PC se usó a las {0}, una hora poco habitual (solo {1} de {2} días).", "Le PC a été utilisé à {0}, un créneau rarement utilisé (seulement {1} jours sur {2})."}},
        {"{0} more than usual today (usually about {1} by this time).", new[]{"今天比平时多用了 {0}（平时到这个时间约 {1}）。", "今日はいつもより {0} 多く使っています（普段この時間までは約 {1}）。", "오늘은 평소보다 {0} 더 썼어요 (평소 이 시간까지 약 {1}).", "Hoy {0} más de lo habitual (normalmente unos {1} a esta hora).", "{0} de plus que d'habitude aujourd'hui (environ {1} à cette heure d'habitude)."}},
        {"{0} more than usual this day (usually about {1} a day).", new[]{"这一天比平时多用了 {0}（平时每天约 {1}）。", "この日はいつもより {0} 多く使いました（普段は1日約 {1}）。", "이 날은 평소보다 {0} 더 썼어요 (평소 하루 약 {1}).", "Ese día {0} más de lo habitual (normalmente unos {1} al día).", "{0} de plus que d'habitude ce jour-là (environ {1} par jour d'habitude)."}},
        {"{0} less than usual today (usually about {1} by this time).", new[]{"今天比平时少用了 {0}（平时到这个时间约 {1}）。", "今日はいつもより {0} 少なめです（普段この時間までは約 {1}）。", "오늘은 평소보다 {0} 덜 썼어요 (평소 이 시간까지 약 {1}).", "Hoy {0} menos de lo habitual (normalmente unos {1} a esta hora).", "{0} de moins que d'habitude aujourd'hui (environ {1} à cette heure d'habitude)."}},
        {"{0} less than usual this day (usually about {1} a day).", new[]{"这一天比平时少用了 {0}（平时每天约 {1}）。", "この日はいつもより {0} 少なめでした（普段は1日約 {1}）。", "이 날은 평소보다 {0} 덜 썼어요 (평소 하루 약 {1}).", "Ese día {0} menos de lo habitual (normalmente unos {1} al día).", "{0} de moins que d'habitude ce jour-là (environ {1} par jour d'habitude)."}},
        {"Usage today matches your usual habits (usually about {0} by this time).", new[]{"今天的使用情况和平时差不多（平时到这个时间约 {0}）。", "今日の使い方はいつも通りです（普段この時間までは約 {0}）。", "오늘 사용량은 평소 습관과 비슷해요 (평소 이 시간까지 약 {0}).", "El uso de hoy coincide con tus hábitos (normalmente unos {0} a esta hora).", "L'usage d'aujourd'hui correspond à tes habitudes (environ {0} à cette heure)."}},
        {"Usage this day matched your usual habits (usually about {0} a day).", new[]{"这一天的使用情况和平时差不多（平时每天约 {0}）。", "この日の使い方はいつも通りでした（普段は1日約 {0}）。", "이 날 사용량은 평소 습관과 비슷했어요 (평소 하루 약 {0}).", "El uso de ese día coincidió con tus hábitos (normalmente unos {0} al día).", "L'usage de ce jour correspondait à tes habitudes (environ {0} par jour)."}},
        {"{0} was used for {1}, {2}× the usual ({3}).", new[]{"{0} 用了 {1}，是平时的 {2} 倍（{3}）。", "{0} を {1} 使用。いつもの {2} 倍です（{3}）。", "{0}을(를) {1} 사용했어요. 평소의 {2}배예요 ({3}).", "{0} se usó {1}, {2}× lo habitual ({3}).", "{0} a été utilisé {1}, soit {2}× l'habitude ({3})."}},
        {"First time I've seen {0} on this PC ({1}).", new[]{"第一次看到这台电脑使用 {0}（{1}）。", "この PC で {0} を見たのは初めてです（{1}）。", "이 PC에서 {0}을(를) 처음 봤어요 ({1}).", "Es la primera vez que veo {0} en este PC ({1}).", "C'est la première fois que je vois {0} sur ce PC ({1})."}},
        {"The PC was used in the early morning (from {0}). Staying up late makes tomorrow harder.", new[]{"电脑在凌晨被使用（从 {0} 开始）。熬夜第二天会很累哦。", "早朝に PC が使われました（{0} から）。夜更かしは翌日つらくなりますよ。", "새벽에 PC가 사용됐어요 ({0}부터). 늦게 자면 다음 날 힘들어요.", "El PC se usó de madrugada (desde las {0}). Trasnochar pasa factura al día siguiente.", "Le PC a été utilisé tôt le matin (dès {0}). Veiller tard rend le lendemain difficile."}},
        {"The PC was used until {0}. Try to get to bed a bit earlier.", new[]{"电脑一直用到 {0}。早点睡对身体好哦。", "{0} まで PC が使われました。少し早めに寝ましょう。", "{0}까지 PC를 사용했어요. 조금 일찍 자 보세요.", "El PC se usó hasta las {0}. Intenta acostarte un poco antes.", "Le PC a été utilisé jusqu'à {0}. Essaie de te coucher un peu plus tôt."}},
        {"One session lasted {0} ({1}–{2}). Rest your eyes for a few minutes every hour.", new[]{"有一次连续使用了 {0}（{1}–{2}）。每小时让眼睛休息几分钟吧。", "連続で {0} 使った時間がありました（{1}–{2}）。1時間ごとに数分目を休めましょう。", "한 번에 {0} 연속으로 사용했어요 ({1}–{2}). 한 시간마다 몇 분씩 눈을 쉬게 해 주세요.", "Una sesión duró {0} ({1}–{2}). Descansa la vista unos minutos cada hora.", "Une session a duré {0} ({1}–{2}). Repose tes yeux quelques minutes chaque heure."}},
        {"{0} took {1}% of the time.", new[]{"{0} 占了 {1}% 的使用时间。", "{0} が使用時間の {1}% を占めています。", "{0}이(가) 사용 시간의 {1}%를 차지해요.", "{0} ocupó el {1}% del tiempo.", "{0} a occupé {1} % du temps."}},
        {"I've only learned {0} days so far. In {1} more days I can compare with your usual.", new[]{"我才学习了 {0} 天。再过 {1} 天就能和平时作比较了。", "まだ {0} 日分しか学習していません。あと {1} 日でいつもと比べられます。", "아직 {0}일밖에 배우지 못했어요. {1}일 더 지나면 평소와 비교할 수 있어요.", "Solo llevo {0} días aprendiendo. En {1} días más podré compararlo con lo habitual.", "Je n'ai appris que {0} jours. Dans {1} jours je pourrai comparer avec d'habitude."}},
        {"I've learned {0}/7 days; insights will keep getting better.", new[]{"我已学习 {0}/7 天，分析会越来越准确。", "{0}/7 日分を学習しました。これからもっと正確になります。", "{0}/7일 학습했어요. 분석이 점점 더 정확해질 거예요.", "Llevo {0}/7 días aprendidos; los análisis irán mejorando.", "J'ai appris {0}/7 jours ; les conseils vont s'améliorer."}},
        {"Used {0} today, mostly {1} ({2}).", new[]{"今天使用了 {0}，最多的是{1}（{2}）。", "今日は {0} 使用、一番多いのは{1}（{2}）。", "오늘 {0} 사용, 가장 많은 건 {1} ({2}).", "Hoy {0} de uso, sobre todo {1} ({2}).", "{0} d'utilisation aujourd'hui, surtout {1} ({2})."}},
        {"Used {0} this day, mostly {1} ({2}).", new[]{"这一天使用了 {0}，最多的是{1}（{2}）。", "この日は {0} 使用、一番多いのは{1}（{2}）。", "이 날 {0} 사용, 가장 많은 건 {1} ({2}).", "Ese día {0} de uso, sobre todo {1} ({2}).", "{0} d'utilisation ce jour-là, surtout {1} ({2})."}},
        {"Most of the time went to study / work ({0}%). Nice work!", new[]{"大部分时间用于学习 / 工作（{0}%）。做得好！", "ほとんどの時間が勉強 / 仕事でした（{0}%）。よく頑張りました！", "대부분의 시간을 공부 / 업무에 썼어요 ({0}%). 잘했어요!", "La mayor parte del tiempo fue estudio / trabajo ({0}%). ¡Buen trabajo!", "La plupart du temps était études / travail ({0} %). Bravo !"}},
        {"Games and entertainment took {0}% of the time. Remember to take breaks and move around.", new[]{"游戏和娱乐占了 {0}% 的时间。记得适当休息、活动一下哦。", "ゲームとエンタメが {0}% を占めました。休憩や軽い運動も忘れずに。", "게임과 엔터테인먼트가 {0}%를 차지했어요. 틈틈이 쉬고 움직여 주세요.", "Juegos y entretenimiento ocuparon el {0}% del tiempo. Recuerda descansar y moverte.", "Jeux et divertissement ont pris {0} % du temps. Pense à faire des pauses et à bouger."}},
        {"You took breaks and never sat for more than an hour straight. Good for your eyes!", new[]{"有适当休息，没有连续坐超过 1 小时。对眼睛很好！", "こまめに休憩して、1時間以上続けて座りませんでした。目に優しいですね！", "중간중간 쉬었고 한 번도 1시간 넘게 연속으로 앉아 있지 않았어요. 눈에 좋아요!", "Hiciste pausas y nunca estuviste más de una hora seguida. ¡Bien por tus ojos!", "Tu as fait des pauses, jamais plus d'une heure d'affilée. Bon pour tes yeux !"}},
        {"Used {0} this week, mostly {1} ({2}).", new[]{"本周共使用 {0}，最多的是{1}（{2}）。", "今週は合計 {0} 使用、一番多いのは{1}（{2}）。", "이번 주 총 {0} 사용, 가장 많은 건 {1} ({2}).", "Esta semana {0} de uso, sobre todo {1} ({2}).", "{0} d'utilisation cette semaine, surtout {1} ({2})."}},
        {"Everything looks normal, nothing unusual.", new[]{"一切正常，没有异常。", "すべて普段通り、特に変わったことはありません。", "모두 평소와 같아요. 특이한 점은 없어요.", "Todo normal, nada fuera de lo común.", "Tout est normal, rien d'inhabituel."}},
        {"There's no data for this week yet.", new[]{"这一周还没有可分析的数据。", "この週はまだ分析できるデータがありません。", "이번 주는 아직 분석할 데이터가 없어요.", "Aún no hay datos de esta semana.", "Pas encore de données pour cette semaine."}},
        {"Daily average is up {0}% from last week ({1} → {2}).", new[]{"日均使用比上周增加了 {0}%（{1} → {2}）。", "1日平均が先週より {0}% 増えました（{1} → {2}）。", "일 평균이 지난주보다 {0}% 늘었어요 ({1} → {2}).", "El promedio diario subió un {0}% respecto a la semana pasada ({1} → {2}).", "La moyenne par jour a augmenté de {0} % par rapport à la semaine dernière ({1} → {2})."}},
        {"Daily average is down {0}% from last week ({1} → {2}).", new[]{"日均使用比上周减少了 {0}%（{1} → {2}）。", "1日平均が先週より {0}% 減りました（{1} → {2}）。", "일 평균이 지난주보다 {0}% 줄었어요 ({1} → {2}).", "El promedio diario bajó un {0}% respecto a la semana pasada ({1} → {2}).", "La moyenne par jour a baissé de {0} % par rapport à la semaine dernière ({1} → {2})."}},
        {"Usage is steady, close to last week ({0}/day).", new[]{"使用情况稳定，和上周差不多（{0}/天）。", "使い方は安定していて、先週とほぼ同じです（1日 {0}）。", "사용량이 안정적이고 지난주와 비슷해요 (하루 {0}).", "El uso es estable, similar a la semana pasada ({0}/día).", "L'usage est stable, proche de la semaine dernière ({0}/jour)."}},
        {"The PC is used most around {0}:00–{1}:00.", new[]{"电脑最常在 {0}:00–{1}:00 之间使用。", "PC は {0}:00–{1}:00 ごろに一番よく使われています。", "PC는 {0}:00–{1}:00쯤 가장 많이 쓰여요.", "El PC se usa más entre las {0}:00 y las {1}:00.", "Le PC est surtout utilisé vers {0}:00–{1}:00."}},
        {"Busiest day: {0} ({1}).", new[]{"使用最多的一天：{0}（{1}）。", "一番使った日: {0}（{1}）。", "가장 많이 쓴 날: {0} ({1}).", "Día con más uso: {0} ({1}).", "Jour le plus chargé : {0} ({1})."}},
        {"The PC was used after 23:00 on {0} days. Remember to get enough sleep.", new[]{"有 {0} 天电脑在 23:00 以后还在使用。记得睡够觉哦。", "{0} 日間、23:00 以降に PC が使われました。しっかり睡眠をとりましょう。", "{0}일 동안 23:00 이후에도 PC를 사용했어요. 충분히 주무세요.", "El PC se usó después de las 23:00 durante {0} días. Recuerda dormir lo suficiente.", "Le PC a été utilisé après 23:00 pendant {0} jours. Pense à dormir suffisamment."}},
        {"I need data from last week to compare the two weeks.", new[]{"需要上周的数据才能比较两周。", "2週間を比べるには先週のデータが必要です。", "두 주를 비교하려면 지난주 데이터가 필요해요.", "Necesito datos de la semana pasada para comparar.", "J'ai besoin des données de la semaine dernière pour comparer."}},
    };

    // for the tests: every English text used in the code must be in the table
    public static bool Has(string en) { return Table.ContainsKey(en); }
}
