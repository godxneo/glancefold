using System;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
namespace GlanceFold;
internal static class L10n
{
	public static readonly string[] Codes = new string[10] { "zh", "en", "ja", "zh-TW", "ko", "es", "de", "fr", "pt", "ru" };

	public static readonly string[] Names = new string[10] { "中文", "English", "日本語", "繁體中文", "한국어", "Español", "Deutsch", "Français", "Português", "Русский" };

	public static string Lang = "zh";

	private static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>
	{
		{
			"Title",
			new string[10] { "GlanceFold", "GlanceFold", "GlanceFold", "GlanceFold", "GlanceFold", "GlanceFold", "GlanceFold", "GlanceFold", "GlanceFold", "GlanceFold" }
		},
		{
			"PickFolders",
			new string[10] { "管理文件夹", "Manage folders…", "フォルダを選択…", "選擇資料夾（可多選）", "폴더 선택…", "Elegir carpetas…", "Ordner wählen…", "Choisir des dossiers…", "Escolher pastas…", "Выбрать папки…" }
		},
		{
			"AddFolder",
			new string[10] { "添加文件夹", "Add folder", "フォルダを追加", "新增資料夾", "폴더 추가", "Añadir carpeta", "Ordner hinzufügen", "Ajouter un dossier", "Adicionar pasta", "Добавить папку" }
		},
		{
			"Back",
			new string[10] { "← 返回", "← Back", "← 戻る", "← 返回", "← 뒤로", "← Atrás", "← Zurück", "← Retour", "← Voltar", "← Назад" }
		},
		{
			"Up",
			new string[10] { "↑ 上级", "↑ Up", "↑ 上へ", "↑ 上一層", "↑ 상위", "↑ Arriba", "↑ Nach oben", "↑ Haut", "↑ Acima", "↑ Вверх" }
		},
		{
			"Refresh",
			new string[10] { "刷新", "Refresh", "更新", "重新整理", "새로 고침", "Actualizar", "Aktualisieren", "Actualiser", "Atualizar", "Обновить" }
		},
		{
			"Search",
			new string[10] { "搜索", "Search", "検索", "搜尋", "검색", "Buscar", "Suche", "Rechercher", "Pesquisar", "Поиск" }
		},
		{
			"Sort",
			new string[10] { "排序", "Sort", "並び替え", "排序", "정렬", "Ordenar", "Sortieren", "Trier", "Ordenar", "Сортировка" }
		},
		{
			"All",
			new string[10] { "全部", "All", "すべて", "全部", "전체", "Todo", "Alle", "Tout", "Tudo", "Все" }
		},
		{
			"Scanning",
			new string[10] { "正在扫描…", "Scanning…", "スキャン中…", "正在掃描…", "스캔 중…", "Escaneando…", "Scannen…", "Analyse en cours…", "Analisando…", "Сканирование…" }
		},
		{
			"ScanFailed",
			new string[10] { "扫描失败：", "Scan failed: ", "スキャン失敗：", "掃描失敗：", "스캔 실패: ", "Error al escanear: ", "Scan fehlgeschlagen: ", "Échec de l'analyse : ", "Falha na análise: ", "Ошибка сканирования: " }
		},
		{
			"BackgroundNote",
            new string[10] { "正在加载…", "Loading…", "読み込み中…", "正在載入…", "읽는 중…", "Cargando…", "Laden…", "Chargement…", "Carregando…", "Загрузка…" }
		},
		{
			"Status",
            new string[10] { "共 {0} 项", "{0} items", "{0} 件", "共 {0} 項", "{0}개 항목", "{0} elementos", "{0} Elemente", "{0} éléments", "{0} itens", "{0} элементов" }
		},
		{
			"PromptPick",
			new string[10] { "点左上角「管理文件夹」，或把多个文件夹一起拖进窗口。", "Click “Manage folders…” at the top left, or drag folders into the window.", "左上の「フォルダを選択…」をクリックするか、フォルダをドラッグしてください。", "點左上角「選擇資料夾（可多選）」，或把多個資料夾一起拖進視窗。", "왼쪽 위의 “폴더 선택…”을 클릭하거나 폴더를 창에 끌어다 놓으세요.", "Haz clic en «Elegir carpetas…» arriba a la izquierda, o arrastra carpetas a la ventana.", "Klicken Sie oben links auf „Ordner wählen…“ oder ziehen Sie Ordner ins Fenster.", "Cliquez sur « Choisir des dossiers… » en haut à gauche, ou glissez des dossiers dans la fenêtre.", "Clique em “Escolher pastas…” no canto superior esquerdo ou arraste pastas para a janela.", "Нажмите «Выбрать папки…» слева вверху или перетащите папки в окно." }
		},
		{
			"ClosedAll",
			new string[10] { "已关闭全部标签。点「管理文件夹」或把文件夹拖进窗口。", "All tabs closed. Click “Manage folders…” or drag folders into the window.", "すべてのタブを閉じました。「フォルダを選択…」またはドラッグしてください。", "已關閉全部標籤。點「選擇資料夾（可多選）」或把資料夾拖進視窗。", "모든 탭을 닫았습니다. “폴더 선택…”을 클릭하거나 폴더를 끌어다 놓으세요.", "Todas las pestañas cerradas. Haz clic en «Elegir carpetas…» o arrastra carpetas a la ventana.", "Alle Tabs geschlossen. Klicken Sie auf „Ordner wählen…“ oder ziehen Sie Ordner ins Fenster.", "Tous les onglets sont fermés. Cliquez sur « Choisir des dossiers… » ou glissez des dossiers dans la fenêtre.", "Todas as guias fechadas. Clique em “Escolher pastas…” ou arraste pastas para a janela.", "Все вкладки закрыты. Нажмите «Выбрать папки…» или перетащите папки в окно." }
		},
		{
			"AddDesc",
			new string[10] { "选择要添加显示的文件夹（可以再添加多个）", "Choose a folder to add (you can add more)", "追加するフォルダを選択（複数追加できます）", "選擇要新增顯示的資料夾（可以再新增多個）", "추가할 폴더 선택 (여러 개 추가 가능)", "Elige una carpeta para añadir (puedes añadir más)", "Ordner zum Hinzufügen wählen (weitere möglich)", "Choisissez un dossier à ajouter (plusieurs possibles)", "Escolha uma pasta para adicionar (pode adicionar mais)", "Выберите папку для добавления (можно ещё)" }
		},
		{
			"OpenInTab",
			new string[10] { "在此标签页打开", "Open in this tab", "このタブで開く", "在此標籤頁開啟", "이 탭에서 열기", "Abrir en esta pestaña", "In diesem Tab öffnen", "Ouvrir dans cet onglet", "Abrir nesta guia", "Открыть в этой вкладке" }
		},
		{
			"OpenExplorer",
			new string[10] { "在资源管理器打开", "Open in Explorer", "エクスプローラーで開く", "在檔案總管開啟", "탐색기에서 열기", "Abrir en el Explorador", "Im Explorer öffnen", "Ouvrir dans l'Explorateur", "Abrir no Explorador", "Открыть в Проводнике" }
		},
		{
			"Open",
			new string[10] { "打开", "Open", "開く", "開啟", "열기", "Abrir", "Öffnen", "Ouvrir", "Abrir", "Открыть" }
		},
		{
			"OpenLocation",
			new string[10] { "打开所在位置", "Open file location", "場所を開く", "開啟所在位置", "파일 위치 열기", "Abrir ubicación del archivo", "Dateispeicherort öffnen", "Ouvrir l'emplacement du fichier", "Abrir local do arquivo", "Открыть расположение файла" }
		},
		{
			"CopyPath",
			new string[10] { "复制路径", "Copy path", "パスをコピー", "複製路徑", "경로 복사", "Copiar ruta", "Pfad kopieren", "Copier le chemin", "Copiar caminho", "Копировать путь" }
		},
		{
			"OpenFailed",
			new string[10] { "打开失败：", "Failed to open: ", "開けませんでした：", "開啟失敗：", "열기 실패: ", "Error al abrir: ", "Öffnen fehlgeschlagen: ", "Échec de l'ouverture : ", "Falha ao abrir: ", "Не удалось открыть: " }
		},
		{
			"Files",
			new string[10] { "{0} 个文件", "{0} files", "{0} ファイル", "{0} 個檔案", "파일 {0}개", "{0} archivos", "{0} Dateien", "{0} fichiers", "{0} arquivos", "файлов: {0}" }
		},
		{
			"Calculating",
			new string[10] { "计算中…", "calculating…", "計算中…", "計算中…", "계산 중…", "calculando…", "wird berechnet…", "calcul en cours…", "calculando…", "вычисление…" }
		},
		{
			"Approx",
			new string[10] { "约 ", "~", "約 ", "約 ", "약 ", "~", "~", "~", "~", "~" }
		},
		{
			"ManageHint",
			new string[10] { "每个文件夹有独立标签，只有“全部”合并显示。移除仅关闭标签。", "Each folder opens in its own tab. Only “All” combines folders.", "「フォルダを追加」で複数追加できます。各フォルダがタブになります。", "點「新增資料夾」可以逐個加入多個資料夾，每個資料夾一個標籤頁。", "“폴더 추가”로 여러 폴더를 추가할 수 있으며, 각 폴더가 탭이 됩니다.", "Usa «Añadir carpeta» para agregar varias carpetas; cada una tendrá su pestaña.", "Mit „Ordner hinzufügen“ mehrere Ordner hinzufügen; jeder bekommt einen eigenen Tab.", "Utilisez « Ajouter un dossier » pour ajouter plusieurs dossiers ; chacun aura son onglet.", "Use “Adicionar pasta” para adicionar várias pastas; cada uma terá sua guia.", "Кнопкой «Добавить папку» можно добавить несколько папок; у каждой будет своя вкладка." }
		},
		{
			"ManageAdd",
			new string[10] { "添加文件夹…", "Add folder…", "フォルダを追加…", "新增資料夾…", "폴더 추가…", "Añadir carpeta…", "Ordner hinzufügen…", "Ajouter un dossier…", "Adicionar pasta…", "Добавить папку…" }
		},
		{
			"ManageAddDesc",
			new string[10] { "选择要加入显示的文件夹（可以重复添加多个）", "Choose a folder to add (repeat to add more)", "追加するフォルダを選択（繰り返し追加できます）", "選擇要加入顯示的資料夾（可以重複新增多個）", "추가할 폴더 선택 (반복해 여러 개 추가 가능)", "Elige una carpeta para añadir (repite para añadir más)", "Ordner zum Hinzufügen wählen (wiederholen für weitere)", "Choisissez un dossier à ajouter (répétez pour en ajouter d'autres)", "Escolha uma pasta para adicionar (repita para adicionar mais)", "Выберите папку для добавления (повторите для других)" }
		},
		{
			"ManageRemove",
			new string[10] { "移除选中", "Remove selected", "選択を削除", "移除選取", "선택 항목 제거", "Quitar seleccionado", "Ausgewählte entfernen", "Retirer la sélection", "Remover selecionado", "Удалить выбранное" }
		},
		{
			"ManageClear",
			new string[10] { "清空", "Clear all", "すべて削除", "清空", "모두 지우기", "Borrar todo", "Alle entfernen", "Tout effacer", "Limpar tudo", "Очистить всё" }
		},
		{
			"OK",
			new string[10] { "确定", "OK", "OK", "確定", "확인", "Aceptar", "OK", "OK", "OK", "ОК" }
		},
		{
			"Cancel",
			new string[10] { "取消", "Cancel", "キャンセル", "取消", "취소", "Cancelar", "Abbrechen", "Annuler", "Cancelar", "Отмена" }
		},
		{
			"AtLeastOne",
			new string[10] { "请至少添加一个文件夹。", "Please add at least one folder.", "フォルダを1つ以上追加してください。", "請至少新增一個資料夾。", "폴더를 하나 이상 추가하세요.", "Añade al menos una carpeta.", "Bitte mindestens einen Ordner hinzufügen.", "Veuillez ajouter au moins un dossier.", "Adicione pelo menos uma pasta.", "Добавьте хотя бы одну папку." }
		}
	};

