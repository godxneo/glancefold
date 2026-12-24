using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Windows.Forms;
using System.Drawing;

namespace GlanceFold;

internal sealed class Preferences
{
    internal bool Quick, Guard=true, Feedback=true, Confirm=true, Preview=true;
    internal int Seconds=3, CacheMB;
    internal string Encode()=>string.Join(",",Quick,Guard,Feedback,Confirm,Preview,Seconds,CacheMB);
    internal static Preferences Parse(string value)
    {
        var p=value?.Split(',');
        if (p==null || p.Length!=7 || !p.Take(5).All(v=>bool.TryParse(v,out _))
            || !int.TryParse(p[5],out int seconds) || seconds<1 || seconds>10
            || !int.TryParse(p[6],out int mb) || !new[]{0,64,128,256,512}.Contains(mb)) return new Preferences();
        return new Preferences{Quick=bool.Parse(p[0]),Guard=bool.Parse(p[1]),Feedback=bool.Parse(p[2]),
            Confirm=bool.Parse(p[3]),Preview=bool.Parse(p[4]),Seconds=seconds,CacheMB=mb};
    }
}

internal static class W
{
    static readonly Dictionary<string,string[]> texts = new();
    static W()
    {
        foreach(var row in @"copy|复制|Copy|コピー|複製|복사|Copiar|Kopieren|Copier|Copiar|Копировать
cut|剪切|Cut|切り取り|剪下|잘라내기|Cortar|Ausschneiden|Couper|Recortar|Вырезать
paste|粘贴|Paste|貼り付け|貼上|붙여넣기|Pegar|Einfügen|Coller|Colar|Вставить
into|粘贴到此文件夹|Paste into folder|ここに貼り付け|貼到此資料夾|폴더에 붙여넣기|Pegar aquí|Hier einfügen|Coller ici|Colar aqui|Вставить сюда
move|移动|Move|移動|移動|이동|Mover|Verschieben|Déplacer|Mover|Переместить
delete|移到回收站|Recycle|ごみ箱に移動|移至資源回收筒|휴지통으로|Papelera|Papierkorb|Corbeille|Lixeira|В корзину
rename|重命名|Rename|名前の変更|重新命名|이름 바꾸기|Renombrar|Umbenennen|Renommer|Renomear|Переименовать
new|新建文件夹|New folder|新規フォルダー|新增資料夾|새 폴더|Nueva carpeta|Neuer Ordner|Nouveau dossier|Nova pasta|Новая папка
select|全选|Select all|すべて選択|全選|모두 선택|Seleccionar todo|Alle auswählen|Tout sélectionner|Selecionar tudo|Выделить всё
props|属性|Properties|プロパティ|內容|속성|Propiedades|Eigenschaften|Propriétés|Propriedades|Свойства
picked|已选 {0} 项|{0} selected|{0} 件選択|已選 {0} 項|{0}개 선택|{0} seleccionados|{0} ausgewählt|{0} sélectionnés|{0} selecionados|Выбрано {0}
settings|设置|Settings|設定|設定|설정|Ajustes|Einstellungen|Paramètres|Configurações|Настройки
classic|单击选中，双击打开|Click to select, double-click to open|ダブルクリックで開く|按一下選取，按兩下開啟|두 번 클릭하여 열기|Doble clic para abrir|Mit Doppelklick öffnen|Ouvrir par double-clic|Abrir com clique duplo|Открывать двойным щелчком
quick|单击直接打开|Single-click to open|ワンクリックで開く|按一下開啟|한 번 클릭하여 열기|Un clic para abrir|Mit einem Klick öffnen|Ouvrir en un clic|Abrir com um clique|Открывать одним щелчком
guard|防止重复打开同一文件（秒）|Prevent repeat opens (s)|連続起動を防止（秒）|防止重複開啟（秒）|중복 열기 방지 (초)|Evitar aperturas repetidas (s)|Mehrfachöffnung verhindern (s)|Éviter les ouvertures répétées (s)|Evitar abertura repetida (s)|Защита от повтора (с)
feedback|显示打开状态|Show launch status|起動状態を表示|顯示開啟狀態|열기 상태 표시|Mostrar estado de apertura|Öffnungsstatus anzeigen|Afficher l’état d’ouverture|Mostrar estado de abertura|Показывать статус запуска
confirm|移到回收站前询问|Ask before recycling|削除前に確認|移至資源回收筒前詢問|삭제 전 확인|Confirmar antes de reciclar|Löschen bestätigen|Confirmer la suppression|Confirmar antes de excluir|Подтверждать удаление
preview|空格键预览图片|Image preview with Space|スペースでプレビュー|空白鍵預覽圖片|스페이스바로 미리 보기|Vista previa con Espacio|Vorschau mit Leertaste|Aperçu avec Espace|Prévia com Espaço|Просмотр пробелом
bookmarks|常用书签|Bookmarks|ブックマーク|常用書籤|즐겨찾기|Marcadores|Lesezeichen|Favoris|Favoritos|Закладки
bookmarkAdd|收藏当前目录|Bookmark folder|フォルダーを追加|加入書籤|폴더 즐겨찾기 추가|Añadir marcador|Ordner merken|Ajouter aux favoris|Adicionar favorito|Добавить в закладки
bookmarkRemove|移除书签|Remove bookmark|削除|移除書籤|즐겨찾기 삭제|Quitar marcador|Lesezeichen entfernen|Retirer des favoris|Remover favorito|Удалить закладку
cards|卡片|Cards|カード|卡片|카드|Tarjetas|Karten|Cartes|Cartões|Карточки
details|详细列表|Details|詳細|詳細清單|자세히|Detalles|Details|Détails|Detalhes|Таблица
colName|名称|Name|名前|名稱|이름|Nombre|Name|Nom|Nome|Имя
colSize|大小|Size|サイズ|大小|크기|Tamaño|Größe|Taille|Tamanho|Размер
colTime|修改时间|Modified|更新日時|修改時間|수정일|Modificado|Geändert|Modifié le|Modificado|Изменено
colType|类型|Type|種類|類型|유형|Tipo|Typ|Type|Tipo|Тип
startup|开机自动启动（登录 Windows 时）|Start when I sign in to Windows|Windows サインイン時に起動|登入 Windows 時自動啟動|Windows 로그인 시 자동 시작|Iniciar al entrar en Windows|Bei Windows-Anmeldung starten|Démarrer à la connexion Windows|Iniciar ao entrar no Windows|Запуск при входе в Windows
startupConflict|启动项已被占用或发生变化，请重新检查。|Startup entry in use or changed. Check again.|スタートアップ項目を再確認してください。|啟動項目已被佔用或變更，請重新檢查。|시작 항목을 다시 확인하세요.|Revise la entrada de inicio.|Autostarteintrag erneut prüfen.|Vérifiez l’entrée de démarrage.|Verifique o item de inicialização.|Проверьте запись автозапуска.
startupLong|路径过长，请把程序移到更短的路径。|Path too long. Move the app to a shorter path.|短いパスに移動してください。|路徑過長，請縮短程式路徑。|더 짧은 경로로 이동하세요.|Mueva la app a una ruta más corta.|Bitte einen kürzeren Pfad verwenden.|Utilisez un chemin plus court.|Use um caminho mais curto.|Укажите более короткий путь.
startupOther|勾选将替换其他位置的启动项|Check to replace the other copy at startup|選択すると別の起動先を置換|勾選將取代其他位置的啟動項|선택하면 다른 시작 경로를 대체합니다|Marque para cambiar la copia de inicio|Auswahl ersetzt die andere Startkopie|Cocher pour remplacer l’autre copie au démarrage|Marque para mudar a cópia inicial|Флажок заменит другую копию в автозапуске
startupFail|无法设置自动启动|Cannot set startup|自動起動を設定できません|無法設定自動啟動|자동 시작 설정 실패|No se pudo configurar el inicio|Autostart nicht verfügbar|Démarrage automatique indisponible|Falha ao configurar o início|Ошибка настройки автозапуска
cache|缩略图缓存|Thumbnail cache|サムネイルキャッシュ|縮圖快取|미리 보기 캐시|Caché de miniaturas|Vorschaubild-Cache|Cache des miniatures|Cache de miniaturas|Кэш миниатюр
auto|自动|Auto|自動|自動|자동|Auto|Auto|Auto|Auto|Авто
save|确定|OK|決定|確定|확인|Aceptar|OK|OK|OK|ОК
opening|正在打开…|Opening…|開いています…|正在開啟…|여는 중…|Abriendo…|Öffnen…|Ouverture…|Abrindo…|Открытие…
sent|已请求打开，请稍候|Open requested. Please wait.|起動を要求しました|已要求開啟，請稍候|열기 요청됨|Apertura solicitada|Öffnen angefordert|Ouverture demandée|Abertura solicitada|Запуск запрошен
target|选择目标文件夹|Choose destination|保存先を選択|選擇目的地|대상 선택|Elegir destino|Ziel wählen|Choisir la destination|Escolher destino|Выберите папку
both|自动重命名，保留两者|Keep both|両方を保持|保留兩者|둘 다 유지|Conservar ambos|Beide behalten|Garder les deux|Manter ambos|Сохранить оба
skip|跳过重名项|Skip duplicates|重複をスキップ|略過同名項|중복 건너뛰기|Omitir duplicados|Doppelte überspringen|Ignorer les doublons|Ignorar duplicados|Пропустить дубликаты
ask|交给 Windows 询问是否替换|Ask Windows about replacing|Windows で置換を確認|由 Windows 確認取代|Windows에서 교체 확인|Confirmar reemplazo en Windows|Ersetzen über Windows bestätigen|Confirmer avec Windows|Confirmar no Windows|Замена через Windows
exists|目标已存在同名项|Name conflict|同名の項目|同名項目|이름 충돌|Nombre duplicado|Namenskonflikt|Nom existant|Nome em uso|Конфликт имён
invalid|名称或路径无效|Invalid name or path|名前またはパスが無効です|名稱或路徑無效|잘못된 이름 또는 경로|Nombre o ruta no válidos|Name oder Pfad ungültig|Nom ou chemin invalide|Nome ou caminho inválido|Недопустимое имя или путь
inside|不能把文件夹放入自身或其子目录|Cannot transfer a folder into itself|自身へ移動できません|無法放入自身|자체로 이동 불가|No se puede mover a sí misma|Ziel liegt im Quellordner|Destination dans le dossier source|Destino dentro da origem|Папка находится внутри источника
unsafe|无法确认可回收，已停止操作。|Recycle Bin unavailable. Stopped.|ごみ箱を利用できません|無法使用資源回收筒，已停止|휴지통 사용 불가|Papelera no disponible|Papierkorb nicht verfügbar|Corbeille indisponible|Lixeira indisponível|Корзина недоступна
finished|操作完成|Done|完了|已完成|완료|Hecho|Fertig|Terminé|Concluído|Готово
partial|已取消或部分项目未处理，请检查文件。|Cancelled or incomplete. Check files.|キャンセルまたは未完了|已取消或未完成|취소 또는 미완료|Cancelado o incompleto|Abgebrochen oder unvollständig|Annulé ou incomplet|Cancelado ou incompleto|Отменено или не завершено
empty|请先复制或剪切文件|Copy or cut files first|ファイルをコピーしてください|請先複製檔案|먼저 파일 복사|Copie archivos primero|Zuerst Dateien kopieren|Copiez des fichiers|Copie arquivos primeiro|Сначала скопируйте файлы
busy|正在处理，请稍候…|Working…|処理中…|處理中…|처리 중…|Procesando…|In Arbeit…|Traitement…|Processando…|Обработка…
many|确定打开所选的 {0} 个文件？|Open {0} files?|{0} 件を開きますか？|開啟 {0} 個檔案？|{0}개 열기?|¿Abrir {0} archivos?|{0} Dateien öffnen?|Ouvrir {0} fichiers ?|Abrir {0} arquivos?|Открыть файлов: {0}?
one|请只选一个文件夹进入|Choose one folder to enter|フォルダーを1つ選択|選擇一個資料夾|폴더 하나 선택|Elija una carpeta|Einen Ordner auswählen|Sélectionnez un dossier|Escolha uma pasta|Выберите одну папку
barStyle|书签栏|Bookmark bar|ブックマークバー|書籤列|즐겨찾기 모음|Barra de marcadores|Lesezeichenleiste|Barre de favoris|Barra de favoritos|Панель закладок
barOnly|仅显示书签|Bookmarks only|ブックマークのみ|僅顯示書籤|즐겨찾기만|Solo marcadores|Nur Lesezeichen|Favoris seuls|Somente favoritos|Только закладки
barFramed|带框标题|Framed title|枠付きタイトル|帶框標題|테두리 제목|Título con marco|Titel mit Rahmen|Titre encadré|Título com moldura|Заголовок с рамкой
barHidden|隐藏书签栏|Hide bookmark bar|バーを隠す|隱藏書籤列|모음 숨기기|Ocultar barra|Leiste ausblenden|Masquer la barre|Ocultar barra|Скрыть панель
compact|详细列表紧凑行距|Compact detail rows|詳細をコンパクトに|詳細清單緊湊列距|자세히 간격 좁게|Filas compactas|Kompakte Zeilen|Lignes compactes|Linhas compactas|Компактные строки
color|标签颜色|Tab colour|タブの色|標籤顏色|탭 색상|Color de pestaña|Tabfarbe|Couleur d’onglet|Cor da guia|Цвет вкладки
colorCustom|自定义颜色…|Custom colour…|カスタム色…|自訂顏色…|사용자 지정 색상…|Color personalizado…|Eigene Farbe…|Couleur personnalisée…|Cor personalizada…|Свой цвет…
colorReset|恢复默认颜色|Default colour|既定の色に戻す|恢復預設顏色|기본 색상|Color predeterminado|Standardfarbe|Couleur par défaut|Cor padrão|Цвет по умолчанию
colAuto|恢复自动列宽|Automatic column widths|列幅を自動に戻す|恢復自動欄寬|열 너비 자동|Anchos automáticos|Spaltenbreiten automatisch|Largeurs automatiques|Larguras automáticas|Автоматическая ширина
image|图片无法预览|Preview unavailable|プレビュー不可|無法預覽|미리 보기 불가|Sin vista previa|Vorschau nicht verfügbar|Aperçu indisponible|Prévia indisponível|Нет предпросмотра
filterAll|全部|All|すべて|全部|전체|Todo|Alle|Tout|Tudo|Все
filterFolders|文件夹|Folders|フォルダ|資料夾|폴더|Carpetas|Ordner|Dossiers|Pastas|Папки
filterImages|图片|Images|画像|圖片|이미지|Imágenes|Bilder|Images|Imagens|Фото
filterVideo|视频|Video|動画|影片|동영상|Vídeos|Videos|Vidéos|Vídeos|Видео
filterMusic|音乐|Music|音楽|音樂|음악|Música|Musik|Musique|Música|Музыка
filterDocs|文档|Documents|ドキュメント|文件|문서|Documentos|Dokumente|Documents|Documentos|Документы
restore|启动时恢复上次的标签|Restore tabs on startup|前回のタブを復元|啟動時還原上次標籤|시작 시 탭 복원|Restaurar pestañas al iniciar|Tabs beim Start wiederherstellen|Restaurer les onglets au démarrage|Restaurar guias ao iniciar|Восстанавливать вкладки при запуске
slow|加载较慢（网络盘或大文件夹），按 Esc 取消|Slow loading (network or large folder). Esc cancels|読み込みが遅いです。Esc で中止|載入較慢，按 Esc 取消|느린 로딩, Esc로 취소|Carga lenta. Esc cancela|Langsames Laden. Esc bricht ab|Chargement lent. Échap annule|Carregamento lento. Esc cancela|Медленная загрузка. Esc — отмена
bg|背景颜色|Background|背景色|背景顏色|배경색|Fondo|Hintergrund|Arrière-plan|Fundo|Фон
bgDefault|默认|Default|既定|預設|기본|Predeterminado|Standard|Par défaut|Padrão|По умолчанию
bgCustom|自定义…|Custom…|カスタム…|自訂…|사용자 지정…|Personalizado…|Eigene…|Personnalisé…|Personalizado…|Свой…
bgWarm|暖米|Warm cream|暖色クリーム|暖米|웜 크림|Crema cálido|Warmcreme|Crème chaude|Creme quente|Тёплый крем
bgMint|薄荷|Mint|ミント|薄荷|민트|Menta|Mint|Menthe|Menta|Мята
bgSky|浅蓝|Light blue|ライトブルー|淺藍|연한 파랑|Azul claro|Hellblau|Bleu clair|Azul claro|Голубой
bgPink|浅粉|Light pink|ライトピンク|淺粉|연한 분홍|Rosa claro|Hellrosa|Rose clair|Rosa claro|Розовый
bgGray|浅灰|Light gray|ライトグレー|淺灰|연한 회색|Gris claro|Hellgrau|Gris clair|Cinza claro|Серый
closeAction|关闭窗口时|When closing the window|ウィンドウを閉じるとき|關閉視窗時|창을 닫을 때|Al cerrar la ventana|Beim Schließen|À la fermeture|Ao fechar a janela|При закрытии окна
closeExit|退出程序|Exit the app|アプリを終了|結束程式|앱 종료|Salir|Beenden|Quitter|Encerrar|Выйти
closeTray|最小化到托盘|Minimise to tray|トレイに最小化|最小化到系統匣|트레이로 최소화|Minimizar a la bandeja|In die Taskleiste minimieren|Réduire dans la barre d’état|Minimizar para a bandeja|Свернуть в трей
trayOpen|打开 GlanceFold|Open GlanceFold|GlanceFold を開く|開啟 GlanceFold|GlanceFold 열기|Abrir GlanceFold|GlanceFold öffnen|Ouvrir GlanceFold|Abrir o GlanceFold|Открыть GlanceFold
trayHint|已最小化到托盘，点托盘图标可重新打开。|Minimised to the tray. Click the tray icon to reopen.|トレイに最小化しました。アイコンで再表示できます。|已最小化到系統匣，點圖示可重新開啟。|트레이로 최소화했습니다. 아이콘을 클릭해 다시 여세요.|Minimizado a la bandeja. Haga clic en el icono para abrir.|In die Taskleiste minimiert. Zum Öffnen auf das Symbol klicken.|Réduit dans la barre d’état. Cliquez sur l’icône pour rouvrir.|Minimizado para a bandeja. Clique no ícone para reabrir.|Свёрнуто в трей. Щёлкните значок, чтобы открыть.
hotkey|全局快捷键（显示/隐藏）|Global hotkey (show/hide)|グローバルキー（表示/非表示）|全域快速鍵（顯示/隱藏）|전역 단축키 (표시/숨기기)|Atajo global (mostrar/ocultar)|Globaler Hotkey (anzeigen/verstecken)|Raccourci global (afficher/masquer)|Atalho global (mostrar/ocultar)|Глобальная клавиша (показать/скрыть)
hotkeyPress|请按快捷键…（Esc 取消）|Press a key… (Esc cancels)|キーを押してください…（Esc で取消）|請按快速鍵…（Esc 取消）|키를 누르세요… (Esc 취소)|Pulse una tecla… (Esc cancela)|Taste drücken… (Esc bricht ab)|Appuyez sur une touche… (Échap annule)|Pressione uma tecla… (Esc cancela)|Нажмите клавишу… (Esc — отмена)
hotkeyOff|禁用|Disable|無効|停用|사용 안 함|Desactivar|Deaktivieren|Désactiver|Desativar|Отключить
hotkeySet|设置…|Set…|設定…|設定…|설정…|Asignar…|Festlegen…|Définir…|Definir…|Задать…
hotkeyConflict|快捷键 {0} 已被其他程序占用，请换一个。|Hotkey {0} is already used by another app. Choose another.|キー {0} は他のアプリが使用中です。別のキーを選んでください。|快速鍵 {0} 已被其他程式佔用，請換一個。|단축키 {0}은(는) 다른 앱이 사용 중입니다. 다른 키를 선택하세요.|El atajo {0} ya lo usa otra app. Elija otro.|Hotkey {0} wird von einer anderen App verwendet. Bitte anderen wählen.|Le raccourci {0} est déjà utilisé par une autre app. Choisissez-en un autre.|O atalho {0} já é usado por outro app. Escolha outro.|Клавиша {0} уже занята другим приложением. Выберите другую.
hotkeyInvalid|这个组合不能用作全局快捷键，请用功能键或带 Ctrl/Alt/Win 的组合。|That combination cannot be a global hotkey. Use a function key or Ctrl/Alt/Win combo.|その組み合わせは使えません。ファンクションキーか Ctrl/Alt/Win 併用を。|此組合不能用作全域快速鍵，請用功能鍵或 Ctrl/Alt/Win 組合。|이 조합은 전역 단축키로 쓸 수 없습니다. 기능 키나 Ctrl/Alt/Win 조합을 쓰세요.|Esa combinación no sirve. Use una tecla de función o Ctrl/Alt/Win.|Diese Kombination geht nicht. Funktionstaste oder Ctrl/Alt/Win verwenden.|Cette combinaison ne convient pas. Touche de fonction ou Ctrl/Alt/Win.|Essa combinação não serve. Use tecla de função ou Ctrl/Alt/Win.|Эта комбинация не подходит. Используйте функциональную клавишу или Ctrl/Alt/Win.
recent|最近|Recent|最近|最近|최근|Recientes|Zuletzt|Récents|Recentes|Недавние
recentClear|清空最近记录|Clear recent|最近を消去|清除最近記錄|최근 기록 지우기|Borrar recientes|Zuletzt löschen|Effacer les récents|Limpar recentes|Очистить недавние
aliasSet|设置标签别名…|Set tab alias…|タブの別名を設定…|設定標籤別名…|탭 별칭 설정…|Alias de pestaña…|Tab-Alias setzen…|Alias d’onglet…|Alias da guia…|Задать псевдоним вкладки…
aliasClear|清除标签别名|Clear tab alias|別名を消去|清除標籤別名|별칭 지우기|Quitar alias|Alias löschen|Effacer l’alias|Limpar alias|Убрать псевдоним
cancelled|已取消加载，显示已读到的部分|Loading cancelled; showing what was read|中止しました。読み込み済みを表示|已取消載入，顯示已讀部分|로딩 취소됨, 읽은 부분 표시|Carga cancelada; se muestra lo leído|Laden abgebrochen; Gelesenes wird gezeigt|Chargement annulé; affichage partiel|Carregamento cancelado; exibição parcial|Загрузка отменена; показано прочитанное".Split('\n'))
        {
            var parts=row.TrimEnd().Split('|');
            texts.Add(parts[0],parts.Skip(1).ToArray());
        }
    }
    internal static string Get(string key)=>texts[key][L10n.Index];
    internal static bool Complete=>texts.Values.All(v=>v.Length==10);
}

internal static class Dialogs
{
    static Form Box(string title,int height)
    {
        var window=new Form {Text=title,ShowInTaskbar=false,StartPosition=FormStartPosition.CenterParent,
            MaximizeBox=false,MinimizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog,AutoScaleMode=AutoScaleMode.None,
            ClientSize=new Size(UI.Px(456),UI.Px(height)),BackColor=Color.White,ForeColor=UI.Ink,
            Font=SystemFonts.MessageBoxFont};
        typeof(Control).GetProperty("DoubleBuffered",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
            ?.SetValue(window,true);
        var ok=UI.Button(W.Get("save"),92);
        var cancel=UI.Button(L10n.S("Cancel"),92);
        ok.DialogResult=DialogResult.OK;
        cancel.DialogResult=DialogResult.Cancel;
        window.AcceptButton=ok;window.CancelButton=cancel;
        var panel=new FlowLayoutPanel {Dock=DockStyle.Bottom,Height=UI.Px(54),
            FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(UI.Px(10),UI.Px(4),UI.Px(10),0),BackColor=UI.Background};
        panel.Controls.Add(cancel);panel.Controls.Add(ok);
        window.Controls.Add(panel);
        return window;
    }

    static T Place<T>(Form window,T c,int y,int width=420,int x=18) where T:Control
    {
        c.SetBounds(UI.Px(x),UI.Px(y),UI.Px(width),UI.Px(30));
        window.Controls.Add(c);return c;
    }

    // bgPreview (optional) receives a background ARGB to show on the main
    // window immediately; it must not persist anything. Cancelling the
    // dialog replays the original colour through it, OK leaves the last
    // previewed colour for the caller to persist via nextUi.
    internal static Preferences Edit(IWin32Window owner,Preferences p,UiPrefs ui,out UiPrefs nextUi,
        Action<int> bgPreview=null,Func<int,bool> tryHotkey=null)
    {
        using var f=SettingsForm(p,StartupOption.Current(),out var result,ui,out var uiResult,bgPreview,tryHotkey);
        bool ok=f.ShowDialog(owner)==DialogResult.OK;
        nextUi=ok?uiResult():null;
        return ok ? result() : null;
    }

    internal static Form SettingsForm(Preferences p,StartupOption startup,out Func<Preferences> result)=>
        SettingsForm(p,startup,out result,null,out _);
    internal static Form SettingsForm(Preferences p,StartupOption startup,out Func<Preferences> result,
        UiPrefs ui,out Func<UiPrefs> uiResult,Action<int> bgPreview=null,Func<int,bool> tryHotkey=null)
    {
        ui??=new UiPrefs();
        bool note=startup.OtherCopy || startup.Error!=null;
        var f=Box(W.Get("settings"),(note?459:427)+184);
        var a=Place(f,new RadioButton{Text=W.Get("classic"),Checked=!p.Quick},12);
        var b=Place(f,new RadioButton{Text=W.Get("quick"),Checked=p.Quick},46);
        CheckBox Check(string key,bool on,int y,int width=420)=>Place(f,new CheckBox{Text=W.Get(key),Checked=on},y,width);
        var guard=Check("guard",p.Guard,90,320);
        var seconds=Place(f,new BarCombo{Enabled=p.Guard,ItemHeight=UI.Px(27)-4,AccessibleName=W.Get("guard")},91,82,356);
        seconds.Items.AddRange(Enumerable.Range(1,10).Select(n=>n.ToString()).ToArray());
        seconds.SelectedIndex=p.Seconds-1;
        guard.CheckedChanged+=(_,_)=>seconds.Enabled=guard.Checked;
        var info=Check("feedback",p.Feedback,126);
        var confirm=Check("confirm",p.Confirm,162);
        var preview=Check("preview",p.Preview,198);
        Place(f,new Label{Text=W.Get("cache"),TextAlign=ContentAlignment.MiddleLeft},244,210);
        var cache=Place(f,new BarCombo{ItemHeight=UI.Px(27)-4,AccessibleName=W.Get("cache")},245,188,246);
        var sizes=new[]{0,64,128,256,512};
        cache.Items.AddRange(sizes.Select(m=>m==0?W.Get("auto"):m+" MB").ToArray());
        cache.SelectedIndex=Array.IndexOf(sizes,p.CacheMB);
        Place(f,new Label{Text=W.Get("barStyle"),TextAlign=ContentAlignment.MiddleLeft},282,210);
        var bar=Place(f,new BarCombo{ItemHeight=UI.Px(27)-4,AccessibleName=W.Get("barStyle")},283,188,246);
        bar.Items.AddRange(new[]{W.Get("barOnly"),W.Get("barFramed"),W.Get("barHidden")});
        bar.SelectedIndex=ui.BookmarkBar;
        var compact=Check("compact",ui.Compact,320);
        var restore=Check("restore",ui.RestoreSession,356);
        Place(f,new Label{Text=W.Get("bg"),TextAlign=ContentAlignment.MiddleLeft},392,210);
        var bg=Place(f,new SwatchCombo{ItemHeight=UI.Px(27)-4,AccessibleName=W.Get("bg")},393,188,246);
        int bgArgb=ui.BgArgb, originalBg=ui.BgArgb;
        void RefreshBgItems(){
            bg.Items.Clear();
            string[] names={W.Get("bgDefault"),W.Get("bgWarm"),W.Get("bgMint"),W.Get("bgSky"),W.Get("bgPink"),W.Get("bgGray")};
            for(int i=0;i<6;i++)bg.Items.Add(new SwatchItem(names[i],Color.FromArgb(UiPrefs.BgPresets[i])));
            string custom=bgArgb!=0&&Array.IndexOf(UiPrefs.BgPresets,bgArgb)<0
                ?W.Get("bgCustom")+" #"+(bgArgb&0xFFFFFF).ToString("X6"):W.Get("bgCustom");
            bg.Items.Add(new SwatchItem(custom,bgArgb==0?Color.White:Color.FromArgb(bgArgb)));
        }
        RefreshBgItems();
        bg.DropDownWidth=Math.Max(bg.Width,UI.Px(248));
        int preset=Array.IndexOf(UiPrefs.BgPresets,bgArgb);
        bg.SelectedIndex=bgArgb==0?0:preset>=0?preset:6;
        bool bgBusy=false;
        // Live preview: browsing presets (mouse or keyboard) previews at
        // once. The custom entry previews only after the system picker is
        // confirmed (ColorDialog raises no live-change event); cancelling
        // the picker leaves bgArgb and the preview on the previous colour.
        bg.SelectedIndexChanged+=(_,_)=>{
            if(bgBusy||bg.SelectedIndex<0||bg.SelectedIndex>=6)return;
            bgArgb=bg.SelectedIndex==0?0:UiPrefs.BgPresets[bg.SelectedIndex];
            bgPreview?.Invoke(bgArgb);
        };
        bg.DropDownClosed+=(_,_)=>{
            // Esc reverts the displayed selection without a commit; resync
            // the preview (and pending value) with what is now displayed.
            if(bgBusy||bg.SelectedIndex<0||bg.SelectedIndex>=6)return;
            bgArgb=bg.SelectedIndex==0?0:UiPrefs.BgPresets[bg.SelectedIndex];
            bgPreview?.Invoke(bgArgb);
        };
        bg.SelectionChangeCommitted+=(_,_)=>{
            if(bgBusy)return;
            if(bg.SelectedIndex==0)bgArgb=0;
            else if(bg.SelectedIndex<6)bgArgb=UiPrefs.BgPresets[bg.SelectedIndex];
            else {using var d=new ColorDialog{FullOpen=true,Color=bgArgb==0?Color.White:Color.FromArgb(bgArgb)};
                if(d.ShowDialog(f)==DialogResult.OK)bgArgb=UiPrefs.Opaque(d.Color).ToArgb();
                bgBusy=true;RefreshBgItems();
                int match=Array.IndexOf(UiPrefs.BgPresets,bgArgb);
                bg.SelectedIndex=bgArgb==0?0:match>=0?match:6;
                bgBusy=false;bg.Invalidate();}
            bgPreview?.Invoke(bgArgb);
        };
        Place(f,new Label{Text=W.Get("closeAction"),TextAlign=ContentAlignment.MiddleLeft},428,210);
        var closeAction=Place(f,new BarCombo{ItemHeight=UI.Px(27)-4,AccessibleName=W.Get("closeAction")},429,188,246);
        closeAction.Name="CloseAction";
        closeAction.Items.AddRange(new[]{W.Get("closeExit"),W.Get("closeTray")});
        closeAction.SelectedIndex=ui.CloseToTray?1:0;
        Place(f,new Label{Text=W.Get("hotkey"),TextAlign=ContentAlignment.MiddleLeft},464,210);
        int hotkey=ui.Hotkey, originalHotkey=ui.Hotkey;
        var hotkeyButton=Place(f,new Button{UseMnemonic=false,AccessibleName=W.Get("hotkey")},465,116,246);
        hotkeyButton.Name="Hotkey";
        var hotkeyOff=Place(f,new Button{Text=W.Get("hotkeyOff"),UseMnemonic=false},465,64,370);
        hotkeyOff.Name="HotkeyOff";
        // Capture button shows the current key, or "Set…" when unset --
        // never "Disable", which is the separate clear button beside it
        // (two identical 禁用 buttons confused users). Clear is greyed
        // out while there is nothing to clear.
        void ShowHotkey(){hotkeyButton.Text=hotkey==0?W.Get("hotkeySet"):HotkeyName.Format(hotkey);
            hotkeyOff.Enabled=hotkey!=0;}
        ShowHotkey();
        bool capturing=false;
        bool ApplyHotkey(int candidate)
        {
            if(candidate==hotkey)return true;
            if(!HotkeyName.Valid(candidate))
            {MessageBox.Show(f,W.Get("hotkeyInvalid"),f.Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);return false;}
            // Live conflict test against other apps (callback registers
            // for real; Cancel replays the original, like bg preview).
            if(tryHotkey!=null && !tryHotkey(candidate))
            {MessageBox.Show(f,string.Format(W.Get("hotkeyConflict"),HotkeyName.Format(candidate)),
                f.Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);return false;}
            hotkey=candidate;ShowHotkey();return true;
        }
        hotkeyButton.Click+=(_,_)=>{capturing=true;hotkeyButton.Text=W.Get("hotkeyPress");hotkeyButton.Focus();};
        hotkeyButton.KeyDown+=(_,e)=>{
            if(!capturing)return;
            e.SuppressKeyPress=true;e.Handled=true;
            var key=e.KeyCode;
            if(key==Keys.Escape){capturing=false;ShowHotkey();return;}
            if(key==Keys.ControlKey||key==Keys.Menu||key==Keys.ShiftKey
                ||key==Keys.LWin||key==Keys.RWin)return; // wait for main key
            int mods=(e.Alt?1:0)|(e.Control?2:0)|(e.Shift?4:0)
                |((Control.ModifierKeys&Keys.LWin)!=0||(Control.ModifierKeys&Keys.RWin)!=0?8:0);
            capturing=false;
            if(!ApplyHotkey(HotkeyName.Pack(mods,(int)key)))ShowHotkey();
        };
        hotkeyButton.Leave+=(_,_)=>{if(capturing){capturing=false;ShowHotkey();}};
        hotkeyOff.Click+=(_,_)=>ApplyHotkey(0);
        var login=Check("startup",startup.Enabled,500);
        login.Name="Startup";login.Enabled=startup.Error==null;
        if(note)
        {
            var text=startup.Error==null?W.Get("startupOther"):W.Get("startupFail");
            var label=Place(f,new Label{Text=text,ForeColor=UI.Accent,AutoEllipsis=true},532);
            if(startup.Error!=null)label.AccessibleDescription=startup.Error;
        }
        f.FormClosing+=(_,e)=>{
            // Cancel/X restores the original background preview. An OK that
            // is blocked below (startup error) keeps the preview, because
            // the dialog stays open and may still be confirmed or cancelled.
            if(f.DialogResult!=DialogResult.OK){bgPreview?.Invoke(originalBg);tryHotkey?.Invoke(originalHotkey);return;}
            if(!login.Enabled)return;
            string error=startup.Apply(login.Checked);
            if(error==null)return;
            e.Cancel=true;
            MessageBox.Show(f,W.Get("startupFail")+Environment.NewLine+error,f.Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);
            login.Checked=startup.Enabled;
        };
        result=()=>new Preferences {Quick=b.Checked,Guard=guard.Checked,Seconds=seconds.SelectedIndex+1,Feedback=info.Checked,
            Confirm=confirm.Checked,Preview=preview.Checked,CacheMB=sizes[cache.SelectedIndex]};
        uiResult=()=>{var next=new UiPrefs{BookmarkBar=bar.SelectedIndex,
            LastVisible=bar.SelectedIndex==2?ui.LastVisible:bar.SelectedIndex,Compact=compact.Checked,
            RestoreSession=restore.Checked,BgArgb=bgArgb,CloseToTray=closeAction.SelectedIndex==1,
            TrayHintShown=ui.TrayHintShown,Hotkey=hotkey};
            Array.Copy(ui.Cols,next.Cols,4);return next;};
        return f;
    }

    internal static string Name(IWin32Window owner,string current,bool file)
    {
        using var f=Box(W.Get(current==null?"new":"rename"),122);
        string label=current??W.Get("new");
        var input=Place(f,new TextBox{Text=label,MaxLength=255},20);
        f.Shown+=(_,_)=>{input.Focus();input.Select(0,file&&label.LastIndexOf('.')>0?label.LastIndexOf('.'):label.Length);};
        return f.ShowDialog(owner)==DialogResult.OK ? input.Text : null;
    }
    internal static bool Choose(IWin32Window owner,FileJob job)
    {
        using var f=Box(W.Get("exists"),218);
        Place(f,new Label{Text=job.Destination,AutoEllipsis=true,UseMnemonic=false},12);
        Place(f,new RadioButton{Text=W.Get("both"),Checked=true},48);
        var skip=Place(f,new RadioButton{Text=W.Get("skip")},82);
        var ask=Place(f,new RadioButton{Text=W.Get("ask")},116);
        if(f.ShowDialog(owner)!=DialogResult.OK)return false;
        job.Policy=skip.Checked ? Collision.Skip : ask.Checked ? Collision.Ask : Collision.Both;
        return true;
    }
}

internal sealed class SwatchItem
{
    internal readonly string Name; internal readonly Color Color;
    internal SwatchItem(string name,Color color){Name=name;Color=color;}
    public override string ToString()=>Name;
}
internal sealed class SwatchCombo : BarCombo
{
    protected override void Face(Graphics g)
    {
        BarArt.Face(g,ClientRectangle,Color.White,Focused&&ShowFocusCues,Parent?.BackColor??Color.White);
        int arrow=UI.Px(26),x=UI.Px(8);
        if(SelectedItem is SwatchItem item)
        {
            int sw=UI.Px(16),y=(Height-sw)/2;
            using(var fill=new SolidBrush(item.Color))g.FillRectangle(fill,x,y,sw,sw);
            using(var edge=new Pen(Color.FromArgb(170,182,196)))g.DrawRectangle(edge,x,y,sw-1,sw-1);
            x+=sw+UI.Px(7);
        }
        BarArt.Text(g,Text,Font,new Rectangle(x,0,Math.Max(1,Width-x-arrow),Height),UI.Ink);
        BarArt.Glyph(g,"down",new Rectangle(Width-arrow,0,arrow,Height),UI.Muted);
    }
    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        e.DrawBackground();
        if(e.Index<0||e.Index>=Items.Count||Items[e.Index] is not SwatchItem item)return;
        int sw=UI.Px(18),x=e.Bounds.X+UI.Px(6),y=e.Bounds.Y+(e.Bounds.Height-sw)/2;
        using(var fill=new SolidBrush(item.Color))e.Graphics.FillRectangle(fill,x,y,sw,sw);
        using(var edge=new Pen(Color.FromArgb(170,182,196)))e.Graphics.DrawRectangle(edge,x,y,sw-1,sw-1);
        BarArt.Text(e.Graphics,item.Name,Font,
            new Rectangle(x+sw+UI.Px(8),e.Bounds.Y,Math.Max(1,e.Bounds.Width-sw-UI.Px(20)),e.Bounds.Height),e.ForeColor);
        e.DrawFocusRectangle();
    }
}
