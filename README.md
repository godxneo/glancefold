# GlanceFold

**Your folders, at a glance — browse Windows folders as a visual card wall, with browser-style tabs.**

GlanceFold is a tiny, portable Windows app (a single ~416 KB executable, no
installer, no account, offline except manual update check) that turns any folder — even a whole drive —
into a wall of cover cards. Pick several folders and each one gets its own tab,
so your games, videos and project folders stay separate instead of mixed
together. Since v1.9.0 you can also manage files right in the card view.

> 中文说明见下方 · 日本語の説明は下にあります

| Game library | Movie poster wall |
| --- | --- |
| ![GlanceFold v1.15.2 game library](docs/promo-1.15.2/en/01-games.jpg) | ![GlanceFold v1.15.2 movie poster wall](docs/promo-1.15.2/en/02-movies.jpg) |

*GlanceFold v1.15.2 — poster wall for games and movies.*

## What's new in v1.15.2

Poster wall (portrait / square / wide, Ctrl+3), hover video preview with a
speaker toggle for sound and a thick draggable progress bar to seek, language
selection moved into Settings, five-page settings, custom / automatic folder
covers, richer batch rename, and settings export/import with backup. Fixes
poster-menu errors, seek landing on the wrong frame, speaker/progress overlap,
settings language sync, and tray restore losing the selection. Portable build
is unsigned; the Microsoft Store build is signed by Microsoft.

## What's new in v1.13.0