	private static readonly Dictionary<string, string[]> Sorts = new Dictionary<string, string[]>
	{
		{
			"zh",
			new string[8] { "名称 A→Z", "名称 Z→A", "大小 大→小", "大小 小→大", "最近修改", "最早修改", "类型", "文件数 多→少" }
		},
		{
			"en",
			new string[8] { "Name A→Z", "Name Z→A", "Size large→small", "Size small→large", "Recently modified", "Oldest modified", "Type", "File count" }
		},
		{
			"ja",
			new string[8] { "名前 A→Z", "名前 Z→A", "サイズ 大→小", "サイズ 小→大", "更新日時（新しい順）", "更新日時（古い順）", "種類", "ファイル数" }
		},
		{
			"zh-TW",
			new string[8] { "名稱 A→Z", "名稱 Z→A", "大小 大→小", "大小 小→大", "最近修改", "最早修改", "類型", "檔案數 多→少" }
		},
		{
			"ko",
			new string[8] { "이름 A→Z", "이름 Z→A", "크기 큰→작은", "크기 작은→큰", "최근 수정", "오래된 수정", "종류", "파일 수" }
		},
		{
			"es",
			new string[8] { "Nombre A→Z", "Nombre Z→A", "Tamaño mayor→menor", "Tamaño menor→mayor", "Modificado recientemente", "Modificado hace más", "Tipo", "N.º de archivos" }
		},
		{
			"de",
			new string[8] { "Name A→Z", "Name Z→A", "Größe groß→klein", "Größe klein→groß", "Zuletzt geändert", "Älteste Änderung", "Typ", "Dateianzahl" }
		},
		{
			"fr",
			new string[8] { "Nom A→Z", "Nom Z→A", "Taille grand→petit", "Taille petit→grand", "Modifié récemment", "Modifié il y a longtemps", "Type", "Nombre de fichiers" }
		},
		{
			"pt",
			new string[8] { "Nome A→Z", "Nome Z→A", "Tamanho maior→menor", "Tamanho menor→maior", "Modificado recentemente", "Modificação mais antiga", "Tipo", "N.º de arquivos" }
		},
		{
			"ru",
			new string[8] { "Имя A→Z", "Имя Z→A", "Размер большой→малый", "Размер малый→большой", "Недавно изменённые", "Давно изменённые", "Тип", "Число файлов" }
		}
	};

