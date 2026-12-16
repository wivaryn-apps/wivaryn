# Wivaryn 应用

这是一个使用 Wivaryn 在原生窗口中运行 Web 内容的 .NET 应用模板。

## 项目地址

- [GitHub](https://github.com/wivaryn-apps/wivaryn)
- [AtomGit](https://atomgit.com/wivaryn-apps/wivaryn)
- [Gitee](https://gitee.com/wivaryn-apps/wivaryn)

## 运行

```powershell
dotnet run
```

创建项目时确认安装工具，即可获取最新的项目本地 CLI（包含预览版）；如未安装，请先在项目目录运行 `dotnet tool install Wivaryn.Cli --local --prerelease`。安装会把选中的版本写入工具清单，请将其提交到版本控制；其他开发者或 CI 执行 `dotnet tool restore` 即可恢复相同版本。已有项目使用 `dotnet tool update Wivaryn.Cli --local --prerelease` 主动升级，无需同步升级 Wivaryn 应用包。

安装后，.NET 显示的 `dotnet wivaryn` 和 `dotnet tool run wivaryn` 是两种调用方式，均需在后面指定 `dev` 或 `build`，例如 `dotnet wivaryn dev`。

CLI 以 .NET 8 为目标，未安装 .NET 8 时允许使用更高大版本运行时启动；应用本身仍需目标框架对应的 SDK 和运行时。默认模板目标为 `net8.0`，仅安装 .NET 11 时可在创建项目时指定 `--framework net11.0`。

`dotnet wivaryn dev` 监听并运行开发构建，不会自动检查或升级 CLI；`dotnet wivaryn build` 默认以 Release 配置发布当前平台的 NativeAOT 单文件。发布时可用 `-r` 指定目标 RID，或用 `-o` 指定输出目录。部署到 Test、UAT 或 Prod 环境使用 `build`。

## 发布单文件

在对应目标操作系统上执行命令。每条命令都会发布该 RID 的单个可执行文件。

```powershell
# Windows x64
dotnet publish .\WivarynDemo.csproj -c Release -r win-x64 -o .\publish\win-x64
```

```bash
# Linux x64
dotnet publish ./WivarynDemo.csproj -c Release -r linux-x64 -o ./publish/linux-x64

# Linux ARM64
dotnet publish ./WivarynDemo.csproj -c Release -r linux-arm64 -o ./publish/linux-arm64

# macOS Apple Silicon
dotnet publish ./WivarynDemo.csproj -c Release -r osx-arm64 -o ./publish/osx-arm64

# macOS Intel
dotnet publish ./WivarynDemo.csproj -c Release -r osx-x64 -o ./publish/osx-x64
```

Windows 目标机必须安装 Microsoft Edge WebView2 Runtime；macOS 使用系统自带的 WKWebView，无需额外安装；Linux 运行前需要安装 WebKitGTK 4.1。详情见[部署文档](https://wivaryn-apps.github.io/wivaryn/deployment/)。

模板的 Debug 构建默认启用开发者工具，包括 Visual Studio F5 和默认的 `dotnet run`；Release 默认关闭，需要时可用 `dotnet wivaryn build -devtools` 显式开启。Windows 可按 F12 或 Ctrl+Shift+I，Linux 可按 Ctrl+Shift+I。macOS 13.3 或更高版本可通过 Safari 的“开发”菜单检查应用 WebView；使用 `dotnet wivaryn dev` 或 `dotnet wivaryn build -devtools` 时也可按 Command+Option+I。快捷键使用 CLI 自带的 WebKit 私有 API，因此启用该选项的 macOS 构建不适用于 Mac App Store；普通 Release 不含该开发库。更多信息见 [Wivaryn 文档](https://wivaryn-apps.github.io/wivaryn/browser/#developer-tools)。


模板 demo 将 `BrowserOptions.OpenExternalLinksInBrowser` 设为 `false`，因此点击页面中的[Wivaryn 使用文档](https://wivaryn-apps.github.io/wivaryn/)会在当前应用窗口内加载，不会另外打开系统浏览器。其他应用默认会将用户点击的 HTTP/HTTPS 链接交给系统默认浏览器。
