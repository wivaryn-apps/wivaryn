<div align="center">
  <img src="https://raw.githubusercontent.com/wivaryn-apps/wivaryn/main/docs/images/cover.png" alt="Wivaryn 跨平台 Web 桌面应用横幅" width="100%">
  <h1><a href="https://wivaryn-apps.github.io/wivaryn/">Wivaryn</a></h1>
</div>

[![NuGet downloads](https://img.shields.io/nuget/dt/wivaryn?label=NuGet%20downloads)](https://www.nuget.org/packages/wivaryn)

用 **HTML、CSS 和 JavaScript 写界面，用 C# 处理业务和系统托盘**。Wivaryn 支持 Windows、macOS 和 Linux。

**Hello Wivaryn 示例原生编译后，三个平台的发布体积都只有几 MB。** 默认模板通过 Native AOT 裁剪未使用的代码，并复用系统 WebView，无需随应用打包 Chromium。

| 平台 | 发布产物 | 实测大小（约） |
|---|---|---:|
| Windows x64 | `.exe`（.NET 8、Release） | **4.8 MB** |
| Linux x64 | 可执行文件 | **4.0 MB** |
| macOS Arm64 | `.app` 应用包 | **6.3 MB** |

实际体积随目标平台、编译配置、依赖和前端资源而变。

项目地址：[GitHub](https://github.com/wivaryn-apps/wivaryn) · [AtomGit](https://atomgit.com/wivaryn-apps/wivaryn) · [Gitee](https://gitee.com/wivaryn-apps/wivaryn)

相关项目：[WPFDevelopers（Windows 客户端开发）](https://github.com/WPFDevelopersOrg/WPFDevelopers) · [WPFDevelopers.Avalonia（跨平台原生开发）](https://github.com/WPFDevelopersOrg/WPFDevelopers.Avalonia)

[快速开始](https://wivaryn-apps.github.io/wivaryn/getting-started/) · [接入 Vite](https://wivaryn-apps.github.io/wivaryn/getting-started/#vite) · [网页与 C# 通信](https://wivaryn-apps.github.io/wivaryn/browser/) · [发布指南](https://wivaryn-apps.github.io/wivaryn/deployment/#publish)

## 运行第一个应用

不用克隆仓库，也不用安装 Node.js。先安装 [.NET SDK](https://dotnet.microsoft.com/download/dotnet)（8、9、10 或 11），运行 `dotnet --version` 查看版本。Windows 需要 [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)，macOS 自带 WKWebView，Linux 需要 [WebKitGTK 和托盘依赖](https://wivaryn-apps.github.io/wivaryn/deployment/#runtime)。

**Linux 音视频播放**：WebKitGTK 使用系统的 GStreamer。应用需要播放 H.264 视频时，目标机器可能还需要安装解码插件。参见 [Ubuntu/Debian 安装与排查步骤](https://wivaryn-apps.github.io/wivaryn/deployment/#linux-media)。

**1. 安装模板。** 根据 SDK 版本只运行一条命令，以下命令包含预览版：

| SDK 版本 | 安装命令 |
|---|---|
| 9.0.200 及以上（含 10、11） | `dotnet new install "Wivaryn@*-*"` |
| 8 或更早的 9.0 SDK | `dotnet new install "Wivaryn::*-*"` |

**2. 创建并运行。** 在准备存放项目的目录打开终端。如果提示是否还原项目工具，选择允许。

```sh
dotnet new wivaryn -n MyWivarynApp -o MyWivarynApp
cd MyWivarynApp
dotnet run
```

看到 **Hello Wivaryn** 桌面窗口就说明运行成功。关闭窗口后如果应用仍在托盘中，从托盘菜单选择 **Quit** 退出。

**3. 修改界面。** 把 `wwwroot/index.html` 中的 `Hello Wivaryn` 改成自己的标题，再运行 `dotnet run`。窗口标题和尺寸在 `wivaryn.json` 中设置，C# 入口是 `src/Program.cs`。

## 开发与发布

在包含 `.csproj` 的项目目录运行以下命令。第一次使用 [Wivaryn CLI](https://www.nuget.org/packages/Wivaryn.Cli) 或刚从其他电脑检出项目时，先执行 `dotnet tool restore`。

**单独安装 CLI：** 在已有项目目录运行以下命令。项目已有 `.config/dotnet-tools.json` 时跳过第一条；若清单已包含 `Wivaryn.Cli`，只需运行 `dotnet tool restore`。

```sh
dotnet new tool-manifest
dotnet tool install Wivaryn.Cli --local --prerelease
dotnet wivaryn --version
```

这只安装命令行工具，不会安装模板或添加应用包。全局安装和更新方法见[单独安装 CLI](https://wivaryn-apps.github.io/wivaryn/getting-started/#install-cli)。

| 想做什么 | 命令 |
|---|---|
| 开发时监听文件变化 | `dotnet wivaryn dev`，按 `Ctrl+C` 停止 |
| 发布到项目下的 `publish` 目录 | `dotnet wivaryn build -o publish` |
| 查看当前工具支持的选项 | `dotnet wivaryn dev --help` |

**`dotnet build` 只编译，不是发布命令。** 首次发布前请安装 [Native AOT 编译工具](https://learn.microsoft.com/zh-cn/dotnet/core/deploying/native-aot/#prerequisites)。在目标系统上发布：Windows 找 `MyWivarynApp.exe`，macOS 找 `MyWivarynApp.app`，Linux 找 `MyWivarynApp` 或 `.AppImage`。如果有外置资源，请一起分发。

已有 .NET 项目只想添加窗口？运行 `dotnet add package Wivaryn --prerelease`，再按[浏览器窗口示例](https://wivaryn-apps.github.io/wivaryn/browser/)编写入口。这不会生成模板文件。

## 显示原生消息框

跨平台原生消息框由 `NativeMessageBox` 提供。浏览器后端无法初始化时，框架会自动显示错误提示；Linux 桌面提示依赖 `zenity` 或 `kdialog`，无可用图形提示工具时错误会写入标准错误输出。

```csharp
NativeMessageBox.Show(
    "操作无法完成。",
    "提示",
    NativeMessageBoxIcon.Warning);
```

需要让消息框归属于主窗口时，在窗口创建线程传入独立的 `BrowserView`：

```csharp
NativeMessageBox.Show(browser, "操作无法完成。", "提示", NativeMessageBoxIcon.Warning);
```

此重载使用原生窗口模态提示（macOS 为窗口 sheet），需要更新后的原生桥接库；无 owner 的重载仍可在浏览器启动失败时使用。Linux 的有 owner 消息框使用 GTK，无需 `zenity` 或 `kdialog`。

## 外部链接

默认情况下，点击 HTTP/HTTPS 链接会交给系统默认浏览器打开。若希望在当前 WebView 中打开，可将 `BrowserOptions.OpenExternalLinksInBrowser` 设为 `false`：

```csharp
using var browser = new BrowserView(new BrowserOptions
{
    Title = "My app",
    OpenExternalLinksInBrowser = false,
    EnableDefaultContextMenu = false
});
```

此选项只处理用户点击的 HTTP/HTTPS 链接，不会影响应用主动调用 `Navigate` 的导航。通过 `LoadApplication` 加载的本地应用仍遵守其导航策略，不会因该选项放开外部导航。

## 示例

示例源码位于 [`samples`](https://github.com/wivaryn-apps/wivaryn/tree/main/samples)，模板项目位于 [`templates/wivaryn`](https://github.com/wivaryn-apps/wivaryn/tree/main/templates/wivaryn)：

仓库示例和新模板的 Debug 构建默认启用开发者工具。Windows 可按 `F12` 或 `Ctrl+Shift+I`；Linux 可按 `Ctrl+Shift+I`；macOS 13.3 或更高版本可使用 Safari 的“开发”菜单，`dev` 和 `build -devtools` 中还可按 `Command+Option+I`。macOS 快捷键使用私有 API；启用 `-devtools` 的 macOS 构建不适用于 Mac App Store。详细步骤见[开发者工具文档](https://wivaryn-apps.github.io/wivaryn/browser/#developer-tools)。

| 示例 | 内容 |
|---|---|
| [OnlineDocs](https://github.com/wivaryn-apps/wivaryn/blob/main/samples/OnlineDocs/src/Program.cs) | 在原生窗口中加载在线 Wivaryn 使用文档 |
| [Standalone](https://github.com/wivaryn-apps/wivaryn/blob/main/samples/Standalone/src/Program.cs) | Web 页面、音视频及 C# / JavaScript 消息通信 |
| [TrayDemo](https://github.com/wivaryn-apps/wivaryn/blob/main/samples/TrayDemo/src/Program.cs) | Web 窗口、系统托盘、菜单和事件（关闭窗口后可从托盘菜单退出） |
| [NativeMessageBoxDemo](https://github.com/wivaryn-apps/wivaryn/blob/main/samples/NativeMessageBoxDemo/src/Program.cs) | 原生警告框、应用图标和系统托盘 |
| [WivarynTemplate](https://github.com/wivaryn-apps/wivaryn/blob/main/templates/wivaryn/WivarynTemplate.csproj) | 模板项目，展示嵌入的网页和 Logo |
| [CustomWindow](https://github.com/wivaryn-apps/wivaryn/blob/main/samples/CustomWindow/src/Program.cs) | 跨平台自定义标题栏、HTML 窗口按钮和 JS 状态查询（仅界面演示） |
| [NavigationDemo](https://github.com/wivaryn-apps/wivaryn/blob/main/samples/NavigationDemo/src/Program.cs) | 固定侧边菜单、iframe 多页切换、页面状态保留和 C# 消息转发 |

### 界面截图

**模板应用 · macOS**

![macOS 上的 Wivaryn 模板应用](https://raw.githubusercontent.com/wivaryn-apps/wivaryn/main/docs/images/macos.png)

**模板应用 · Linux**

![Linux 上的 Wivaryn 模板应用](https://raw.githubusercontent.com/wivaryn-apps/wivaryn/main/docs/images/Linux.png)

**OnlineDocs · Windows**

![OnlineDocs 在窗口中显示在线文档](https://raw.githubusercontent.com/wivaryn-apps/wivaryn/main/docs/images/OnlineWebpage.png)

**Standalone**

![Standalone 示例截图](https://raw.githubusercontent.com/wivaryn-apps/wivaryn/main/docs/images/Standalone.png)

**TrayDemo**

![TrayDemo 示例截图](https://raw.githubusercontent.com/wivaryn-apps/wivaryn/main/docs/images/TrayDemo.png)

**NativeMessageBoxDemo**

关闭窗口后隐藏到托盘，左键单击托盘图标可还原窗口；也可使用托盘菜单显示窗口或退出。

![Ubuntu 上的原生消息框](https://raw.githubusercontent.com/wivaryn-apps/wivaryn/main/docs/images/ubuntu-MessageBox.png)

![Ubuntu 上的 NativeMessageBoxDemo 托盘图标](https://raw.githubusercontent.com/wivaryn-apps/wivaryn/main/docs/images/ubuntu-TrayIcon.png)

![macOS 上的 NativeMessageBoxDemo 托盘图标](https://raw.githubusercontent.com/wivaryn-apps/wivaryn/main/docs/images/MacOS-TrayIcon.png)

**CustomWindow**

![CustomWindow 示例截图](https://raw.githubusercontent.com/wivaryn-apps/wivaryn/main/docs/images/CustomWindow.png)

### 从源码运行示例

以下命令仅适用于已克隆仓库的开发者。请在仓库根目录运行，不是在刚创建的应用目录运行。

`OnlineDocs`、`Standalone`、`TrayDemo` 和 `CustomWindow` 从 NuGet 获取原生库。`NativeMessageBoxDemo` 在 Linux 上会自动构建原生库；Windows 和 macOS 需要先构建，Windows 可运行 `.\scripts\build-native.ps1`。

Linux 自动构建需要 CMake、C++ 编译器、pkg-config 和 WebKitGTK/AppIndicator 开发包。Ubuntu/Debian 可安装：

```bash
sudo apt install cmake g++ pkg-config libwebkit2gtk-4.1-dev libgtk-3-dev libayatana-appindicator3-dev libdbusmenu-gtk3-dev
```

虚拟机中的 DRI/EGL 警告与原生消息框无关。

任选一个示例运行：

```sh
dotnet run --project samples/OnlineDocs
dotnet run --project samples/Standalone
dotnet run --project samples/TrayDemo
dotnet run --project samples/NativeMessageBoxDemo
dotnet run --project samples/CustomWindow
```

`CustomWindow` 的[标题栏](samples/CustomWindow/wwwroot/index.html)使用 `data-wivaryn-drag` 和 `data-wivaryn-action`，通过 [JS](samples/CustomWindow/wwwroot/js/app.js) 查询最大化状态。拖动、双击、最小化、最大化和关闭支持三个桌面平台。Windows 还演示了右键系统菜单和八方向缩放。

`NavigationDemo` 使用本地源码和支持内嵌站点的原生桥接库。要用本地桥接运行这两个示例，Windows 下在仓库根目录运行：

```powershell
.\scripts\build-native.ps1
dotnet run --project .\samples\CustomWindow -p:WivarynUseLocalSource=true
dotnet run --project .\samples\NavigationDemo -p:WivarynUseLocalSource=true
```

在工作台写下草稿，切换到系统设置并点击“获取运行环境”，再返回工作台。外层页面不刷新，每个子页首次打开时才创建 iframe，草稿会保留到窗口关闭或页面刷新。HTML、CSS 和 JavaScript 均嵌入程序，不需要启动本地服务器。

## 基于 Wivaryn 的应用

[DeepSeek Harness GUI](https://github.com/yanjinhuagood/deepseek-harness-gui) 是使用 Wivaryn 和系统 WebView2 的非官方 Windows 桌面客户端。

![DeepSeek Harness GUI Windows 运行效果](https://raw.githubusercontent.com/yanjinhuagood/deepseek-harness-gui/main/screenshots/win.png)

![DeepSeek Harness GUI 界面](https://raw.githubusercontent.com/yanjinhuagood/deepseek-harness-gui/main/screenshots/win-dsh.png)
