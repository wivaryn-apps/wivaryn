<div align="center">
  <img src="https://raw.githubusercontent.com/wivaryn-apps/wivaryn/main/Logo.png" alt="Wivaryn logo" width="160">
  <h1><a href="https://wivaryn-apps.github.io/wivaryn/">Wivaryn</a></h1>
</div>

[![NuGet downloads](https://img.shields.io/nuget/dt/wivaryn?label=NuGet%20downloads)](https://www.nuget.org/packages/wivaryn)

`Wivaryn` 是面向 .NET 8、9、10、11 的跨平台 Web 桌面应用框架。它使用系统自带的 WebView，在原生窗口中运行 HTML、CSS 和 JavaScript，并提供托盘图标以及 C# 与网页之间的消息通信。

项目地址：[GitHub](https://github.com/wivaryn-apps/wivaryn) · [AtomGit](https://atomgit.com/wivaryn-apps/wivaryn) · [Gitee](https://gitee.com/wivaryn-apps/wivaryn)

相关项目：[WPFDevelopers（Windows 客户端开发）](https://github.com/WPFDevelopersOrg/WPFDevelopers) · [WPFDevelopers.Avalonia（跨平台原生开发）](https://github.com/WPFDevelopersOrg/WPFDevelopers.Avalonia)

详细使用教程：[Wivaryn 文档](https://wivaryn-apps.github.io/wivaryn/)

| 平台 | WebView |
|---|---|
| Windows | WebView2 |
| macOS | WKWebView |
| Linux | WebKitGTK 4.1 |

## 安装模板

安装最新模板（包含预览版）并创建默认的 .NET 8 项目：

```powershell
dotnet new install 'Wivaryn::*-*'
dotnet new wivaryn -n MyWivarynApp -o .\MyWivarynApp
```

`-n` 用于指定生成的项目名称，`-o` 用于指定输出目录；请将 `MyWivarynApp` 替换为自己的项目名称。

Linux 和 macOS 使用 bash/zsh 时，命令如下：

```bash
dotnet new install 'Wivaryn::*-*'
dotnet new wivaryn -n MyWivarynApp -o MyWivarynApp
```

`MyWivarynApp` 和 `./MyWivarynApp` 都表示当前目录下的普通目录。bash/zsh 中不要使用未加引号的 `.\MyWivarynApp`，否则可能创建隐藏目录 `.MyWivarynApp`；可用 `ls -a` 查看。

已有项目可以在项目目录中添加或更新到最新兼容版本（包含预览版）：

```powershell
dotnet add package Wivaryn --prerelease
```

该命令会将选中的版本写入项目文件；后续更新需要重新运行命令。

模板默认目标框架为 .NET 8。要使用 .NET 9、10 或 11，创建时用 `--framework` 选择，并安装相应版本的 .NET SDK：

```powershell
dotnet new wivaryn -n MyWivarynApp -o .\MyWivarynApp --framework net9.0
dotnet new wivaryn -n MyWivarynApp -o .\MyWivarynApp --framework net10.0
dotnet new wivaryn -n MyWivarynApp -o .\MyWivarynApp --framework net11.0
```

Linux/macOS 下同样可以使用 `--framework`，例如：

```bash
dotnet new wivaryn -n MyWivarynApp -o MyWivarynApp --framework net9.0
dotnet new wivaryn -n MyWivarynApp -o MyWivarynApp --framework net10.0
dotnet new wivaryn -n MyWivarynApp -o MyWivarynApp --framework net11.0
```

进入项目目录后，可直接运行或编译：

```powershell
cd .\MyWivarynApp
dotnet run -- --smoke-test
dotnet build -c Release
```

Linux/macOS 下：

```bash
cd ./MyWivarynApp
dotnet run -- --smoke-test
dotnet build -c Release
```

`build` 是常规编译，不会生成单文件。模板已启用 NativeAOT；在对应目标操作系统上执行下列命令，按目标架构选择 RID。每条命令发布一个可执行文件。

```powershell
# Windows x64
dotnet publish .\MyWivarynApp.csproj -c Release -r win-x64 -o .\publish\win-x64
```

```bash
# Linux x64
dotnet publish ./MyWivarynApp.csproj -c Release -r linux-x64 -o ./publish/linux-x64

# Linux ARM64
dotnet publish ./MyWivarynApp.csproj -c Release -r linux-arm64 -o ./publish/linux-arm64

# macOS Apple Silicon
dotnet publish ./MyWivarynApp.csproj -c Release -r osx-arm64 -o ./publish/osx-arm64

# macOS Intel
dotnet publish ./MyWivarynApp.csproj -c Release -r osx-x64 -o ./publish/osx-x64
```

Windows 目标机必须有 Microsoft Edge WebView2 Runtime；macOS 使用系统自带的 WKWebView，无需额外安装；Linux 运行前需安装 WebKitGTK 4.1，使用系统托盘时还需要 AppIndicator 运行时。

Ubuntu 上若出现 `/snap/core20/.../libpthread.so.0` 与 `GLIBC_PRIVATE` 错误，说明 WebKit 子进程加载了不兼容的 Snap 库；虚拟机中还可能出现 DRI2/DRI3 渲染警告。处理步骤见[Linux / Ubuntu 启动排障](docs/getting-started.md#linux-ubuntu-startup)。

## 命令行工具

创建项目时，确认安装 Wivaryn CLI。安装后，在项目目录运行 `dotnet wivaryn dev` 启动开发，或运行 `dotnet wivaryn build` 发布应用。Visual Studio 用户也可以直接按 F5 运行，不需要安装 CLI。手动安装和更新方法见[快速开始](docs/getting-started.md#command-line-tools)。

```powershell
dotnet wivaryn dev
dotnet wivaryn build
```

`dev` 调用 `dotnet watch run`；`build` 调用 `dotnet publish -c Release`，并默认使用模板项目配置的当前平台 RID，生成 NativeAOT 单文件。可显式传入 `-r` 选择目标 RID 和 `-o` 指定输出目录。部署到 Test、UAT 或 Prod 环境时使用 `build`。新模板的 Debug 构建默认启用开发者工具，Release 默认关闭；需要时可用 `dotnet wivaryn build -devtools` 显式启用。该 macOS 构建包含使用 WebKit 私有 API 的快捷键 helper，不适用于 Mac App Store。工具需要 .NET 8 运行时以及与项目匹配的 .NET SDK。

跨平台原生消息框由 `NativeMessageBox` 提供。浏览器后端无法初始化时，框架会自动显示错误提示；Linux 桌面提示依赖 `zenity` 或 `kdialog`，无可用图形提示工具时错误会写入标准错误输出。

```csharp
NativeMessageBox.Show(
    "操作无法完成。",
    "提示",
    NativeMessageBoxIcon.Warning);
```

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
| [OnlineDocs](https://github.com/wivaryn-apps/wivaryn/blob/main/samples/OnlineDocs/Program.cs) | 在原生窗口中加载在线 Wivaryn 使用文档 |
| [Standalone](https://github.com/wivaryn-apps/wivaryn/blob/main/samples/Standalone/Program.cs) | Web 页面、音视频及 C# / JavaScript 消息通信 |
| [TrayDemo](https://github.com/wivaryn-apps/wivaryn/blob/main/samples/TrayDemo/Program.cs) | Web 窗口、系统托盘、菜单和事件（关闭窗口后可从托盘菜单退出） |
| [WivarynDemo](https://github.com/wivaryn-apps/wivaryn/blob/main/templates/wivaryn/WivarynDemo.csproj) | 模板项目，展示嵌入的网页和 Logo |
| [CustomWindow](https://github.com/wivaryn-apps/wivaryn/blob/main/samples/CustomWindow/Program.cs) | 自定义标题栏、窗口控制及桌面客户端界面（Windows，仅界面演示） |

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

**CustomWindow**

![CustomWindow 示例截图](https://raw.githubusercontent.com/wivaryn-apps/wivaryn/main/docs/images/CustomWindow.png)

示例项目通过 NuGet 包 `Wivaryn` 引用库及原生桥接资产，仓库内的版本由 `Directory.Build.props` 统一指定。新包发布后，不需要先在仓库中构建桥接库；版本尚未发布时，需要配置包含该版本的本地包源。

然后运行示例：

```powershell
dotnet run --project .\samples\OnlineDocs\OnlineDocs.csproj
dotnet run --project .\samples\Standalone\Standalone.csproj
dotnet run --project .\samples\TrayDemo\TrayDemo.csproj
dotnet run --project .\templates\wivaryn\WivarynDemo.csproj
dotnet run --project .\samples\CustomWindow\CustomWindow.csproj
```

Linux/macOS 可运行跨平台的 `OnlineDocs`、`Standalone`、`TrayDemo` 示例和模板项目：

```bash
dotnet run --project ./samples/OnlineDocs/OnlineDocs.csproj
dotnet run --project ./samples/Standalone/Standalone.csproj
dotnet run --project ./samples/TrayDemo/TrayDemo.csproj
dotnet run --project ./templates/wivaryn/WivarynDemo.csproj
```

Windows 目标机必须有 Microsoft Edge WebView2 Runtime；若未安装，请从[微软 WebView2 下载页](https://developer.microsoft.com/microsoft-edge/webview2/)下载并安装。Windows、macOS 和 Linux 均已经过运行验证。GitHub Actions 会构建 Windows x64、macOS x64/arm64 和 Linux x64/arm64 原生桥接库，并检查 NuGet 包中的平台资产；其中 macOS 使用 macOS 15 构建，Linux 使用 Ubuntu 24.04 构建。这些构建环境并非兼容系统版本的完整列表，分发前仍应在目标系统上验证。

## 基于 Wivaryn 的应用

[DeepSeek Harness GUI](https://github.com/yanjinhuagood/deepseek-harness-gui) 是使用 Wivaryn 和系统 WebView2 的非官方 Windows 桌面客户端。

![DeepSeek Harness GUI Windows 运行效果](https://raw.githubusercontent.com/yanjinhuagood/deepseek-harness-gui/main/screenshots/win.png)

![DeepSeek Harness GUI 界面](https://raw.githubusercontent.com/yanjinhuagood/deepseek-harness-gui/main/screenshots/win-dsh.png)