	private static readonly Dictionary<string, string[]> Kinds = new Dictionary<string, string[]>
	{
		{
			"zh",
			new string[7] { "文件夹", "视频", "图片", "音频", "文档", "程序", "其他" }
		},
		{
			"en",
			new string[7] { "Folder", "Video", "Image", "Audio", "Document", "Program", "Other" }
		},
		{
			"ja",
			new string[7] { "フォルダ", "動画", "画像", "音声", "ドキュメント", "プログラム", "その他" }
		},
		{
			"zh-TW",
			new string[7] { "資料夾", "影片", "圖片", "音訊", "文件", "程式", "其他" }
		},
		{
			"ko",
			new string[7] { "폴더", "동영상", "이미지", "오디오", "문서", "프로그램", "기타" }
		},
		{
			"es",
			new string[7] { "Carpeta", "Vídeo", "Imagen", "Audio", "Documento", "Programa", "Otro" }
		},
		{
			"de",
			new string[7] { "Ordner", "Video", "Bild", "Audio", "Dokument", "Programm", "Sonstige" }
		},
		{
			"fr",
			new string[7] { "Dossier", "Vidéo", "Image", "Audio", "Document", "Programme", "Autre" }
		},
		{
			"pt",
			new string[7] { "Pasta", "Vídeo", "Imagem", "Áudio", "Documento", "Programa", "Outro" }
		},
		{
			"ru",
			new string[7] { "Папка", "Видео", "Изображение", "Аудио", "Документ", "Программа", "Прочее" }
		}
	};

