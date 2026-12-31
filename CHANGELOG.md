# GlanceFold 1.15.2 更新日志

2026-12-31 发布。exe 425,472 字节（约 416KB）。
SHA-256 Portable `18854a16dff664b0a1175942290235740e3801e7605dde156ab57762607c4827`，
Source `7d48c05b5f3ccb35725a8309d8efefcc70640bf5b89259aa94269555194ee235`。

## 新增
- 海报墙竖版/方形/横版（Ctrl+3），按标签记忆视图。
- 悬停视频预览：喇叭图标开关声音，粗进度条拖动定位。
- 语言选择移入设置底部；五页设置；指定/自动封面；批量改名增强；设置导出导入与备份。

## 修复
- 海报墙菜单报错、拖动定位落错帧、喇叭与进度区重叠、设置语言不同步、托盘恢复丢选中。

## 验证
- 550 项自动测试通过（211+100+77+20+142），实机复查通过。绿色版未签名。

---

# GlanceFold 1.13.0 更新日志

2026-12-26 发布。exe 368,128 字节（约 360KB），Windows zip 207,634 字节。
SHA-256 Windows `d90b9794aebcebb3b28ff05e664fca432599b141af5d65bd403c48a019a2bee6`，
Source `9ee65f7767124e2e01fec979bc27e4b3979f5f942698b9659405a1b8040cfd04`。

## 新增
- 关闭弹窗选择最小化到托盘/退出，可记住，设置可改每次询问。
- 浅色/深色各 7 套命名配色（奶油、雾蓝、鼠尾草、樱粉、薰衣草、沙色、薄荷 /
  炭灰、午夜蓝、深紫、森林、勃艮第、石板、纯黑），各可自定义背景色；去掉跟随系统。
- 拖图片到文件夹卡片设封面；批量重命名预览与冲突拦截；标签拖动排序与固定。
- 设置「应用」按钮，取消全回滚；手动检查更新（仅点击联网查 GitHub）。

## 修复
- 深色按钮/输入框不可见、卡片对比度、滚动/点击/框选闪烁、封面局部重绘与预取。

## 验证
- Codex 实机验证，452 项测试通过；浅/深/设置截图确认。
- 绿色版未签名，SmartScreen 可能提示；微软商店 MSIX 1.13.0.0 准备中，审核后由微软签名。

---

# GlanceFold 1.12.0 更新日志

2026-12-24 发布。exe 332,800 字节（约 325KB），Windows zip 193,313 字节。

## 新增

- **关闭默认最小化到托盘**：设置「关闭窗口时」可选最小化到托盘（默认）/退出程序；已存退出选择保留；
  托盘图标双击打开，右键打开/最近/退出；首次最小化气泡提示一次；
  隐藏时暂停标签扫描与缩略图预取、保存会话，打开自动恢复被暂停的扫描。
- **全局快捷键显示/隐藏（默认关闭）**：不预占任何按键。设置里点击捕获框按任意
  功能键或 Ctrl/Alt/Win 组合键设置，Esc 取消捕获，「禁用」按钮关闭；
  捕获时实时向 Windows 注册验证，被其他程序占用会明确弹窗提示并保留原设置，
  设置取消恢复原注册。忙碌或模态对话框打开时快捷键不隐藏窗口。
- **最近文件夹**：书签栏「最近」下拉、Ctrl+Shift+R、托盘右键子菜单；
  最近 15 个、去重、可清空，存 recent.txt（仅本地）。
- **标签别名**：右键底部标签设置/清除别名，只改显示名不改磁盘名，
  存 aliases.txt，文件夹改名后跟随。
- **文件夹大小统计**：后台递归统计原有；新增 10 分钟缓存，重新扫描先显示
  上次大小再后台更新；统计不完整显示 `~` 近似值。
- **重复启动守卫**：同一 exe 二次启动唤回已有窗口（托盘隐藏时恢复），
  带文件夹参数则打开该文件夹；按 exe 路径与写入时间区分，覆盖更新的新 exe 不会唤回旧进程。

## 设置兼容

ui-prefs.txt 升 v5（追加关闭行为/气泡/快捷键）；v1–v4 旧文件正常读取，
未存关闭选择默认最小化到托盘、已存退出保留、快捷键=关。降级回 v1.11.0 时 ui-prefs 会重置默认
（标签/书签/session 不受影响）。新增 aliases.txt、recent.txt。
十种语言文案齐（W 表 92 行 × 10）。

## 验证

