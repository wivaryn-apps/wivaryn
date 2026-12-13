# Wivaryn 应用

这是一个使用 Wivaryn 在原生窗口中运行 Web 内容的 .NET 应用模板。

## 项目地址

- [GitHub](https://github.com/wivaryn/wivaryn)
- [AtomGit](https://atomgit.com/wivaryn/wivaryn)
- [Gitee](https://gitee.com/wivaryn/wivaryn)

## 运行

```powershell
dotnet run
```

创建项目时确认运行工具恢复，即可使用项目本地 CLI；如未恢复，请先在项目目录运行 `dotnet tool restore`。`dotnet wivaryn dev` 监听并运行开发构建；`dotnet wivaryn check` 运行自动化测试；`dotnet wivaryn build` 和 `dotnet wivaryn publish` 均默认以 Release 配置发布当前平台的 NativeAOT 单文件。发布时可用 `-r` 指定目标 RID，或用 `-o` 指定输出目录。部署到 Test、UAT 或 Prod 环境都应使用 `build` 或 `publish`。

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

Windows 目标机必须安装 Microsoft Edge WebView2 Runtime；macOS 使用系统自带的 WKWebView，无需额外安装；Linux 运行前需要安装 WebKitGTK 4.1。详情见[部署文档](https://wivaryn.github.io/wivaryn/deployment/)。

模板通过环境变量 `WIVARYN_DEVELOPER_TOOLS=1` 启用 `BrowserOptions.EnableDeveloperTools`，`dotnet wivaryn dev` 和 `dotnet wivaryn check` 会为子进程设置该变量；普通 `dotnet run` 和发布产物默认关闭。这不是安全隔离，不要在生产环境中设置该变量。Windows 可按 F12 或 Ctrl+Shift+I，Linux 可按 Ctrl+Shift+I。macOS 13.3 或更高版本可按 Command+Option+I，或通过 Safari 的“开发”菜单检查应用 WebView；快捷键使用 CLI 自带的开发专用私有 API，不要将该开发库加入正式发布物。更多信息见 [Wivaryn 文档](https://wivaryn.github.io/wivaryn/browser/#developer-tools)。


用户点击的 HTTP/HTTPS 链接默认交给系统默认浏览器。需要在当前 WebView 中打开时，可将 `BrowserOptions.OpenExternalLinksInBrowser` 设为 `false`。