	public static int Index
	{
		get
		{
			int num = Array.IndexOf(Codes, Lang);
			if (num < 0)
			{
				return 1;
			}
			return num;
		}
	}

	public static object[] SortOptions
	{
		get
		{
			if (!Sorts.TryGetValue(Lang, out var value))
			{
				value = Sorts["en"];
			}
			return value.Cast<object>().ToArray();
		}
	}

	public static string S(string key)
	{
		if (!T.TryGetValue(key, out var value))
		{
			return key;
		}
		return value[Index];
	}

	public static string Kind(string kind)
	{
		int num = kind switch
		{
			"文件夹" => 0, 
			"视频" => 1, 
			"图片" => 2, 
			"音频" => 3, 
			"文档" => 4, 
			"程序" => 5, 
			_ => 6, 
		};
		if (!Kinds.TryGetValue(Lang, out var value))
		{
			value = Kinds["en"];
		}
		return value[num];
	}

    public static bool FollowSystem;
    public static string SystemLang
    {
        get
        {
            var ui = CultureInfo.CurrentUICulture;
            var code = ui.TwoLetterISOLanguageName;
            if (new[]{"zh-TW","zh-HK","zh-MO","zh-Hant"}.Any(x => ui.Name.StartsWith(x, StringComparison.OrdinalIgnoreCase)))
                code = "zh-TW";
            return Codes.Contains(code) ? code : "en";
        }
    }

