# GlanceFold

**Your folders, at a glance — browse Windows folders as a visual card wall, with browser-style tabs.**

GlanceFold is a tiny, portable Windows app (a single ~86 KB executable, no
installer, no account, no network) that turns any folder — even a whole drive —
into a wall of cover cards. Pick several folders and each one gets its own tab,
so your games, videos and project folders stay separate instead of mixed
together.

> 中文说明见下方 · 日本語の説明は下にあります

![GlanceFold preview](docs/glancefold-screenshot.png)

*Interface preview illustration. A real screenshot will replace this.*

## Features

- **Cover cards** — each subfolder/file is a card with a cover image, name,
  type tag and size. Put a `cover.jpg` (or `poster.jpg` / `封面.jpg`) inside a
  folder to use it as the cover; otherwise the first image inside is used.
  Videos, PDFs and programs use the Windows shell thumbnail.
- **Browser-style tabs** — one tab per folder, an "All" merged view only when
  you ask for it, `×` to close a tab, `＋` to add a folder.
- **Independent browsing per tab** — click a folder card to enter it inside
  the tab, with Back / Up buttons. Each tab remembers its own location,
  search text and sort order.
- **8 sort modes** — name A→Z / Z→A (folders first), size, modified date,
  type, file count.
- **Fast even on whole drives** — cards appear immediately after a quick
  listing; folder sizes and covers fill in in the background. Hidden/system
  folders are skipped.
- **Multilingual UI** — 10 languages （中文/繁體中文/English/日本語/한국어/
  Español/Deutsch/Français/Português/Русский）, follows your Windows language
  by default (English fallback), switchable in the top-right corner.
- **Keyboard friendly** — Ctrl+F search, F5 refresh, Alt+← back,
  Ctrl+Tab switch tabs, arrow keys + Enter to open.
- **Safe launching** — programs, scripts and shortcuts ask for confirmation
  before they run; tabs survive external drives being unplugged (F5 to retry
  after reconnecting), and inaccessible paths are shown as unavailable
  instead of silently vanishing.
- **Private by design** — fully offline, no telemetry, no account. The only
  files it writes are two small settings files in
  `%AppData%\GlanceFold` (last folders, language).

## Download

Grab `GlanceFold.zip` from the Releases page, unzip,
and double-click `GlanceFold.exe`. Windows 10/11 include the required .NET Framework 4.8
runtime, so there is nothing to install.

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
![GlanceFold preview](docs/glancefold-square-promo-zh.png)
**把 Windows 文件夹变成封面卡片墙，像浏览器一样用标签页浏览。**

GlanceFold 是一个极小的绿色软件（单个 exe 约 86KB，不用安装、不用注册、
不联网），把任意文件夹——甚至整个硬盘——显示成封面卡片墙。选多个文件夹时
每个文件夹一个标签页，游戏、视频、项目各看各的，不会混在一起。

- 封面：子文件夹里放 `cover.jpg`（或 `poster.jpg` / `封面.jpg`）即为封面，
  没放自动用第一张图片；视频/PDF/程序用 Windows 缩略图
- 标签页：每个文件夹独立浏览，点文件夹卡片在标签页内进入下一级，
  有返回/上级按钮；每个标签页的搜索和排序互不影响
- 排序：名称、大小、修改时间、类型、文件数共 8 种
- 快速：卡片先显示，大小和封面后台补上，选整个硬盘也不空白
- 多语言：10 种语言，默认跟随系统（不支持的语言用英文），右上角可切换
- 隐私：完全离线，无遥测，只在 `%AppData%\GlanceFold` 存两个小设置文件

下载 Releases 里的 exe 解压双击即可（Windows 10/11 自带 .NET Framework 4.8）。
exe 暂无数字签名，首次运行 SmartScreen 可能拦截，点「更多信息 → 仍要运行」。
## 支持开发
GlanceFold 免费开源。如果它帮你把文件夹整理得更顺眼，
欢迎在 [爱发电](https://afdian.com/a/glancefold) 发电支持，谢谢！

## 日本語の説明

**Windows のフォルダを表紙カードの壁として、ブラウザのようなタブで閲覧。**

GlanceFold は、インストール不要・登録不要・オフラインで動く
小さな Windows アプリ（exe 約86KB）です。フォルダやドライブ全体を
表紙カードの壁として表示し、複数のフォルダはタブごとに独立して
閲覧できます。

- 表紙：サブフォルダに `cover.jpg` を置くと表紙になります。
  なければ最初の画像、動画/PDF/プログラムは Windows のサムネイルを使用
- タブ：フォルダごとに独立閲覧、カードをクリックでタブ内を移動、
  戻る/上へボタン付き。検索と並び替えもタブごとに保持
- 並び替え：名前・サイズ・更新日時・種類・ファイル数の8種類
- 高速：カードを先に表示し、サイズと表紙はバックグラウンドで読み込み
- 多言語：10言語対応（システム言語に自動追従、右上で切替可）
- プライバシー：完全オフライン、テレメトリなし

Releases から exe をダウンロードしてダブルクリックするだけです
（Windows 10/11 には .NET Framework 4.8 が標準搭載）。
exe は未署名のため、初回は SmartScreen の警告が出る場合があります。
