# Changelog
# GlanceFold 1.10.0 更新日志

2026-12-23 · Windows 10 / 11 · .NET Framework 4.8

## 常用书签

- 打开文件夹或子目录，点地址栏星标或按 Ctrl+D 添加或取消收藏。也可右键移除书签。窗口较窄时，多余书签会收到右侧菜单中。
- 书签和标签分别保存。点击书签会优先切换到已打开的目录。关闭标签后，仍能从书签重新打开。关闭全部标签再重启，书签仍然保留。
- 在程序中成功重命名目录或移动目录并取得新路径后，关联书签同步更新。离线目录保留书签，恢复连接后可再次点击。

## 详细列表

- 快捷键 Ctrl+1 切到卡片，Ctrl+2 切到列表。切换时保留搜索词和选中项，尽量维持浏览位置。重启记住视图模式，原来的卡片尺寸单独保存。
- 列表显示缩略图、名称、大小、修改时间、类型。点击任意列标题排序，再点一次可反向排序。保留每个标签的排序方式。长文件名自动换行，行高随内容调整。
- 列表按需载入小缩略图，回到卡片时重新获取对应尺寸的封面。沿用原来的打开保护、多选、拖放、图片预览和文件管理操作。
- 书签和视图切换按钮放在导航工具栏下方的同一行。新增界面文字覆盖原有十种语言。

## 使用与升级

退出旧版，将 Windows 包完整解压到新目录，双击 GlanceFold.exe。保留旧版以便回退。程序未进行数字签名。沿用原应用数据目录，新增 bookmarks.txt、view-mode.txt。已在旧版启用自启的用户，可先关闭旧版自启，再从新版设置中开启。

## 构建与验证

启用编译警告即错误。共通过 293 项自动检查，其中书签和列表 48 项、管理与用户反馈 89 项、基础 77 项、导航 20 项、界面与排版 59 项。明细见源码包 tests/RESULTS.txt。

采用独立配置、合成样本和 Windows 离屏控件，检查第 101 项视图切换、171 张图片、长名称、四列排序、重复书签、窄窗口和重启记忆等。登录自启仍为模拟读写，未做真实注销登录。测试未改动用户目录和自启设置。

两份压缩包均已解压逐文件核对。从源码包重新编译的 EXE 与 Windows 包、测试使用的程序一致。

## SHA-256

| 文件 | 校验值 |
| --- | --- |
| GlanceFold-1.10.0-Windows.zip | `984D6D668F64B6B04EB8E69E6081D3C8D4AB0DCDE60D64EE6B265D313EFE057F` |
| GlanceFold-1.10.0-Source.zip | `E052200B8782A21425FC957146527A91A9C0B21BAAE6520A023E5EC243CB38D8` |
| GlanceFold.exe | `6FF3384133D53247098EDCE3693561A4F2137CA53B45661106E3FF607B7D501E` |

## v1.7.0
- Confirmation before launching programs, scripts and shortcuts.
- Tabs are retained when an external drive disconnects (F5 to retry after
  reconnecting); inaccessible paths are shown as unavailable with a reason.
- Merged "All" view deduplicates paths; folders opened via command-line
  argument become temporary tabs that don't overwrite saved folders.
- Keyboard shortcuts: Ctrl+F, Esc, F5, Alt+←/↑, Ctrl+Tab, arrows + Enter.
- Folder statistics continue past 10,000 items; incomplete sizes are never
  treated as exact when sorting.
- Virtualized card rendering with a bounded 128-thumbnail cache.
- Cover images: webp/avif extensions recognized.
- Source split into per-area files (Program/MainForm/Scanner/GalleryGrid/
  Tabs/Languages/ShellThumb) with a test suite (76 checks) and build.ps1.

## v1.6.0
- UI expanded to 10 languages: 中文， 繁體中文， English, 日本語， 한국어,
  Español, Deutsch, Français, Português, Русский. Follows the Windows
  language by default (Traditional Chinese detected for zh-TW/HK/MO),
  English fallback for unsupported languages.

## v1.5.0
- Multilingual UI: 中文 / English / 日本語, follows the Windows language by
  default, switchable in the top-right corner and remembered.

## v1.4.0
- Tab strip rewritten as a single owner-drawn, double-buffered control;
  fixes tab text disappearing / red blocks when switching at high DPI scaling.
- Only the active tab's cards are added to the UI; search is debounced;
  background cover/size updates are batched; covers render at display size.

## v1.3.0
- Defaults into the first folder's tab instead of the merged view.
- Per-tab independent navigation (click a folder to enter it in-tab,
  Back / Up buttons), per-tab search and sort state.
- 8 sort modes: name, size, modified date, type, file count.

## v1.2.0
- Cards render immediately; folder sizes and covers fill in in the
  background, so selecting a whole drive no longer shows a blank window.
- Browser-style tabs with close buttons; hidden/system folders skipped.

## v1.1.0
- Multiple folders can be selected and are shown together with a
  source-folder tag; drag-and-drop several folders at once.

## v1.0.0
- First release: pick a folder, browse it as a cover-card wall.