    public static void Load(string saved)
    {
        FollowSystem = Array.IndexOf(Codes, saved) < 0;
        Lang = FollowSystem ? SystemLang : saved;
    }

    private static readonly Dictionary<string, string[]> CardSizes = new Dictionary<string, string[]>
		{
			{
				"zh",
				new string[5] { "特小", "小", "中", "大", "特大" }
			},
			{
				"en",
				new string[5] { "Extra small", "Small", "Medium", "Large", "Extra large" }
			},
			{
				"ja",
				new string[5] { "特小", "小", "中", "大", "特大" }
			},
			{
				"zh-TW",
				new string[5] { "特小", "小", "中", "大", "特大" }
			},
			{
				"ko",
				new string[5] { "아주 작게", "작게", "보통", "크게", "아주 크게" }
			},
			{
				"es",
				new string[5] { "Muy pequeño", "Pequeño", "Mediano", "Grande", "Muy grande" }
			},
			{
				"de",
				new string[5] { "Sehr klein", "Klein", "Mittel", "Groß", "Sehr groß" }
			},
			{
				"fr",
				new string[5] { "Très petit", "Petit", "Moyen", "Grand", "Très grand" }
			},
			{
				"pt",
				new string[5] { "Muito pequeno", "Pequeno", "Médio", "Grande", "Muito grande" }
			},
			{
				"ru",
				new string[5] { "Очень мелкий", "Мелкий", "Средний", "Крупный", "Очень крупный" }
			}
		};

    public static object[] CardSizeOptions =>
        (CardSizes.TryGetValue(Lang, out var choices) ? choices : CardSizes["en"]).Cast<object>().ToArray();