Closing now asks whether to minimize to the tray or exit (remember your
choice), light and dark themes each get 7 named colour schemes with custom
backgrounds, drag an image onto a folder card to set its cover, batch
rename with preview, drag/pin tabs, an Apply button in Settings, and a
manual check-for-updates button (network only when clicked). Dark-mode
contrast and flicker are fixed. Now also on the [Microsoft Store](https://apps.microsoft.com/detail/9NCB4H3CZT31) (signed by Microsoft, no SmartScreen prompt);
the portable build remains unsigned.

v1.13.0 关闭时弹窗选择最小化到托盘或退出（可记住）、浅色/深色各 7 套
命名配色可自定义、拖图片到卡片设封面、批量重命名预览、标签拖动/固定、
设置「应用」按钮、手动检查更新；修复深色对比度与闪烁。微软商店版已上架（[Microsoft Store](https://apps.microsoft.com/detail/9NCB4H3CZT31)，微软签名，安装不跳 SmartScreen）；
绿色版未签名，首次运行可能出现 SmartScreen 提示。

v1.11.0 added a bookmark bar with colours, type filter, session restore,
compact/draggable detail columns and background colour customization.

## What's new in v1.10.0

Bookmarks keep frequently used folders close at hand. Use the star or Ctrl+D to add or remove the current folder. Bookmarks persist across sessions and follow folder moves or renames made in the app.

Switch between cards and a detailed list with Ctrl+1 and Ctrl+2. The list shows thumbnails, names, sizes, modified times and types, with sortable columns and familiar selection and file-management actions.

1.10.0 新增常用书签和详细列表：用星标或 Ctrl+D 收藏当前目录，使用 Ctrl+1 / Ctrl+2 切换卡片与列表。列表支持缩略图、排序和文件管理。

![v1.10.0 cards and bookmarks](assets/glancefold/v1.10.0/cards.png)

![v1.10.0 file management](assets/glancefold/v1.10.0/files.png)

![v1.10.0 detailed list](assets/glancefold/v1.10.0/list.png)

## Browse local folders by cover

Switch between games, movies, albums and design projects. Double-click a folder to open it. Select a photo, press Space to preview it, then use the arrow keys to browse.

![GlanceFold switching collections and previewing photos](assets/glancefold/en/demo.gif)

| Game library | Movie wall |
| --- | --- |
| ![Game folder covers](assets/glancefold/en/games.webp) | ![Movie posters](assets/glancefold/en/cinema.webp) |
| **Photo albums** | **Design assets** |
| ![Travel photography](assets/glancefold/en/photos.webp) | ![Design projects](assets/glancefold/en/design.webp) |

*Captured from GlanceFold 1.9.0 with AI-generated sample artwork and photos.*

## Features

- **Cover cards** — each subfolder/file is a card with a cover image, name,
  type tag and size. Put a `cover.jpg` (or `poster.jpg` / `封面.jpg`) inside a
  folder to use it as the cover; otherwise the first image inside is used.
  Videos, PDFs and programs use the Windows shell thumbnail.
- **File management in the card view** — copy, cut, paste, rename, new folder,
  properties and move to Recycle Bin from the bottom action bar; right-click
  opens the native Windows shell menu ("Open with", shell extensions). Ctrl-click, Shift-range, drag-to-select on empty space and Ctrl+A,
  with selection count and total size. Drag between folders and tabs to
  organize (Ctrl = copy, confirm on drop); name conflicts can keep both, skip,
  or let Windows ask. Progress is shown and operations can be cancelled.
- **Fewer accidental opens** — click to select, double-click to open by
  default (single-click opening is available in Settings). A duplicate-launch
  guard sends only one launch request for a slow-starting file (3 s protection
  by default, adjustable 1–10 s or off).
- **Space-key preview** — select an image and press Space; arrow keys switch,
  wheel zooms, drag pans, double-click resets, Space/Esc closes.
- **Browser-style tabs** — one tab per folder at the bottom of the window, an
  "All" merged view only when you ask for it, `×` to close a tab, `＋` to add
  a folder.
- **Independent browsing per tab** — click a folder card to enter it inside
  the tab, with back / forward / up / refresh and a breadcrumb address bar
  (Ctrl+L to type a path). Each tab remembers its own location, search text
  and sort order, and your scroll position is kept across tab switches,
  folder navigation, window resize and zoom.
- **Five card sizes** — extra small to extra large, or Ctrl+mouse-wheel to
  zoom; the choice is remembered. Long filenames wrap with dynamic row
  height.
- **8 sort modes** — name A→Z / Z→A with natural ordering (1, 2, 3, 10),
  size, modified date, type, file count.
- **Fast even on whole drives** — cards appear immediately after a quick
  listing; folder sizes and covers fill in in the background, current-screen
  covers first. Hidden/system items are skipped unless you turn on
  "show hidden items". 318-character paths and high-DPI displays are handled.
- **Multilingual UI** — 10 languages （中文/繁體中文/English/日本語/한국어/
  Español/Deutsch/Français/Português/Русский）, follows your Windows language
  by default (English fallback), switchable in Settings.
- **Keyboard friendly** — Ctrl+F search, Ctrl+L address, F5 refresh,
  Alt+←/→ back/forward, Ctrl+Tab switch tabs, arrow keys + Enter to open,
  Ctrl+C/X/V/A, F2 rename, Delete to Recycle Bin.
- **Safe launching** — programs, scripts and shortcuts ask for confirmation
  before they run; tabs survive external drives being unplugged (F5 to retry
  after reconnecting), and inaccessible paths are shown as unavailable
  instead of silently vanishing.
- **Private by design** — offline by default (manual update check only), no telemetry, no account. The only
  files it writes are small settings files in `%AppData%\GlanceFold`
  (folders, language, card size, hidden-items toggle, preferences).

## Download

**Microsoft Store (recommended):** [Get GlanceFold from the Microsoft Store](https://apps.microsoft.com/detail/9NCB4H3CZT31) — signed by Microsoft, automatic updates, no SmartScreen prompt.

**Portable:** Grab `GlanceFold-1.15.2-Portable.zip` from the
[latest release](https://github.com/godxneo/glancefold/releases/latest),
unzip it to a new folder (quit the old version first when upgrading; your
settings carry over), and double-click `GlanceFold.exe`. Windows 10/11
include the required .NET Framework 4.8 runtime, so there is nothing to
install.

> The executable is not code-signed yet, so Windows SmartScreen may show
> "Windows protected your PC" on first run — click **More info → Run anyway**.
> You can also build it yourself from source (below) if you prefer.

## Build from source

On Windows with Visual Studio 2022 (or its Build Tools), run in
`src/GlanceFold`:

```powershell
.\build.ps1          # build
.\build.ps1 -Test    # build and run the test suite
```

No NuGet packages are needed. The app targets .NET Framework 4.8 so the
resulting executable runs on stock Windows 10/11 with no extra runtime
download. See `src/GlanceFold/BUILD.md` for details.

## Contributing

Issues and pull requests are welcome. To add a language, add a column to the
string table in `L10n` (`src/GlanceFold/Languages.cs`) and extend the language switcher.
See [CONTRIBUTING.md](CONTRIBUTING.md).

## License

[MIT](LICENSE)

## Support

GlanceFold is free and open source. If it helps you organize your folders,
you can support development on [Afdian （爱发电）](https://afdian.com/a/glancefold).
Thank you!

---

## 中文说明

| 游戏收藏库 | 电影海报墙 |
| --- | --- |
| ![GlanceFold v1.15.2 游戏收藏库](docs/promo-1.15.2/zh/01-games.jpg) | ![GlanceFold v1.15.2 电影海报墙](docs/promo-1.15.2/zh/02-movies.jpg) |

*GlanceFold v1.15.2 — 海报墙、悬停视频预览与拖动定位。*

| 摄影相册 | 视频拖动定位 |
| --- | --- |
| ![摄影相册](docs/promo-1.15.2/zh/03-photography.jpg) | ![视频拖动定位](docs/promo-1.15.2/zh/05-video-seek.jpg) |

**把 Windows 文件夹变成封面卡片墙，像浏览器一样用标签页浏览，现在还能直接管理文件。**

GlanceFold 是一个极小的绿色软件（单个 exe 约 416KB，不用安装、不用注册、
不联网），把任意文件夹——甚至整个硬盘——显示成封面卡片墙。选多个文件夹时
每个文件夹一个标签页，游戏、视频、项目各看各的，不会混在一起。

## 用封面浏览本地文件夹

在游戏、电影、相册和设计项目之间切换。双击打开文件夹，选中照片后按空格预览，用左右方向键翻图。

![GlanceFold 切换收藏标签并预览照片](assets/glancefold/zh/demo.gif)

| 游戏收藏库 | 电影海报墙 |
| --- | --- |
| ![游戏文件夹封面](assets/glancefold/zh/games.webp) | ![横版电影海报](assets/glancefold/zh/cinema.webp) |
| **摄影相册** | **设计素材** |
| ![旅行相册](assets/glancefold/zh/photos.webp) | ![设计项目封面](assets/glancefold/zh/design.webp) |

*以上画面来自 GlanceFold 1.9.0。示例文件夹使用 AI 生成的封面和照片。*

- 封面：子文件夹里放 `cover.jpg`（或 `poster.jpg` / `封面.jpg`）即为封面，
  没放自动用第一张图片；视频/PDF/程序用 Windows 缩略图
- 文件管理：底部操作栏和右键菜单支持复制、剪切、粘贴、重命名、新建文件夹、
  属性、移到回收站；右键为 Windows 原生菜单（含「打开方式」）；Ctrl 点选、Shift 连选、空白处拖动框选、Ctrl+A 全选，
  显示选中数量和总大小；跨文件夹、跨标签拖放整理（按 Ctrl 改复制），
  重名可保留两者/跳过/交 Windows 询问，操作有进度可取消
- 防误开：默认单击选中、双击打开（设置里可改回单击打开）；慢启动文件
  重复点击只发一次启动请求（默认保护 3 秒，可调 1–10 秒或关闭）
- 空格预览：选中图片按空格预览，方向键切换、滚轮缩放、拖动平移、空格/Esc 关闭
- 标签页：每个文件夹独立浏览，点文件夹卡片在标签页内进入下一级，
  有返回/前进/上级/刷新和面包屑地址栏（Ctrl+L 输入路径）；
  每个标签页的搜索、排序和浏览位置互不影响，缩放、切标签、改窗口大小不丢位置
- 五档卡片大小（特小到特大），也可 Ctrl+滚轮缩放，选择会被记住；
  长文件名自动换行
- 排序：名称（自然排序 1、2、3、10）、大小、修改时间、类型、文件数共 8 种
- 快速：卡片先显示，大小和封面后台补上，选整个硬盘也不空白；
  可显示隐藏项；支持 318 字符长路径和高分屏
- 多语言：10 种语言，默认跟随系统（不支持的语言用英文），设置里可切换
- 隐私：完全离线，无遥测，只在 `%AppData%\GlanceFold` 存几个小设置文件

**微软商店（推荐）：** [在 Microsoft Store 获取 GlanceFold](https://apps.microsoft.com/detail/9NCB4H3CZT31)，微软签名、自动更新、安装不跳 SmartScreen。

**绿色版：** 下载 [最新 Release](https://github.com/godxneo/glancefold/releases/latest) 里的
`GlanceFold-1.15.2-Portable.zip`，解压到新目录双击 `GlanceFold.exe` 即可
（升级前先退出旧版，设置会自动沿用；Windows 10/11 自带 .NET Framework 4.8）。

exe 暂无数字签名，首次运行 SmartScreen 可能拦截，点「更多信息 → 仍要运行」。

## 支持开发

GlanceFold 免费开源。如果它帮你把文件夹整理得更顺眼，
欢迎在 [爱发电](https://afdian.com/a/glancefold) 发电支持，谢谢！

## 日本語の説明

| ゲームライブラリ | 映画ポスターウォール |
| --- | --- |
| ![GlanceFold v1.15.2 ゲーム](docs/promo-1.15.2/en/01-games.jpg) | ![GlanceFold v1.15.2 映画](docs/promo-1.15.2/en/02-movies.jpg) |

*GlanceFold v1.15.2 — ポスターウォールとホバー動画プレビュー。*

**Windows のフォルダを表紙カードの壁として、ブラウザのようなタブで閲覧。カード表示のままファイル管理もできます。**

GlanceFold は、インストール不要・登録不要・オフラインで動く
小さな Windows アプリ（exe 約416KB）です。フォルダやドライブ全体を
表紙カードの壁として表示し、複数のフォルダはタブごとに独立して
閲覧できます。

- 表紙：サブフォルダに `cover.jpg` を置くと表紙になります。
  なければ最初の画像、動画/PDF/プログラムは Windows のサムネイルを使用
- ファイル管理：下部バーと右クリックメニューでコピー・切り取り・貼り付け・
  名前変更・新規フォルダ・プロパティ・ごみ箱へ移動。右クリックは Windows 標準メニュー（「プログラムから開く」含む）。Ctrl/Shift 選択、
  ドラッグで範囲選択、Ctrl+A、タブ間のドラッグ＆ドロップ（Ctrl でコピー）、
  同名時の処理選択、進捗表示とキャンセルに対応
- 誤操作防止：既定はクリックで選択、ダブルクリックで開く（設定で変更可）。
  起動の遅いファイルを繰り返しクリックしても起動要求は1回だけ
- スペースキーで画像プレビュー（矢印キーで切替、ホイールで拡大縮小）
- タブ：フォルダごとに独立閲覧、カードをダブルクリックでタブ内を移動、
  戻る/進む/上へ/更新とパンくずアドレスバー付き。
  検索・並び替え・閲覧位置はタブごとに保持
- カードサイズ5段階（Ctrl+ホイールでも拡大縮小）、長いファイル名は自動で折り返し
- 並び替え：名前（自然順 1、2、3、10）、サイズ、更新日時、種類、ファイル数の8種類
- 高速：カードを先に表示し、サイズと表紙はバックグラウンドで読み込み。
  隠し項目の表示切替、318文字の長いパス、高DPIに対応
- 多言語：10言語対応（システム言語に自動追従、設定で切替可）
- プライバシー：完全オフライン、テレメトリなし

**Microsoft Store（おすすめ）：** [Microsoft Store で GlanceFold を入手](https://apps.microsoft.com/detail/9NCB4H3CZT31)。Microsoft 署名済み、自動更新、SmartScreen 警告なし。

**ポータブル版：** [最新リリース](https://github.com/godxneo/glancefold/releases/latest) から
`GlanceFold-1.15.2-Portable.zip` をダウンロードし、展開して
`GlanceFold.exe` をダブルクリックするだけです
（Windows 10/11 には .NET Framework 4.8 が標準搭載）。

ポータブル版 exe は未署名のため、初回は SmartScreen の警告が出る場合があります
（「詳細情報」→「実行」）。
