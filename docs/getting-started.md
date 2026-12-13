# 快速开始

本页将从安装项目模板开始，创建并运行第一个 Wivaryn 应用。

## 1. 准备环境

需要安装：

- .NET SDK 8、9、10 或 11（根据项目目标框架选择）。
- Windows：需要 Microsoft Edge WebView2 Runtime。大多数 Windows 10/11 设备已安装；如果目标机没有，请从 [微软 WebView2 下载页](https://developer.microsoft.com/microsoft-edge/webview2/)下载并安装。
- Linux：WebKitGTK 4.1；使用系统托盘时还需要 AppIndicator 运行时。
- macOS：系统自带 WKWebView。

Windows 上创建 WebView 的线程必须是 STA 线程；模板已在 `Main` 上标记 `[STAThread]`。如果手动创建入口点，也要保留此特性。

## 2. 安装模板并创建项目

以下命令安装最新模板包，包括预览版：

```powershell
dotnet new install 'Wivaryn::*-*'
dotnet new wivaryn -n MyWivarynApp -o .\MyWivarynApp
```

`-n` 用于指定生成的项目名称，`-o` 用于指定输出目录；请将 `MyWivarynApp` 替换为自己的项目名称。

默认目标框架为 .NET 8。要使用其他受支持框架，指定 `--framework`，并确认已安装相应 SDK：

```powershell
dotnet new wivaryn -n MyWivarynApp -o .\MyWivarynApp --framework net9.0
dotnet new wivaryn -n MyWivarynApp -o .\MyWivarynApp --framework net10.0
dotnet new wivaryn -n MyWivarynApp -o .\MyWivarynApp --framework net11.0
```

Linux 和 macOS 的 bash/zsh 命令使用正斜杠路径：

```bash
dotnet new install 'Wivaryn::*-*'
dotnet new wivaryn -n MyWivarynApp -o ./MyWivarynApp --framework net10.0
```

已有项目可在项目目录中添加或更新到最新兼容版本（包含预览版）：

```powershell
dotnet add package Wivaryn --prerelease
```

命令会将选中的版本写入项目文件；后续更新需要重新运行命令。

进入项目目录并启动：

```powershell
cd .\MyWivarynApp
dotnet run
```

在 Linux/macOS 上：

```bash
cd ./MyWivarynApp
dotnet run
```

模板创建的项目会将前端文件作为程序集资源嵌入，并配置为 NativeAOT 应用。修改网页后重新运行即可验证界面。

### 使用命令行工具

新模板包含项目本地 `Wivaryn.Cli` 工具清单。两个包发布到 NuGet 后，创建项目时确认运行 `dotnet tool restore` 即可恢复工具；若拒绝或恢复失败，项目仍会生成，请在项目目录手动运行 `dotnet tool restore`。工具需要 .NET 8 运行时及项目所需 SDK：

```powershell
dotnet wivaryn dev
dotnet wivaryn check
dotnet wivaryn build -c Release
dotnet wivaryn publish -c Release -r win-x64
```

`dev` 调用 `dotnet watch run`，`check` 调用 `dotnet test`；`build` 和 `publish` 都调用 `dotnet publish -c Release`，默认使用模板配置的当前平台 RID，生成 NativeAOT 单文件。可传入 `-r` 指定目标 RID、`-o` 指定输出目录。`check` 运行自动化测试，不会启动模板应用；Test、UAT、Prod 部署都使用 `build` 或 `publish`。新模板在 `dev`/`check` 子进程中启用开发者工具，普通运行和发布产物默认关闭；这通过环境变量控制，并非安全隔离。

## 3. 运行仓库示例和模板项目

克隆仓库后，可在仓库根目录运行：

```powershell
dotnet run --project .\samples\Standalone\Standalone.csproj
dotnet run --project .\samples\TrayDemo\TrayDemo.csproj
dotnet run --project .\templates\wivaryn\WivarynDemo.csproj
dotnet run --project .\samples\CustomWindow\CustomWindow.csproj
```

`CustomWindow` 示例使用 Windows 专属能力。`Standalone`、`TrayDemo` 和模板项目是跨平台的，但各平台仍需要对应的 WebView/桌面运行时。运行 NativeAOT 项目时，首次构建可能需要本机平台的 C/C++ 编译工具链。

仓库示例默认启用开发者工具；新模板通过 `dotnet wivaryn dev` 或 `dotnet wivaryn check` 启用。启用开发者工具时，macOS 需要 13.3 或更高版本。各平台的打开方式和生产环境注意事项见[开发者工具](browser.md#developer-tools)。

## 4. 下一步

- 想加载远程网页或直接提供 HTML：阅读[浏览器窗口与消息通信](browser.md)。
- 想把 HTML、CSS、JavaScript 随应用一起发布，并调用 C#：阅读[本地 Web 应用与命令](local-app.md)。
- 准备分发程序：阅读[托盘、发布与平台说明](deployment.md)。

## 常见创建问题

### `No templates or subcommands found`

确认模板安装成功，并检查命令中的模板包版本：

```powershell
dotnet new list wivaryn
dotnet new install 'Wivaryn::*-*'
```

### 找不到 .NET SDK

执行 `dotnet --list-sdks` 检查 SDK。目标 `net10.0` 或 `net11.0` 时，机器必须安装相应版本 SDK；仅安装运行时不够。

### Windows 上创建窗口失败

确认程序运行在 STA 线程，并安装 Microsoft Edge WebView2 Runtime。模板入口点已经包含 `[STAThread]`。
