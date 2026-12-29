# 托盘、发布与平台说明

## 系统托盘

`TrayIcon` 可创建托盘图标、工具提示和原生菜单。托盘图标与浏览器窗口是独立资源，因此关闭窗口后可以继续在托盘运行；用户应有明确的退出菜单。

```csharp
using var browser = new BrowserView(new BrowserOptions
{
    Title = "My app",
    EnableDefaultContextMenu = false
});
using var tray = new TrayIcon(new TrayOptions { ToolTip = "My app" });

browser.Closing += (_, e) =>
{
    e.Cancel = true;
    browser.Hide();
};
void ShowWindow()
{
    browser.Show();
    browser.Activate();
}
tray.Click += (_, _) => ShowWindow();
var open = new TrayMenuItem("打开");
open.Click += (_, _) => ShowWindow();
var quit = new TrayMenuItem("退出");
quit.Click += (_, _) =>
{
    tray.Dispose();
    if (browser.IsOpen)
        browser.Close();
};

tray.SetMenu([open, quit]);
BrowserApplication.Run();
```

`Activate()` 会请求将窗口切到前台，但操作系统可能拒绝抢占焦点；应用可捕获并记录激活失败，同时保留已显示的窗口。

托盘功能支持 Windows、macOS 和 Linux。订阅 `Click` 后，托盘主激活事件会请求还原窗口；未订阅时保留原来的菜单行为。Linux 的激活对应 StatusNotifierItem 的 `Activate`，桌面托盘宿主可能把单击或双击映射为该激活，因此通常只需订阅 `Click`，不应订阅 Windows-only 的 `DoubleClick`。托盘双击事件目前仅 Windows 支持；同时订阅单击和双击时，单击会等待系统双击间隔。`Closing` 中取消关闭并隐藏窗口；`Close()` 和 `Dispose()` 则会真正关闭窗口。`TrayIcon` 操作与菜单更新应在创建该对象的 UI 线程进行。

Linux 的托盘激活使用 StatusNotifierItem，桌面托盘宿主需要支持激活事件；各桌面环境可能将单击或双击映射为激活，也可能仍将左键用于菜单，因此应保留“打开”菜单作为回退。Linux 还需要 AppIndicator 和 D-Bus 菜单运行时。

macOS 未指定 `TrayOptions.IconPath` 时，托盘使用创建时的程序图标（与 Dock 一致），保留原色；`tray.SetIcon(null)` 会重新读取当前程序图标。可通过 `BrowserOptions.MacIconPath` 或 `BrowserApplication.SetMacDockIcon` 在创建托盘前设置程序图标。自定义单色托盘图标仍可使用 `IsTemplateIcon` 自动适配深浅色菜单栏。

macOS 菜单栏空间不足时，托盘图标可能被摄像头刘海遮住；系统的 `isVisible` 标志仍可能为真。对于普通窗口应用，`SetMenu` 会在左上方增加原生 `Tray` 菜单，同步托盘的子菜单、勾选状态和命令，避免图标被遮挡后无法操作或退出。关闭窗口后，可点击 Dock 中的应用图标切回应用，再使用 `Tray` 菜单；释放托盘时会移除此菜单。仅托盘应用（Accessory 模式）保持原有系统状态栏行为。

![macOS 上的 NativeMessageBoxDemo 托盘图标](images/MacOS-TrayIcon.png)

![Ubuntu 上的 NativeMessageBoxDemo 托盘图标](images/ubuntu-TrayIcon.png)