- net48 Roslyn 警告即错误编译通过（主程序+测试 0 警告），exe 332,800 字节。
- 新增测试断言：偏好迁移与默认值、快捷键校验/格式化/往返、别名解析/清理/
  改名跟随、最近去重上限、大小缓存命中/过期、设置默认托盘项、
  单实例 key。测试程序已编译，**未在 Windows 实跑**（Linux 无 WinForms 运行时），
  tests/RESULTS.txt 仍为 v1.11.0 记录。
- 自审：忙碌时关窗/托盘退出不静默拒绝、模态对话框时快捷键不隐藏、
  快捷键冲突恢复旧注册、隐藏暂停不丢已读条目、设置取消恢复快捷键与背景预览。

## 实机验收清单

1. 默认关窗进托盘、气泡只出现一次、双击恢复、
   右键退出真退出；隐藏期间大文件夹不继续扫描，打开后恢复。
2. 快捷键默认无反应；设置捕获 F8/自定义组合后显隐切换；
   捕获已被占用组合（如其他软件的全局键）应弹窗提示；禁用后无反应；
   设置里改键后点取消应恢复原键。
3. 最近下拉/Ctrl+Shift+R/托盘最近打开正确文件夹，清空生效，重启保留。
4. 右键标签设别名/清除，重启保留，改名文件夹后别名跟随。
5. 详细列表文件夹大小显示、重扫先出缓存值、离线/无权限显示 ~ 近似。
6. 已运行时再双击 exe 只唤回窗口；带文件夹路径启动打开该文件夹。

## 修复：视频缩略图上下颠倒（二次修复）

第一版修复按 DIBSECTION 头的 biHeight 符号逐张判断行序，实机视频封面
仍倒置。改为 GetDIBits 以负 biHeight 向 GDI 索取 top-down 行序，由
GDI 保证正向，与源 DIB 存储方式无关，32bpp alpha 保留；全零 alpha
（RGBX 帧）按不透明处理、预乘 alpha 还原、卡片图片 EXIF 方向不变。
应用无磁盘缩略图缓存（仅内存），但旧版若藏在托盘、重复启动守卫会
唤回旧进程继续显示旧图：单实例 key 现包含 exe 写入时间，覆盖更新的
新 exe 直接启动新进程，不再唤回旧版。测试前仍建议先从托盘退出旧版。

## 修复：设置里两个「禁用」按钮

快捷键未设置时捕获按钮也显示「禁用」，与旁边的禁用按钮重复。捕获
按钮未设置时改显示「设置…」（十语言），已设置显示组合键；「禁用」
只保留一个，未设置时灰显不可点。

## 修复：媒体缩略图上下颠倒（三次修复，按来源分流）

实机确认不光视频、部分 PNG/WEBP 封面也倒置，文件夹/程序图标正常。
根源是 v1.11 保 alpha 的 DIB 行拷贝：它让透明图标正向且边缘干净，
却把不透明的照片/视频 handler 缩略图翻转；此前按 biHeight 符号、
GetDIBits 负高度索取 top-down 都没改变这一结果。v1.11 之前
Image.FromHbitmap 路径媒体一直正向、只是丢 alpha。

改为按 alpha 特征分流：alpha 全 255 或全 0（不透明媒体，含 RGBX
视频帧）走 FromHbitmap，丢 alpha 无影响且方向正；混合/部分 alpha
才走 DIB 拷贝保透明，其中方形图标保持行序、非方形透明媒体翻回
正向。新增 IsOpaque/CopyKeepsRowOrder 纯逻辑测试。编译 0 警告，
Windows 实机仍需确认视频/PNG/WEBP 封面正向、图标边缘无黑白框；
测试前先从托盘退出旧版。


## 悬停颤动修复（2026-12-24 实机反馈）

- 卡片/列表悬停只重绘新旧两格（此前整窗 Invalidate，跨卡片时全部缩略图重绘，读作颤动）；
  GalleryGrid 显式 AllPaintingInWmPaint+OptimizedDoubleBuffer。
- 详细列表表头悬停只重绘表头按钮（此前 Invalidate(true) 递归整窗）。
- 类型筛选 chip、顶栏按钮悬停状态变化才重绘；chip 改用自身 hover 状态而非每次绘制查鼠标位置。
- 主窗口与设置对话框开启 DoubleBuffered，下拉框开启双缓冲，减少设置里悬停闪烁。
- 几何不变：边框粗细/布局不随悬停改变，无 resize。编译 0 警告，exe 322,048 字节；实机待确认。

## 修复：纯黑背景设置不了（2026-12-24 实机反馈）

