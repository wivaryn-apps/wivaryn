# 窗口大小与自定义标题栏

Wivaryn 可以在创建窗口时设置标题和初始大小；Windows、macOS 和 Linux 独立窗口还支持自定义标题栏和原生窗口控制。本文的 C# 窗口管理示例应在创建 `BrowserView` 的 UI 线程上调用。

## 设置标题与初始大小

**使用模板时**，直接修改项目根目录 `wivaryn.json` 中的 `title`、`width` 和 `height`，保存后重新运行。`dev` 和 `build` 由[命令行工具](getting-started.md#command-line-tools)使用，不是窗口属性。

**自己创建窗口时**，可以通过 `BrowserOptions` 指定：

```csharp
using var browser = new BrowserView(new BrowserOptions
{
    Title = "我的应用",
    Width = 1200,
    Height = 800,
    EnableDefaultContextMenu = false
});
```

也可以在应用目录创建 `wivaryn.json`，由前端项目直接维护窗口配置：

```json
{
  "title": "我的应用",
  "identifier": "com.example.myapp",
  "browserCacheName": "browser-data",
  "width": 1200,
  "height": 800,
  "enableDefaultContextMenu": false,
  "openExternalLinksInBrowser": true,
  "icon": "app-icon.png",
  "winIcon": "app-icon.ico"
}
```

```csharp
BrowserOptions options = BrowserOptions.Load();
using var browser = new BrowserView(options);
```

相对配置路径先在可执行文件目录查找，再在当前工作目录查找。`icon` 是 Windows `.ico` 或 Linux 可由 GdkPixbuf 加载的图片路径；macOS 会将相同配置用于 Dock 图标。

多平台项目通常只需配置通用 `icon` 和 Windows 格式覆盖 `winIcon`。模板将网页品牌图 `logo.png` 与带白色圆角背景的应用图标 `app-icon.png` / `app-icon.ico` 分开；Linux 和 macOS 在未配置 `linuxIcon`、`macIcon` 时会回退使用 `icon`，macOS 的 [`dotnet wivaryn build`](https://www.nuget.org/packages/Wivaryn.Cli) 也会用它生成 `.app` 的 Finder 图标。`winIcon` 覆盖 Windows 上的通用图标，因为 Windows 窗口图标目前要求 `.ico`。只有需要某个平台使用不同图片时，才设置 `linuxIcon` 或 `macIcon`。

### `wivaryn.json` 属性 {#window-options}

| JSON 属性 | C# 属性 | 默认值 | 含义 |
|---|---|---|---|
| `title` | `Title` | `"Wivaryn"` | 原生窗口标题，也会作为窗口标题栏和任务栏显示的名称。 |
| `identifier` | `ApplicationIdentifier` | `com.wivaryn.<程序集名>` | 稳定的反向域名应用标识，用于隔离不同应用的 WebView 数据；未设置时按入口程序集名称生成。macOS CLI 打包会将其用作 `.app` 的 Bundle Identifier。 |
| `browserCacheName` | `BrowserCacheName` | 不设置 | Windows/Linux 数据目录下可选的末级目录名，例如 `browser-data`；限制为单个安全目录名。macOS 的 WKWebView 数据目录由系统管理，不使用此项。 |
| `userDataDirectory` | `UserDataDirectory` | 按平台和 `identifier` 自动生成 | Windows 和 Linux 的 WebView 用户数据目录；可配置绝对路径或相对于 `wivaryn.json` 的路径。macOS 的 WKWebView 管理自己的持久化目录，不支持通过此属性指定物理路径。 |
| `width` | `Width` | `1024` | 窗口创建时的初始宽度，单位由平台窗口系统解释，必须为正数。 |
| `height` | `Height` | `768` | 窗口创建时的初始高度，单位由平台窗口系统解释，必须为正数。 |
| `enableDeveloperTools` | `EnableDeveloperTools` | `false` | 是否启用 WebView 开发者工具。模板的 Debug 构建会额外启用此开关，Release 可通过 `dotnet wivaryn build -devtools` 启用。 |
| `enableDefaultContextMenu` | `EnableDefaultContextMenu` | `true` | 是否启用 WebView 平台默认右键菜单，例如复制、粘贴和页面检查相关能力。 |
| `openExternalLinksInBrowser` | `OpenExternalLinksInBrowser` | `true` | 用户点击 HTTP/HTTPS 链接时，是否交给系统默认浏览器打开；仅影响用户导航，不影响代码主动调用的 `Navigate`。 |
| `useCustomTitleBar` | `UseCustomTitleBar` | `false` | 是否让网页绘制独立窗口标题栏。支持 Windows、macOS 和 Linux，不支持嵌入式 WebView。 |
| `icon` | `IconPath` | 不设置 | 平台通用回退图标：Windows 需为 `.ico`；Linux 使用 GdkPixbuf 支持的图片；macOS 用于 Dock，并在 [CLI 打包](https://www.nuget.org/packages/Wivaryn.Cli)时用于 Finder 图标。 |
| `winIcon` | `WindowsIconPath` | 不设置 | Windows 独立窗口图标，覆盖 `icon`；建议使用 `.ico` 文件。旧配置键 `windowsIcon` 仍可读取。 |
| `linuxIcon` | `LinuxIconPath` | 不设置 | Linux 独立窗口图标，覆盖 `icon`；支持 GdkPixbuf 可加载的图片格式。 |
| `macIcon` | `MacIconPath` | 不设置 | macOS Dock 图标，覆盖 `icon`；使用 [CLI `dotnet wivaryn build`](https://www.nuget.org/packages/Wivaryn.Cli) 时也用于生成 `.app` 的 Finder 图标，建议使用方形图片。 |

未在 JSON 中出现的属性会使用与 `BrowserOptions` 相同的默认值。配置加载后仍会执行类型、非空和尺寸校验；尺寸为零或负数、标题为空等无效值会阻止窗口创建。

默认 WebView 数据目录按平台和应用标识分别存储：Windows 为 `%LOCALAPPDATA%\<identifier>`，macOS 的应用数据目录为 `~/Library/Application Support/<identifier>`，Linux 为 `$XDG_DATA_HOME/<identifier>`（未设置时为 `~/.local/share/<identifier>`）。Windows 和 Linux 的 WebView 会在该目录保存网站数据及缓存；设置 `browserCacheName` 后会在其下再追加一个目录名。macOS 的 WKWebView 持久化数据由系统管理，不使用 `browserCacheName`。显式配置 `userDataDirectory` 会覆盖自动生成的目录（包括 `browserCacheName`），只适用于 Windows 和 Linux。切换 `identifier` 会创建新的数据目录，不会自动搬迁旧目录中的登录状态或缓存；旧版 `WPFDevelopers.WebBrowser/WebView2` 目录也不会自动迁移，如需继续使用可显式设置 `userDataDirectory`。

Windows 和 Linux 可在 `wivaryn.json` 中显式指定绝对路径或相对于该配置文件的路径：

```json
{
  "identifier": "com.example.myapp",
  "userDataDirectory": "./browser-data"
}
```

`Width` 和 `Height` 默认为 `1024` 和 `768`，必须为正数。它们是**创建时的初始尺寸**，不是运行时尺寸绑定；当前公开 API 没有设置任意窗口宽高的方法。用户仍可通过窗口边框调整大小。Windows、macOS 和 Linux 的独立窗口均可通过 `Maximize()` 和 `Restore()` 最大化和还原。只有 Windows 支持通过 `BeginResize(edge)` 从指定边缘或角发起原生调整大小操作。

Windows 程序的入口方法应标记 `[STAThread]`。完整的跨平台窗口创建示例见[浏览器窗口与消息通信](browser.md)。

## 窗口居中

Windows 独立窗口默认在首次显示前居中到鼠标所在显示器：

```csharp
using var browser = new BrowserView(new BrowserOptions
{
    Title = "居中窗口",
    Width = 1200,
    Height = 800,
    EnableDefaultContextMenu = false
});
```

此行为使用物理像素，初始尺寸最多为显示器工作区的 90%，需要支持启动居中的原生桥接库。嵌入式窗口不受影响；macOS 默认居中，Linux 的窗口位置由桌面环境决定。原先设置 `BrowserOptions.CenterOnCursorScreen` 的代码应移除该选项。

窗口创建后，也可在支持窗口管理的 Windows 独立窗口上调用 `browser.CenterOnCursorScreen()`：它居中普通状态窗口，必要时缩小尺寸以适应工作区，但不会显示或激活窗口。

## 窗口状态与显示

| 操作 | 说明 | 支持范围 |
|---|---|---|
| `Minimize()` / `Maximize()` / `Restore()` | 最小化、最大化、还原 | Windows、macOS、Linux 独立窗口 |
| `WindowState` / `WindowStateChanged` | 读取窗口状态及监听状态变化 | Windows、macOS、Linux 独立窗口 |
| `Show()` / `Hide()` / `Activate()` | 显示、隐藏、请求激活窗口 | 支持对应能力的 Windows、macOS 或 Linux 独立窗口 |
| `Close()` | 关闭窗口 | `BrowserView` |

调用前可通过 `SupportsWindowManagement` 判断是否支持基本窗口管理；`SupportsWindowVisibility` 用于判断是否支持显示、隐藏、激活及关闭请求通知。可用性还取决于原生桥接版本。macOS 最大化使用系统缩放（Zoom），不是全屏。Linux 的请求由窗口管理器异步处理，调用返回时状态可能尚未更新。

例如，在 UI 线程切换最大化状态：

```csharp
if (browser.SupportsWindowManagement)
{
    if (browser.WindowState == BrowserWindowState.Maximized)
        browser.Restore();
    else
        browser.Maximize();
}
```

监听用户通过原生窗口控件发起的关闭请求，可使用 `Closing`；设置 `e.Cancel = true` 可以阻止关闭。`Close()` 和 `Dispose()` 会直接关闭，**不会触发** `Closing`。托盘应用应提供明确的退出方式，参见[托盘说明](deployment.md)。

## 自定义标题栏

`UseCustomTitleBar = true` 允许网页绘制独立窗口标题栏。Windows 保留原生调整大小边框；macOS 将网页延伸至透明标题栏并隐藏系统按钮；Linux 隐藏系统装饰，四边和四角的 5 像素区域用于调整大小，实际行为取决于窗口管理器。启用后，请在网页中提供用户可发现的最小化、最大化和关闭控件。

### 前端直接控制窗口

模板项目只需在 `wivaryn.json` 设置 `"useCustomTitleBar": true` 并重启，即可用 HTML 替换系统标题栏。保留系统标题栏时也可使用这些 API。

```html
<header data-wivaryn-drag>
  我的应用
  <button data-wivaryn-action="minimize">最小化</button>
  <button data-wivaryn-action="toggle-maximize">最大化 / 还原</button>
  <button data-wivaryn-action="close">关闭</button>
</header>
```

拖动区域支持双击切换最大化，按钮、链接和输入框不参与拖动。自定义交互区域可加 `data-wivaryn-no-drag`。动态添加的元素也生效。

| `wivaryn.window` 方法 | `data-wivaryn-action` | 行为 |
|---|---|---|
| `minimize()` / `maximize()` / `restore()` | `minimize` / `maximize` / `restore` | 最小化、最大化、还原 |
| `toggleMaximize()` | `toggle-maximize` | 最大化与还原切换 |
| `isMaximized()` | — | `await wivaryn.window.isMaximized()` 返回布尔值 |
| `show()` / `hide()` | `show` / `hide` | 显示、隐藏；隐藏前请确保有托盘等恢复入口 |
| `close()` | `close` | 请求正常关闭，触发 `Closing`，模板默认隐藏到托盘 |
| `beginDrag()` | — | 鼠标左键按住时开始拖动；通常直接用 `data-wivaryn-drag` |

所有方法均返回 Promise，除状态查询外，成功表示请求已提交，不代表状态转换已完成。支持 Windows、macOS 和 Linux 独立窗口；嵌入式 WebView 调用会以 `NotSupportedError` 拒绝。模板根目录提供 `wivaryn.d.ts`。

仅 `NavigateToEmbeddedSite` 和 `NavigateToDevelopmentServer` 配置的站点顶层页面自动注入，普通浏览器预览请先检查 `window.wivaryn`。只加载可信的站点内容和脚本。普通 `Navigate`、`NavigateToHtml` 和 `LoadApplication` 不会自行启用此桥接。

### 手动处理网页消息

下面是一个完整的最小示例：在 Windows 上创建一个使用自定义标题栏的窗口。可以在测试项目中用它替换 `src/Program.cs`，原模板的托盘和页面加载逻辑也会被替换：

```csharp
using Wivaryn;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("此示例使用 Windows 专属窗口操作。");

        using var browser = new BrowserView(new BrowserOptions
        {
            Title = "我的应用",
            Width = 1200,
            Height = 800,
            UseCustomTitleBar = true,
            EnableDefaultContextMenu = false
        });

        browser.MessageReceived += (_, message) =>
        {
            switch (message)
            {
                case "minimize":
                    browser.Minimize();
                    break;
                case "maximize":
                    if (browser.WindowState == BrowserWindowState.Maximized)
                        browser.Restore();
                    else
                        browser.Maximize();
                    break;
                case "close":
                    browser.Close();
                    break;
                case "drag":
                    browser.BeginDrag();
                    break;
                default:
                    Console.Error.WriteLine($"未知窗口命令: {message}");
                    break;
            }
        };

        browser.NavigateToHtml("""
            <!doctype html>
            <html lang="zh-CN">
            <head>
              <meta charset="utf-8">
              <title>我的应用</title>
              <style>
                body { margin: 0; font-family: sans-serif; }
                header { display: flex; background: #e8ebf3; }
                #drag { flex: 1; padding: 12px; user-select: none; }
                button { padding: 0 16px; }
                main { padding: 24px; }
              </style>
            </head>
            <body>
              <header>
                <div id="drag">我的应用 — 拖动这里移动窗口</div>
                <button data-command="minimize" aria-label="最小化">−</button>
                <button data-command="maximize" aria-label="最大化或还原">□</button>
                <button data-command="close" aria-label="关闭">×</button>
              </header>
              <main><h1>你好，Wivaryn</h1></main>
              <script>
                const send = command => window.external.sendMessage(command);
                document.querySelectorAll('[data-command]').forEach(button => {
                  button.addEventListener('click', () => send(button.dataset.command));
                });
                let start = null;
                document.getElementById('drag').addEventListener('mousedown', event => {
                  if (event.button === 0) start = { x: event.screenX, y: event.screenY };
                });
                window.addEventListener('mousemove', event => {
                  if (!start) return;
                  if (!(event.buttons & 1)) { start = null; return; }
                  if (Math.abs(event.screenX - start.x) + Math.abs(event.screenY - start.y) < 3) return;
                  start = null;
                  send('drag');
                });
                window.addEventListener('mouseup', () => { start = null; });
                window.addEventListener('blur', () => { start = null; });
              </script>
            </body>
            </html>
            """);
        browser.Run();
    }
}
```

示例只识别明确列出的窗口命令。不要让不可信的远程网页控制窗口或其他本机功能；实际应用应验证来源及命令，并只暴露必要的操作。

### 拖动与调整大小

`BeginDrag()` 启动原生窗口移动操作，应在鼠标左键按下并**开始拖动后**调用，而不是在按下瞬间调用。上面的示例在鼠标移动超过阈值后发送 `drag` 命令。

`BeginResize(BrowserResizeEdge edge)`、`ShowSystemMenu()`、`CenterOnCursorScreen()` 和 `SetWindowTheme()` 仍仅适用于 Windows。可从指定边缘或角启动原生调整大小操作，例如：

```csharp
browser.BeginResize(BrowserResizeEdge.BottomRight);
```

可用值为 `Left`、`Right`、`Top`、`TopLeft`、`TopRight`、`Bottom`、`BottomLeft` 和 `BottomRight`。应在用户从相应边缘拖动时调用；最大化状态下不会调整大小。这不是设置具体宽高的 API。Windows 八方向缩放及系统菜单实现见 [CustomWindow 脚本](https://github.com/wivaryn-apps/wivaryn/blob/main/samples/CustomWindow/wwwroot/js/app.js)。

### 窗口主题和图标

在支持窗口管理的 Windows 独立窗口上，可设置原生窗口框架和 WebView 背景：

```csharp
browser.SetWindowTheme(dark: false, backgroundRgb: 0xF7F8FA);
```

这不会自动修改网页的 CSS。`SetWindowIcon(path)` 支持 Windows 的 ICO 文件，以及 Linux 上 GdkPixbuf 支持的图片格式；Linux Wayland 程序坞还需要与 `LinuxApplicationId` 匹配的已安装 `.desktop` 条目。

Linux 独立应用配置了有效的应用 ID 和 `linuxIcon` 或 `icon`（PNG、SVG、XPM）后，运行时会在加载原生库前将启动器和图标注册到当前用户的 `$XDG_DATA_HOME/applications` 和 `$XDG_DATA_HOME/wivaryn/icons`，默认位于 `~/.local/share` 下。配套的 Linux 原生库会在 GTK 首次显示窗口前设置窗口图标。AppImage 启动器指向原始文件，而非临时挂载目录。再次运行时仅更新有变化的运行时注册项，不覆盖手工安装或 CLI 创建的启动器。注册失败时会输出警告，不阻止窗口创建。程序坞刷新时间取决于桌面环境。

macOS 可在主线程调用 `BrowserApplication.SetMacDockIcon(path)` 设置进程级 Dock 图标。`dotnet wivaryn build` 会读取 `macIcon`（或 `icon`），自动生成 Finder `.app` 图标和应用包；自定义项目请提供方形图片。手动配置应用包时，Finder 图标仍需在 `Info.plist` 中指定 `.icns` 文件。

## 完整示例

在仓库根目录运行跨平台示例：

```sh
dotnet run --project samples/CustomWindow
```

先看 [HTML 页面](https://github.com/wivaryn-apps/wivaryn/blob/main/samples/CustomWindow/wwwroot/index.html) 的拖动区域和按钮属性，再看 [JavaScript](https://github.com/wivaryn-apps/wivaryn/blob/main/samples/CustomWindow/wwwroot/js/app.js) 如何通过 `isMaximized()` 更新图标。[C# 入口](https://github.com/wivaryn-apps/wivaryn/blob/main/samples/CustomWindow/src/Program.cs) 加载内嵌站点，并在 Windows 上额外处理系统菜单和八方向缩放。该示例仅展示窗口界面，不连接 AI 服务。
