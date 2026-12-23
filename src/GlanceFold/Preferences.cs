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
image|图片无法预览|Preview unavailable|プレビュー不可|無法預覽|미리 보기 불가|Sin vista previa|Vorschau nicht verfügbar|Aperçu indisponible|Prévia indisponível|Нет предпросмотра".Split('\n'))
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

    internal static Preferences Edit(IWin32Window owner,Preferences p)
    {
        using var f=SettingsForm(p,StartupOption.Current(),out var result);
        return f.ShowDialog(owner)==DialogResult.OK ? result() : null;
    }

    internal static Form SettingsForm(Preferences p,StartupOption startup,out Func<Preferences> result)
    {
        bool note=startup.OtherCopy || startup.Error!=null;
        var f=Box(W.Get("settings"),note?423:391);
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
        var login=Check("startup",startup.Enabled,290);
        login.Name="Startup";login.Enabled=startup.Error==null;
        if(note)
        {
            var text=startup.Error==null?W.Get("startupOther"):W.Get("startupFail");
            var label=Place(f,new Label{Text=text,ForeColor=UI.Accent,AutoEllipsis=true},322);
            if(startup.Error!=null)label.AccessibleDescription=startup.Error;
        }
        f.FormClosing+=(_,e)=>{
            if(f.DialogResult!=DialogResult.OK || !login.Enabled)return;
            string error=startup.Apply(login.Checked);
            if(error==null)return;
            e.Cancel=true;
            MessageBox.Show(f,W.Get("startupFail")+Environment.NewLine+error,f.Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);
            login.Checked=startup.Enabled;
        };
        result=()=>new Preferences {Quick=b.Checked,Guard=guard.Checked,Seconds=seconds.SelectedIndex+1,Feedback=info.Checked,
            Confirm=confirm.Checked,Preview=preview.Checked,CacheMB=sizes[cache.SelectedIndex]};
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
