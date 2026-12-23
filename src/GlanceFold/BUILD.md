# GlanceFold 1.10.0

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