更多菜单、勾选项和关闭窗口后留驻托盘的示例见 [TrayDemo](https://github.com/wivaryn-apps/wivaryn/blob/main/samples/TrayDemo/src/Program.cs)。

## 编译与发布 {#publish}

### 发布当前系统的应用

默认模板通过 Native AOT 将 .NET 代码编译为本机程序。请在目标系统上安装 [Native AOT 编译工具](https://learn.microsoft.com/zh-cn/dotnet/core/deploying/native-aot/#prerequisites)。例如，在 Windows 上需要 Visual Studio 或生成工具中的“使用 C++ 的桌面开发”工作负载。

在包含 `.csproj` 的目录运行。建议使用空的输出目录，避免把上一次发布留下的文件发给用户。

```sh
dotnet tool restore
dotnet wivaryn build -o publish
```

打开 `publish` 目录，以 `MyWivarynApp` 为例：

| 在哪个系统发布 | 交给用户的文件 |
|---|---|
| Windows | `MyWivarynApp.exe` |
| macOS | 整个 `MyWivarynApp.app`，不要只复制里面的程序 |
| Linux | 原生程序 `MyWivarynApp` 或 `MyWivarynApp.AppImage`，见[格式选择](#linux-publish) |

**有外置资源时不能只复制可执行文件。** 新版模板默认嵌入前端页面、`assets/`、应用图标和配置。若在前端目录放了 `external/`，请保留发布结果中的目录结构。旧模板（如 `0.2.0-preview`）使用外置 `assets/`，也要一起复制。详见[图片和视频的放置方式](browser.md#external-files)。

在可执行文件旁放置完整的 `wivaryn.json` 即可替换内嵌配置，不会逐字段合并。相对路径以配置所在目录为准；同名外部图标优先。升级旧模板时请用空目录验证发布结果，避免旧配置遮盖新默认值。

### Hello Wivaryn 示例发布体积 {#publish-size}

Native AOT 在编译时会裁剪未使用的代码。Wivaryn 还会复用目标系统的 WebView，无需随应用分发浏览器内核。

| 平台 | 发布产物 | 实测大小（约） |
|---|---|---:|
| Windows x64 | `.exe`（.NET 8、Release） | **4.8 MB** |
| Linux x64 | 可执行文件 | **4.0 MB** |
| macOS Arm64 | `.app` 应用包 | **6.3 MB** |

实际体积取决于目标平台、编译配置、项目依赖和嵌入的前端资源。

### 三个构建命令有什么区别？

| 命令 | 用途 |
|---|---|
| `dotnet build` | 编译检查，不生成分发包。 |
| `dotnet wivaryn build` | 推荐用于模板项目。默认发布当前系统和架构的 Release 版本，执行已配置的[前端构建](getting-started.md#vite)，并按平台打包。 |
| `dotnet publish` | 直接使用 .NET 发布，不运行 CLI 配置的前端命令，也不执行 CLI 的 `.app` 或 AppImage 打包。 |

`-o` 指定输出目录。发布当前系统和架构时无需 `-r`。指定其他目标（如 `-r linux-arm64`）仍受 Native AOT 和本机工具链限制，不能仅靠改参数就跨系统发布。

### Linux 发布：ELF 和 AppImage { #linux-publish }

**Linux x64 / ARM64**：默认模板只需执行一次 `dotnet wivaryn build`，即可生成原生 ELF 和便于分发的 AppImage。以 .NET 8、Linux x64 为例：

```text
bin/Release/net8.0/linux-x64/publish/
├── MyWivarynApp
└── MyWivarynApp.AppImage
```

首次生成 AppImage 时，CLI 通过项目的 NuGet 源还原指定版本的 `Wivaryn.Tools.AppImage.linux-x64` 或 `Wivaryn.Tools.AppImage.linux-arm64`，后续复用 NuGet 缓存。使用包源映射时，请允许 `Wivaryn.Tools.AppImage.*`。CLI 校验工具和 Runtime 的 SHA-256 后执行，还原失败时才尝试 `PATH` 中的 `appimagetool`。

若系统工具也不存在，默认构建会警告并保留 ELF，校验或打包失败则中止构建。使用 `dotnet wivaryn build --format elf` 可跳过 AppImage 打包，使用 `dotnet wivaryn build --format appimage` 则必须成功生成 AppImage。

## 目标机器运行依赖 {#runtime}

| 平台 | 运行依赖与说明 |
|---|---|
| Windows x64 | 必须有 Microsoft Edge WebView2 Runtime；若目标机未安装，请从[微软 WebView2 下载页](https://developer.microsoft.com/microsoft-edge/webview2/)下载并安装 |
| macOS Apple Silicon / Intel | 系统 WKWebView；发布 RID 分别为 `osx-arm64` / `osx-x64` |
| Linux x64 / ARM64 | WebKitGTK 4.1；托盘功能还需要 AppIndicator。发行版的软件包名称可能不同 |

在 Ubuntu/Debian 系统上，运行时包通常分别为 `libwebkit2gtk-4.1-0` 和（使用托盘时）`libayatana-appindicator3-1`、`libdbusmenu-gtk3-4`。开发构建还需要对应的开发包、CMake、C++ 编译器和 pkg-config。其他发行版请按包管理器查找 WebKitGTK 4.1、AppIndicator 和 D-Bus 菜单运行时。

发布前，请在目标机器上关闭开发服务后启动应用，检查首页、图片、外置文件和托盘菜单是否正常。Native AOT 应用通常无需另装 .NET Runtime，但仍需要上表中的系统组件。

### Linux 音视频播放（可选） {#linux-media}

WebKitGTK 通过 GStreamer 播放 HTML 音视频。所需插件取决于媒体的封装格式和编码。即使 Firefox 能播放同一个视频，也不能确定 WebKitGTK 有可用的解码器。不播放音视频的应用无需额外安装以下插件。

以 Ubuntu/Debian 上播放 H.264 编码的 MP4 为例。如果应用只显示播放控件、没有画面，可在**运行应用的机器**上安装 MP4 解封装插件和 H.264 软件解码器，并用 `gst-inspect-1.0` 检查：

```sh
sudo apt update
sudo apt install gstreamer1.0-plugins-good gstreamer1.0-libav gstreamer1.0-tools
gst-inspect-1.0 qtdemux
gst-inspect-1.0 avdec_h264
```

`gstreamer1.0-tools` 仅用于诊断。两条检查命令都能显示插件信息后，完全退出并重新启动应用。若仍无画面，先确认应用能访问媒体地址（`Standalone` 示例使用 MDN 在线资源），再检查视频实际编码和显卡渲染环境。

## 平台能力摘要

| 功能 | Windows | macOS | Linux |
|---|---:|---:|---:|
| 独立 `BrowserView` | 支持 | 支持 | 支持 |
| 加载在线网页 | 支持 | 支持 | 支持 |
| 加载本地 HTML | 支持 | 支持 | 支持 |
| [内嵌站点](browser.md#embedded-site) | 支持 | 支持 | 支持 |
| [JavaScript 与 C# 双向通信](browser.md#messages) | 支持 | 支持 | 支持 |
| [LocalApplication 命令白名单](local-app.md) | 支持 | 不支持 | 不支持 |
| 系统托盘 | 支持 | 支持 | 支持（需 AppIndicator） |
| 托盘双击事件 | 支持 | 不支持 | 不支持 |
| 自定义标题栏 / 基本窗口控制 | 支持 | 支持 | 支持（取决于窗口管理器） |
| WebView 后端 | WebView2 | WKWebView | WebKitGTK 4.1 |

该表反映当前仓库代码中的能力约束，不代表所有组合均已在真实桌面环境验证。

## 常见问题排查

### Windows 提示 WebView2 Runtime 缺失

浏览器初始化失败时，Wivaryn 框架会显示系统提示框。请从[微软 WebView2 下载页](https://developer.microsoft.com/microsoft-edge/webview2/)下载并安装 Microsoft Edge WebView2 Runtime，然后重新启动应用。NativeAOT 不会把 WebView2 Runtime 一起打包进程序。

### macOS 无法创建 WKWebView

macOS 使用系统自带的 WKWebView，无需单独安装浏览器运行时。若系统 WebView 创建失败，Wivaryn 会尝试显示系统提示框；请检查 macOS 版本及系统组件状态。

### Linux 无法创建 WebView

确认系统安装了 WebKitGTK 4.1 运行时，并使用支持的 Linux x64 或 ARM64 环境。Wivaryn 会尝试通过 `zenity` 或 `kdialog` 显示系统提示框；若两者均不可用，错误会写入标准错误输出。托盘初始化失败时，另外检查 AppIndicator 运行时和桌面 shell 支持情况。

### `PlatformNotSupportedException`

检查所调用的 API 是否有限定平台。例如 `LocalApplication` 当前只支持 Windows；自定义标题栏和基本窗口管理要求独立窗口及相应平台的新版原生桥接。可先检查 `SupportsLocalApplications`、`SupportsWindowManagement` 等能力属性。

### `InvalidOperationException` 提示线程不正确

`BrowserView` 和 `TrayIcon` 都与创建它们的 UI 线程相关联。不要从后台线程直接访问窗口、导航或更新托盘菜单；通过 `InvokeAsync`、`PostMessage` 或 `SendMessageAsync` 将工作排入 UI 线程。

### NativeAOT 发布时报缺少本机工具

NativeAOT 发布需要本机平台对应的 C/C++ 工具链。先确认已安装目标 .NET SDK 和受支持的编译工具，再按错误信息补齐依赖。交叉编译不同操作系统通常不如在目标系统上发布可靠。
