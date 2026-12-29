<div class="home-hero" markdown>
<div class="hero-copy" markdown>

<span class="hero-eyebrow">.NET × WEB × DESKTOP</span>

# 用 C# 和 Web 技术构建桌面应用

用熟悉的 Web 技术写界面，用 C# 处理业务逻辑。一套代码，支持 Windows、macOS 和 Linux。

[快速开始](getting-started.md){ .md-button .md-button--primary }
[查看 GitHub](https://github.com/wivaryn-apps/wivaryn){ .md-button }

</div>
<div class="hero-logo">
  <img src="images/logo.png" alt="Wivaryn Logo" width="220" height="220">
</div>
</div>

## 为什么选择 Wivaryn？

<div class="grid cards home-features" markdown>

- **轻量发布**

    默认模板使用 Native AOT，复用系统 WebView，无需打包浏览器内核。Hello Wivaryn 示例的[发布体积约 4 MB 起](deployment.md#publish-size)。

- **前端自由**

    从一个 HTML 页面开始，无需 Node.js。也可以通过 [Vite](getting-started.md#vite) 接入已有的 Vue 或 React 项目。

- **跨平台**

    共用一套 C# 代码和前端资源，分别为 Windows、macOS 和 Linux [构建桌面应用](deployment.md#publish)。

- **原生能力**

    用 C# 管理窗口和系统托盘、显示原生对话框，并与页面中的 [JavaScript 双向通信](browser.md#messages)。

</div>

## 认识 Wivaryn

通过这段短片了解 Wivaryn 的跨平台、双向通信和原生发布能力。

<video class="home-video" controls preload="none" playsinline poster="images/wivaryn-prism-poster.jpg" aria-label="Wivaryn 介绍视频">
  <source src="videos/wivaryn-prism.mp4" type="video/mp4">
  您的浏览器不支持视频播放。<a href="videos/wivaryn-prism.mp4">下载视频</a>
</video>

## 按目标查阅

<div class="grid cards" markdown>

- **从零开始**

    ---

    安装模板、准备运行环境，创建第一个 Wivaryn 应用。

    [阅读快速开始 →](getting-started.md)

- **窗口与通信**

    ---

    加载网页、配置窗口，了解 C# 与 JavaScript 如何交互。

    [了解浏览器窗口 →](browser.md)

- **窗口大小与自定义标题栏**

    ---

    设置窗口初始大小，了解跨平台窗口控制与自定义标题栏。

    [查看窗口指南 →](window.md)

- **打包本地网页**

    ---

    把页面、样式和图片打包进应用，让视频等大文件可以单独替换。

    [了解内嵌站点 →](browser.md#embedded-site)

- **网页调用 C#**

    ---

    从网页按钮发送消息，在 C# 中处理，再把结果显示到页面。

    [跨平台消息示例](browser.md#messages) · [命令白名单（仅 Windows）](local-app.md)

- **构建与分发**

    ---

    使用系统托盘，了解 NativeAOT 发布、平台依赖与排错。

    [查看发布指南 →](deployment.md#publish)

</div>

## 系统 WebView

| 操作系统 | 使用的 WebView | 当前注意事项 |
|---|---|---|
| Windows | Microsoft Edge WebView2 | 目标机器必须有 WebView2 Runtime；若未安装，可从[微软下载页](https://developer.microsoft.com/microsoft-edge/webview2/)下载并安装 |
| macOS | WKWebView | 使用系统提供的 WebView，无需额外安装 |
| Linux | WebKitGTK 4.1 | 需要安装 WebKitGTK 4.1；托盘功能还需要 AppIndicator |

查看[各平台的运行依赖](deployment.md#runtime)。三个桌面平台的独立窗口均支持自定义标题栏，`LocalApplication` 命令目前仅支持 Windows。

## 示例代码 {#samples}

仓库的 [samples](https://github.com/wivaryn-apps/wivaryn/tree/main/samples) 目录包含可运行示例，另有 [模板项目](https://github.com/wivaryn-apps/wivaryn/tree/main/templates/wivaryn)：

| 示例 | 适合了解 |
|---|---|
| [OnlineDocs](https://github.com/wivaryn-apps/wivaryn/blob/main/samples/OnlineDocs/src/Program.cs) | 在窗口中加载在线文档和本地加载提示 |
| [Standalone](https://github.com/wivaryn-apps/wivaryn/blob/main/samples/Standalone/src/Program.cs) | 独立 WebView、HTML、音视频及双向消息 |
| [TrayDemo](https://github.com/wivaryn-apps/wivaryn/blob/main/samples/TrayDemo/src/Program.cs) | 系统托盘、菜单及托盘生命周期 |
| [NativeMessageBoxDemo](https://github.com/wivaryn-apps/wivaryn/blob/main/samples/NativeMessageBoxDemo/src/Program.cs) | 原生警告框、各平台图标及系统托盘 |
| [WivarynTemplate](https://github.com/wivaryn-apps/wivaryn/blob/main/templates/wivaryn/WivarynTemplate.csproj) | 模板项目、嵌入式网页及 Logo |
| [CustomWindow](https://github.com/wivaryn-apps/wivaryn/blob/main/samples/CustomWindow/src/Program.cs) | 跨平台 HTML 自定义标题栏和 JS 窗口状态查询 |
| [NavigationDemo](https://github.com/wivaryn-apps/wivaryn/blob/main/samples/NavigationDemo/src/Program.cs) | 固定菜单切换内嵌 iframe，保留子页状态并通过父页面与 C# 通信（需构建本地原生库） |

## 界面展示

<div class="grid cards screenshot-gallery" markdown>

- **模板应用 · macOS**

    ![macOS 上的 Wivaryn 模板应用](images/macos.png)

    模板应用在 macOS 中的运行画面。

- **模板应用 · Linux**

    ![Linux 桌面中的 Wivaryn 模板应用](images/Linux.png)

    模板应用在 Linux 桌面中的运行画面。

- **开发者工具 · Linux**

    ![Linux 上的 WebKit 开发者工具](images/linux-devtools.png)

    Linux 上的 WebKit 开发者工具。

- **开发者工具 · macOS**

    ![macOS 上的 WebKit 开发者工具](images/MacOS-devtools.png)

    macOS 上的 WebKit 开发者工具。

- **原生消息框 · Ubuntu**

    ![Ubuntu 上的原生消息框](images/ubuntu-MessageBox.png)

    NativeMessageBoxDemo 的原生消息框。

- **托盘图标 · Ubuntu**

    ![Ubuntu 上的托盘菜单](images/ubuntu-TrayIcon.png)

    Ubuntu 上的系统托盘菜单。

- **原生消息框与托盘图标 · macOS**

    ![macOS 上的原生消息框和托盘图标](images/MacOS-TrayIcon.png)

    NativeMessageBoxDemo 在 macOS 上的消息框和菜单栏托盘图标。

- **OnlineDocs · Windows**

    ![OnlineDocs 示例在窗口中显示在线文档](images/OnlineWebpage.png)

    在原生窗口中浏览在线 Wivaryn 使用文档。

- **Standalone**

    ![Standalone 示例的音视频播放界面](images/Standalone.png)

    独立 WebView 的音视频播放示例。

- **TrayDemo**

    ![TrayDemo 示例的窗口与系统托盘菜单](images/TrayDemo.png)

    原生窗口与系统托盘菜单。

- **CustomWindow · Windows / macOS / Linux**

    ![CustomWindow 示例的自定义窗口界面](images/CustomWindow.png)

    自定义标题栏和桌面客户端界面，仅作界面演示。

</div>

## 基于 Wivaryn 的应用

[DeepSeek Harness GUI](https://github.com/yanjinhuagood/deepseek-harness-gui) 是使用 Wivaryn 和系统 WebView2 的非官方 Windows 桌面客户端。

<div class="grid cards screenshot-gallery" markdown>

- **Windows 运行效果**

    ![DeepSeek Harness GUI Windows 运行效果](https://raw.githubusercontent.com/yanjinhuagood/deepseek-harness-gui/main/screenshots/win.png)

- **DeepSeek Harness 界面**

    ![DeepSeek Harness GUI 界面](https://raw.githubusercontent.com/yanjinhuagood/deepseek-harness-gui/main/screenshots/win-dsh.png)

</div>

## 相关链接

- [GitHub 仓库](https://github.com/wivaryn-apps/wivaryn)
- [AtomGit 仓库](https://atomgit.com/wivaryn-apps/wivaryn)
- [Gitee 仓库](https://gitee.com/wivaryn-apps/wivaryn)
- [NuGet 包](https://www.nuget.org/packages/Wivaryn)
- [README 快速介绍](https://github.com/wivaryn-apps/wivaryn#readme)
- [WPFDevelopers（Windows 客户端开发）](https://github.com/WPFDevelopersOrg/WPFDevelopers)
- [WPFDevelopers.Avalonia（跨平台原生开发）](https://github.com/WPFDevelopersOrg/WPFDevelopers.Avalonia)
