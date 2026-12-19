# GlanceFold 1.7.0

本项目由用户提供的 1.6.0 .NET 程序恢复并修订。保留十种语言、Windows Shell 缩略图接口、原有配置路径及 .NET Framework 4.8 运行目标。使用 C# 10 和 WinForms，不依赖 NuGet 包。程序不会将图库内容写入设置目录。

## 本地构建

在 Windows 上使用 Visual Studio 2022 或对应 Build Tools 的 Roslyn 编译器。在解压出的 Source 目录用 PowerShell 运行以下命令。

```powershell
.\build.ps1
.\build.ps1 -Test
```

脚本通过 vswhere 定位 Roslyn。若机器没有 vswhere，可通过 -Compiler 参数指定 VS 2022 的 MSBuild\Current\Bin\Roslyn\csc.exe。运行目录的上级会生成 GlanceFold 和 Checks 两个独立目录，仅 GlanceFold 中的主程序和同名配置用于分发。分发时附本目录 README.txt。请在单独的工作目录构建，以免覆盖之前的构建产物。

## 维护位置

- Program.cs 负责程序入口、路径、兼容设置、独立标签状态和文件数据。
- MainForm.cs 负责标签生命周期、扫描任务取消与提交校验、搜索排序、右键菜单和快捷键。
- Scanner.cs 负责列表、命名封面、完整递归统计与图像解码。对未成功读取的目录给出不完整标志。
- GalleryGrid.cs 负责可视区域绘制、鼠标键盘交互和有界缩略图缓存。
- Tabs.cs 负责标签命中、滚动边界及管理窗口。Languages.cs 保存十种语言。ShellThumb.cs 负责本机 Shell 缩略图。
- tests/GalleryTests.cs 直接引用新编译的 EXE，在真实 WinForms 消息循环内用离屏控件和独立的 Settings 目录验证界面及扫描。测试不启动用户文件。

## 验证记录

本机 Windows，.NET Framework 4.8 目标，测试使用合成图片和临时目录。详细结果见 TEST-RESULTS.txt。运行完整测试会在系统临时目录下创建随机命名的 fg17- 开头的测试目录，包含 10,002 个统计样本及合成图片。仅需要界面检查时可在首次构建测试程序后运行 Checks 目录中的 GalleryTests.exe --ui。仅运行扫描检查可使用 --scan。

使用不可用路径及恢复模拟外接盘断开和重连。十种语言均检查了本机系统缩放下的最小窗口。实物热插拔、不同网络盘、其他显示器缩放、系统文件关联、用户安装的第三方缩略图扩展未在本机逐个实测。
