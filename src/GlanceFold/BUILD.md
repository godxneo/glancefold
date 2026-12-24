# GlanceFold 1.12.0

使用 Windows、.NET Framework 4.8 和 Visual Studio 2022 的 Roslyn C# 编译器。无需下载 NuGet 包。

- 在源码目录用 PowerShell 运行 `./build.ps1`。如果无法自动定位编译器，可用 `-Compiler` 指定 MSBuild 下 Roslyn 目录中的 csc.exe。编译时将警告作为错误处理。
- `./build.ps1 -Test` 依次运行书签与详细列表、文件管理、基础、导航、界面和文件名排版回归。测试在临时目录生成样例文件和独立配置，窗口采用离屏控件。测试程序和界面截图位于 `build/Checks`。
- 交付时用 `build/GlanceFold` 中的程序、配置文件、README.txt 和 LICENSE.txt。源码归档排除 `build` 目录。

## 卡片和搜索

- `CardCaptions.cs` 使用相同的字体、像素尺寸和格式参数测量与绘制每一行。长名称按字符边界和常用分隔符换行，代码会尽量保留编号与扩展名。目录条目可回收时，其排版缓存也可回收。
- `GalleryGrid.cs` 为每排保留足够的标题高度。文件类型和大小使用独立区域。鼠标命中、键盘导航、缩放、滚动和可见封面预取共用同一张行起点表。
- `tests/CaptionTests.cs` 在五档卡片大小与 100%、125%、150%、200% 模拟缩放下核对文件名、行高和信息区，覆盖无空格长名称、混合文字、组合字符、可变行高以及 171 张图片的滚动加载。
- `MainForm.cs` 与 `HeaderControls.cs` 负责顶栏、路径导航和文本筛选。继续使用原有设置路径。

## 文件管理

- Selection.cs 维护多选、框选、双击与拖动。Interaction.cs 统一处理键盘、打开请求和提示。Preferences.cs 包含新增文案和设置窗口，设置保存在 options.txt。
- FileActions.cs 路由剪贴板、拖放及目录刷新。FileJobs.cs 在 STA 线程上调用 Windows IFileOperation，回收请求配合 PreDeleteItem 检查。不提供永久删除。参考[操作标志](https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nf-shobjidl_core-ifileoperation-setoperationflags)和[删除前回调](https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nf-shobjidl_core-ifileoperationprogresssink-predeleteitem)。
- ManagerTests.cs 只创建合成样本，在内存中检查剪贴板文件列表，用可控替身记录启动次数。真实复制移动在测试目录中完成。自动回归仅模拟删除回调，不要求用户清空回收站。


## 书签和详细列表

- Library.cs 提供书签命令、视图切换和用户偏好保存。书签与标签独立。FileActions.Redirect 处理成功重命名和移动的路径同步。
- Details.cs 为 GalleryGrid 增加单列布局和四列表头。卡片与列表共享选择、键盘、拖放、预览、滚动锚点及图片异步加载逻辑。切换时使用新的缩略图尺寸和代次，避免复用低分辨率图片。
- tests/LibraryTests.cs 使用独立临时目录和配置。覆盖十种语言的窄窗口、四列双向排序、离线书签恢复、101 项视图切换、重启、重名与长名称。测试明细见 tests/RESULTS.txt。

## 图标和登录启动回归

