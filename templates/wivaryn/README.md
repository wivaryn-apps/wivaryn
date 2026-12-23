# Wivaryn 应用

这是一个使用 Wivaryn 在原生窗口中运行 Web 内容的 .NET 应用模板。

## 项目地址

- [GitHub](https://github.com/wivaryn-apps/wivaryn)
- [AtomGit](https://atomgit.com/wivaryn-apps/wivaryn)
- [Gitee](https://gitee.com/wivaryn-apps/wivaryn)

## 运行

`wwwroot/index.html` 嵌入程序，不会以源码形式出现在发布目录。页面、视频、音频等体积较大或需要按需读取的静态资源放在 `wwwroot/assets/`，构建和发布时会原样复制到可执行文件旁的 `assets/` 目录，运行时直接从磁盘读取，不占用启动时间；在 HTML 中用相对路径引用，例如 `<video src="assets/intro.mp4">`。启动时程序会为页面注入 `<base href>`，使相对 URL 以可执行文件所在目录为基准解析，因此页内锚点请使用脚本设置 `location.hash`，不要依赖 `href="#id"`。Release 发布还会嵌入默认配置和图标。需要覆盖配置时，在可执行文件旁放置完整的 `wivaryn.json`，它会替代内嵌配置。默认图标按内容缓存到用户目录，窗口与托盘共用。Debug 仍会复制配置和图片到输出目录。

```powershell
dotnet run
```

关闭窗口后应用会留在系统托盘；激活托盘图标可显示窗口，右键菜单提供显示和退出操作。Linux 需要桌面环境支持 StatusNotifier 托盘；托盘宿主可能把单击或双击映射为激活，也可能将左键用于菜单，可选择菜单中的“Show window”。如果 Linux 托盘不可用，程序会输出错误，关闭窗口时直接退出。窗口激活还可能受到系统焦点策略限制。

窗口标题、尺寸和常用选项可直接在项目根目录的 `wivaryn.json` 中修改；应用启动时会加载该文件并转换为 `BrowserOptions`。浏览器数据默认按项目程序集名隔离，也可在 JSON 中设置稳定的反向域名 `identifier` 和末级目录名 `browserCacheName`；Windows 和 Linux 还可通过 `userDataDirectory` 指定绝对或相对配置文件的完整存储路径。macOS 的 WKWebView 使用系统管理的持久化目录，按 `.app` 的 Bundle Identifier 隔离。模板自带单独的品牌图片 `logo.png` 和圆角白底应用图标 `app-icon.png` / `app-icon.ico`：通用 `icon` 用于 Linux 和 macOS，Windows 用 `winIcon` 指定 ICO 窗口图标；需要平台专属图标时可分别配置 `linuxIcon` 或 `macIcon`。

| JSON 属性 | 默认值 | 含义 |
|---|---|---|
| `title` | `"Wivaryn"` | 原生窗口标题。 |
| `width` | `1024` | 窗口创建时的初始宽度，必须为正数。 |
| `height` | `768` | 窗口创建时的初始高度，必须为正数。 |
| `enableDeveloperTools` | `false` | 是否启用 WebView 开发者工具；Debug 模板和 `build -devtools` 会额外启用。 |
| `enableDefaultContextMenu` | `true` | 是否启用平台默认右键菜单。 |
| `openExternalLinksInBrowser` | `true` | 用户点击 HTTP/HTTPS 链接时是否交给系统默认浏览器打开。 |
| `useCustomTitleBar` | `false` | 是否在 Windows 独立窗口中启用网页自绘标题栏。 |

创建项目时确认安装[独立发布的 Wivaryn CLI NuGet 工具](https://www.nuget.org/packages/Wivaryn.Cli)，即可获取最新的项目本地 CLI（包含预览版）；如未安装，请先在项目目录运行 `dotnet tool install Wivaryn.Cli --local --prerelease`。安装会把选中的版本写入工具清单，请将其提交到版本控制；其他开发者或 CI 执行 `dotnet tool restore` 即可恢复相同版本。已有项目使用 `dotnet tool update Wivaryn.Cli --local --prerelease` 主动升级，无需同步升级 Wivaryn 应用包。

安装后，在项目目录运行 `dotnet wivaryn dev` 启动开发，或运行 `dotnet wivaryn build` 发布应用。

CLI 以 .NET 8 为目标，未安装 .NET 8 时允许使用更高大版本运行时启动；应用本身仍需目标框架对应的 SDK 和运行时。默认模板目标为 `net8.0`，仅安装 .NET 11 时可在创建项目时指定 `--framework net11.0`。

`dotnet wivaryn dev` 监听并运行开发构建，不会自动检查或升级 CLI；`dotnet wivaryn build` 默认以 Release 配置发布当前系统和架构的 NativeAOT 单文件，无需额外参数。`-r` 用于显式指定目标 RID，`-o` 用于自定义输出目录；跨系统或架构发布受 NativeAOT 支持范围和本机工具链限制，建议在对应目标系统上构建。部署到 Test、UAT 或 Prod 环境使用 `build`。

## 发布单文件

安装 CLI 后，在项目目录运行 `dotnet wivaryn build` 即可发布当前系统和架构的版本。CLI 默认选择当前系统和架构；`-o` 用于自定义输出目录，只有需要指定不同目标时才使用 `-r <RID>`。以下示例需在对应目标系统上运行。在 Windows x64 上只需自定义输出目录时，**无需指定 `-r`**：

```powershell
dotnet wivaryn build -o .\publish
```

Linux 和 macOS 上也**无需指定 `-r`**：

```bash
dotnet wivaryn build -o ./publish
```

未安装 CLI 时，也可在项目目录运行 `dotnet publish -c Release -r <RID> -o <输出目录>`。

Windows 目标机必须安装 Microsoft Edge WebView2 Runtime；macOS 使用系统自带的 WKWebView，无需额外安装；Linux 运行前需要安装 WebKitGTK 4.1。详情见[部署文档](https://wivaryn-apps.github.io/wivaryn/deployment/)。

在本机 Linux 桌面上，`dotnet wivaryn dev` 和 `dotnet wivaryn build` 会自动注册应用菜单和程序坞图标。部署到其他机器或移动程序后，如需注册图标，请在 `build` 生成的 `wivaryn-linux-desktop` 目录中运行 `sh install-linux.sh /应用的绝对路径/可执行文件名`。

模板的 Debug 构建默认启用开发者工具，包括 Visual Studio F5 和默认的 `dotnet run`；Release 默认关闭，需要时可用 `dotnet wivaryn build -devtools` 显式开启。Windows 可按 F12 或 Ctrl+Shift+I，Linux 可按 Ctrl+Shift+I。macOS 13.3 或更高版本可通过 Safari 的“开发”菜单检查应用 WebView；使用 `dotnet wivaryn dev` 或 `dotnet wivaryn build -devtools` 时也可按 Command+Option+I。快捷键使用 CLI 自带的 WebKit 私有 API，因此启用该选项的 macOS 构建不适用于 Mac App Store；普通 Release 不含该开发库。更多信息见 [Wivaryn 文档](https://wivaryn-apps.github.io/wivaryn/browser/#developer-tools)。


模板 demo 将 `BrowserOptions.OpenExternalLinksInBrowser` 设为 `true`，因此点击页面中的[Wivaryn 使用文档](https://wivaryn-apps.github.io/wivaryn/)和项目链接会交给系统默认浏览器打开。