根源不是哨兵值：纯黑 ARGB 是 0xFF000000（-16777216），与「默认白」
哨兵 0 不冲突、能正常存。真正原因是旧 `UiPrefs.Safe()` 为保对比度把
深色强制调亮（纯黑→约 198 灰），选色时和应用时各调一次，所以选黑
得到灰、其他深色也被悄悄改浅。

修复：自定义背景色原样存、原样用（只强制不透明），纯黑持久化并
显示为真黑；深色背景时卡片标题/详情、详细列表、表头和顶栏标签
文字自动切换浅色（UI.PageInk/PageMuted），白色控件区（搜索框、
下拉框、书签栏、标签栏）仍深色字。旧文件兼容：0 仍是默认白，
此前已存的调亮色保持原样（原色无法恢复，重新选一次即可）。
标签/书签颜色审计：纯黑一直原样存 FF000000，显示为浅色调底+
黑边是既有设计，非 bug。新增测试：纯黑非哨兵、往返、原样应用、
深色检测、页文字翻转、纯黑标签色原样存。编译 0 警告，
exe 322,048 字节；实机待确认纯黑背景与文字可读性。


## 修复：纯黑背景退出后变灰（2026-12-24 实机反馈，同版重打包）

版本号不变（1.12.0），替换 GitHub Release 附件。

- 背景色刷满所有区域：此前筛选栏、书签栏、底栏、标签栏仍是浅灰白，
  黑色背景下整窗读作灰色；现在全部跟随页面色，状态栏/书签标签文字
  同步切换深浅。
- 退出/隐藏到托盘时再保存一次 ui-prefs.txt，本次会话改的颜色和开关
  不会因先前保存遗漏或被另一副本覆盖而丢失。
- 窗口 Shown 时重刷一次背景色。
- 背景色存/读强制不透明 alpha，半透明/零 alpha 的 RGB 不会读回发灰；
  0 仍是默认白哨兵，纯黑 0xFF000000 原样往返。
- 新增测试：存档纯黑重启读回真黑、alpha 强制不透明往返。
- 编译：net48 Roslyn 警告即错误，主程序+测试 0 警告，exe 322,560 字节。
  Linux 无 WinForms，实机待确认纯黑重启保留。


## 原生右键菜单

- 右键文件/文件夹改为 Windows 原生 shell 菜单（IContextMenu），含原生
  「打开方式」子菜单与图标、全部 shell 扩展；Shift+右键显示扩展项。
  自制注册表版「打开方式」已删除（OpenWith.cs 移除）。
- 同父目录多选走原生菜单；跨目录多选、空白处、任务忙碌或原生菜单
  构建失败时回退应用自制菜单。应用专属项（在标签打开/粘贴到此
  文件夹/预览/重命名/复制路径）附在原生菜单底部。
- Win11 下为经典完整菜单（同资源管理器「显示更多选项」内容），
  紧凑新菜单图标行不对外开放。
- 编译：net48 Roslyn 警告即错误，主程序+测试 0 警告，exe 330,240 字节。
  作者已实机确认打开方式列表/播放器点选正常。


## 关闭默认最小化到托盘（2026-12-24 实机反馈）

- 新安装/未存关闭选择时，关闭窗口默认最小化到托盘，右下角托盘首次气泡提示一次；设置「关闭窗口时」仍可改退出程序，托盘右键也可退出。
- 已存退出值（ui-prefs 12/13 字段中 closeToTray=0）保留退出，不覆盖。注意：该值无法区分是用户主动选退出，还是旧版默认退出时自动写入的；这类用户需在设置里改一次为最小化到托盘。
- 无关闭字段的旧 ui-prefs（v1–v3）按新默认最小化到托盘。
- 编译：net48 Roslyn 警告即错误，主程序+测试 0 警告。

## 原生菜单预热 + 全面自查修复

- 启动后约 2 秒低优先级后台预热一次原生右键菜单（STA 线程，优先视频样本，构建后销毁不显示），第一次右键不再等 shell 扩展加载；气泡提示仍只弹第一次。
- 自查修复：原生删除遵循回收站确认设置、runas 遵循程序启动确认；忙碌时右键只提示；原生命令后立即+900ms 双刷新；重复启动唤回句柄提前建立；气泡标记静默保存。
- 编译：net48 Roslyn 警告即错误，主程序+测试 0 警告，exe 332,800 字节；作者实机确认第一次右键明显变快。

## SHA-256（最终包）

- Windows.zip `17e79bbef98eb4bebecc7c436e11f9e34b87a4d0109a498a3041e5816b7ad31c`
- Source.zip `987ddfdb6916808d9856e3a0588a32af9ceffb4dbebb55bb73ebad45efadb201`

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