- CardIcon.cs 绘制无图片占位图标。Scanner.cs 对方形图片和指定封面使用等比例缩放。
- StartupOption.cs 只在用户进入设置时读取当前用户的 GlanceFold 登录项。用户确认更改时才更新或移除对应值。沿用原 options.txt 七字段。限制含引号的启动命令长度并检查外部变更，参考 [Microsoft Run 文档](https://learn.microsoft.com/en-us/windows/win32/setupapi/run-and-runonce-registry-keys)。
- tests/FeedbackTests.cs 由管理测试调用。登录项读写用内存替身。手动验收可在测试账户下开启、注销、重新登录，确认程序正常启动。取消勾选后再登录，确认未自动打开。

## v1.11.0 界面偏好与标签颜色

- `Appearance.cs` 保存 ui-prefs.txt（书签栏样式、紧凑行距、四列手动宽度）与 tab-colors.txt（路径到颜色），与 options.txt 七字段互不影响；坏记录单独跳过。
- `Details.cs` 的列宽模型由表头、内容与拖动命中共用，自动名称宽取前 100 项第 85 百分位。
- `tests/AppearanceTests.cs` 覆盖列宽模型、偏好与颜色存取；随 --library 运行。
- 背景色实时预览：`Preferences.cs` 通过回调把候选色交给主窗口 `ApplyBackground(argb)` 重绘，不写盘；设置取消回放原色，确定才持久化。自定义色在系统选色器确认后预览（ColorDialog 无实时事件）。
- 详细列表大/特大档缩略图 180×120 / 220×140、行高 132/152（紧凑 126/146）；名称列显示下限随名称起点抬高（大 302、特大 342 逻辑像素），窄窗优先保名称换行宽，手动/持久化列宽不变。
- 书签拖动排序在 `Library.cs`：仅主书签栏、非 × 区、超过系统拖动阈值才开始，插入指示为 3px 强调色条，Esc/栏外松开取消，落点经 `CommitBookmarks` 写入 bookmarks.txt；溢出菜单、右键颜色、× 移除不变。

## v1.12.0 托盘/快捷键/最近/别名

- `Tray.cs`：关闭到托盘（默认开，设置可改退出；首次最小化气泡提示）、托盘菜单（打开/最近/退出）、隐藏暂停扫描与缩略图预取、全局快捷键注册（默认关，设置捕获任意组合，RegisterHotKey 失败即冲突提示并恢复旧注册）、WM_HOTKEY 显隐切换（忙碌/模态对话框时不隐藏）。
- `Program.cs`：单实例守卫按 exe 路径区分，候选版可与已发布版并行对比；二次启动唤回窗口并传递文件夹参数。
- `Appearance.cs`：ui-prefs v5（关闭行为/气泡提示/快捷键，无关闭字段的旧文件默认托盘、已存退出保留、快捷键关）、AliasMap（aliases.txt）、RecentList（recent.txt，上限 15）、HotkeyName 校验/格式化。
- `Scanner.cs`：FolderStatsCache 10 分钟缓存，详细列表先显示缓存大小、后台重算；部分统计显示 ~ 近似值。
- 测试新增：偏好迁移/快捷键校验、别名/最近/大小缓存纯逻辑、设置默认托盘项。Windows 实机仍需验收托盘、快捷键冲突、捕获手感。

## 原生右键菜单（替代自制「打开方式」）

- `ShellMenu.cs`：右键文件/文件夹调用 shell 的 `IContextMenu`（`IShellFolder.GetUIObjectOf`），与资源管理器同一菜单对象，含原生「打开方式」子菜单、图标与全部 shell 扩展；Shift+右键传 `CMF_EXTENDEDVERBS`。同父目录多选走原生菜单；跨目录多选、空白处、文件任务忙碌时用自制菜单，原生菜单构建失败也回退自制菜单。
- 菜单显示期间 `MainForm.WndProc` 把 `WM_INITMENUPOPUP/WM_DRAWITEM/WM_MEASUREITEM/WM_MENUCHAR` 转发给 `IContextMenu2/3`，否则「打开方式」等自绘子菜单为空。COM 接口全部扁平声明；PIDL/HMENU/RCW 在 finally 中释放。
- 不传 `CMF_CANRENAME`（宿主无就地重命名编辑器），应用专属项（在标签打开/粘贴到此文件夹/预览/重命名/复制路径）附在原生菜单底部。原生 Open 打开程序前仍走应用的确认；delete/paste/第三方 verb 执行后刷新，cut 同步剪贴状态。
- Windows 11 下第三方程序拿到的是经典完整菜单（相当于资源管理器「显示更多选项」的内容），Win11 紧凑新菜单的图标行是资源管理器专属、不对外开放。
- 启动后约 2 秒在低优先级 STA 后台线程预热一次原生菜单（优先取已扫描到的视频/文件样本，`QueryContextMenu` 后立即销毁、不显示），使第一次右键不必等待 shell 扩展加载；真实菜单构建后不再预热。预热与显示共用同一构建/释放路径，COM/PIDL/HMENU 在构建线程释放。
- 自查修复：原生 delete 遵循「移到回收站前询问」设置、runas 打开程序遵循启动确认；文件任务忙碌时右键只提示忙碌不再打开可操作菜单；原生命令后立即刷新并在 900ms 后再刷新一次（异步 shell 操作）；重复启动监听在窗口 Shown 前即有句柄；托盘气泡标记静默保存，不在隐藏时弹写盘警告。