    static L10n()
    {
        T["Offline"] = new[] { "目录不可用，按 F5 重试", "Unavailable · F5 to retry", "利用不可 · F5 で再試行", "目錄無法使用，按 F5 重試", "사용 불가 · F5 재시도", "No disponible · F5 para reintentar", "Nicht verfügbar · F5 wiederholen", "Indisponible · F5 pour réessayer", "Indisponível · F5 para repetir", "Недоступно · F5 для повтора" };
        T["Partial"] = new[] { "部分未读取", "Incomplete", "一部未読", "部分未讀取", "일부 누락", "Incompleto", "Unvollständig", "Incomplet", "Incompleto", "Неполные данные" };
        T["WriteError"] = new[] { "无法保存设置", "Could not save settings", "設定の保存に失敗", "無法儲存設定", "설정 저장 실패", "Error al guardar", "Speichern fehlgeschlagen", "Enregistrement impossible", "Falha ao salvar", "Не удалось сохранить" };
        T["ConfirmOpen"] = new[] { "是否打开此程序或快捷方式？", "Open this program or shortcut?", "このプログラムまたはショートカットを開きますか？", "要開啟此程式或捷徑嗎？", "프로그램이나 바로 가기를 열까요?", "¿Abrir este programa o acceso directo?", "Programm oder Verknüpfung öffnen?", "Ouvrir ce programme ou raccourci ?", "Abrir programa ou atalho?", "Открыть программу или ярлык?" };
        T["Matches"] = new[] { "匹配 {0} 项，共 {1} 项", "{0} of {1} items", "{1} 件中 {0} 件", "符合 {0} 項，共 {1} 項", "전체 {1}개 중 {0}개", "{0} de {1} elementos", "{0} von {1} Elementen", "{0} sur {1} éléments", "{0} de {1} itens", "Найдено {0} из {1}" };
        T["Empty"] = new[] { "这里还没有可显示的内容", "Nothing to display", "表示する項目がありません", "沒有可顯示的內容", "표시할 항목 없음", "Nada que mostrar", "Keine Einträge", "Aucun élément", "Nenhum item", "Нет элементов" };
        T["NoMatch"] = new[] { "未找到匹配项，按 Esc 清空搜索", "No matches · Esc to clear", "一致なし · Esc で解除", "無符合項目，按 Esc 清除搜尋", "일치 항목 없음 · Esc 지우기", "Sin resultados · Esc para borrar", "Keine Treffer · Esc zum Löschen", "Aucun résultat · Échap pour effacer", "Sem resultados · Esc para limpar", "Нет совпадений · Esc для сброса" };
        T["ClearSearch"] = new[] { "清空搜索", "Clear search", "検索をクリア", "清除搜尋", "검색 지우기", "Borrar búsqueda", "Suche löschen", "Effacer la recherche", "Limpar pesquisa", "Очистить поиск" };
        T["SearchHint"] = new string[10] { "搜索文件夹和文件", "Search folders and files", "フォルダとファイルを検索", "搜尋資料夾和檔案", "폴더와 파일 검색", "Buscar carpetas y archivos", "Ordner und Dateien suchen", "Rechercher dossiers et fichiers", "Pesquisar pastas e arquivos", "Поиск папок и файлов" };
        T["Address"] = new[]{"地址","Address","アドレス","位址","주소","Dirección","Adresse","Adresse","Endereço","Адрес"};
        T["Language"] = new string[10] { "语言", "Language", "言語", "語言", "언어", "Idioma", "Sprache", "Langue", "Idioma", "Язык" };
        T["SystemDefault"] = new string[10] { "系统默认", "System default", "システム既定", "系統預設", "시스템 기본값", "Predeterminado del sistema", "Systemstandard", "Par défaut du système", "Padrão do sistema", "По умолчанию" };
        T["Forward"] = new string[10] { "前进", "Forward", "進む", "前進", "앞으로", "Adelante", "Vorwärts", "Suivant", "Avançar", "Вперёд" };
        T["ShowHidden"] = new string[10] { "显示隐藏项", "Hidden items", "隠し項目", "顯示隱藏項目", "숨긴 항목", "Elementos ocultos", "Ausgeblendete Elemente", "Éléments masqués", "Itens ocultos", "Скрытые элементы" };
        T["ViewSize"] = new string[10] { "视图大小", "View size", "表示サイズ", "檢視大小", "보기 크기", "Tamaño de vista", "Ansichtsgröße", "Taille d'affichage", "Tamanho da vista", "Размер вида" };
        T["Temp"] = new[] { "临时", "Temporary", "一時", "暫時", "임시", "Temporal", "Temporär", "Temporaire", "Temporário", "Временно" };
    }
}
