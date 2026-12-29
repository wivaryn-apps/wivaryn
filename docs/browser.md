# 浏览器窗口与消息通信

`BrowserView` 是 Wivaryn 的主要类型。默认构造会创建一个独立原生窗口，并在其中承载操作系统提供的 WebView。

## 创建窗口并加载在线网页

```csharp
using Wivaryn;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var browser = new BrowserView(new BrowserOptions
        {
            Title = "My Web App",
            Width = 1200,
            Height = 800,
            EnableDeveloperTools = true,
            EnableDefaultContextMenu = false
        });

        // Navigate 接受绝对 URL，并在 WebView 中加载在线网页。
        browser.Navigate("https://example.com");
        browser.Run();
    }
}
```

Windows 程序入口需要 `[STAThread]`。`Navigate` 会在当前 WebView 中打开指定的在线网页，因此运行时需要网络连接。`Run()` 在创建 `BrowserView` 的线程上运行事件循环，直到窗口关闭。使用 `using` 可确保窗口和相关原生资源得到释放。

### `BrowserOptions` 常用选项

| 属性 | 默认值 | 说明 |
|---|---:|---|
| `Title` | `Wivaryn` | 原生窗口标题 |
| `Width` / `Height` | 1024 / 768 | 初始窗口尺寸，必须为正数 |
| `EnableDeveloperTools` | `false` | 是否启用 WebView 开发者工具 |
| `EnableDefaultContextMenu` | `true` | 是否启用默认右键菜单 |
| `OpenExternalLinksInBrowser` | `true` | 用户点击的 HTTP/HTTPS 链接是否交给系统默认浏览器 |
| `ApplicationIdentifier` | `com.wivaryn.<程序集名>` | 稳定的应用标识；默认按入口程序集名称生成，供平台数据目录隔离使用 |
| `BrowserCacheName` | 不设置 | Windows/Linux 的应用数据目录下可选的浏览器数据文件夹名称 |
| `UserDataDirectory` | 按平台和应用标识自动生成 | WebView 用户数据目录；Windows 和 Linux 可显式设置，Windows WebView2 需要可写 |

浏览器的 Cookie、网站存储和缓存按应用标识隔离。目录规则以及 JSON 覆盖方式见[窗口配置](window.md#window-options)。macOS WKWebView 的持久化目录由系统管理，应用标识通过 macOS `.app` 的 Bundle Identifier 区分数据；它不支持用 `UserDataDirectory` 指定任意物理路径。

### 原生消息框

`NativeMessageBox.Show(message, title, icon)` 可在 Windows、macOS 和 Linux 显示平台原生模态提示框。该静态 API 不依赖已创建的 `BrowserView`，调用会阻塞到用户关闭提示框。Linux 桌面环境需要 `zenity` 或 `kdialog`；如果没有可用提示工具，错误会写入标准错误输出。

```csharp
NativeMessageBox.Show(
    "浏览器组件暂时不可用。",
    "启动失败",
    NativeMessageBoxIcon.Error);
```

Wivaryn 在浏览器后端初始化失败时会自动调用该接口；普通导航错误仍通过 `BrowserView.Error` 事件报告。

![Ubuntu 上的原生消息框](images/ubuntu-MessageBox.png)

### 开发者工具 {#developer-tools}

`EnableDeveloperTools` 在库中默认关闭；应用可在创建 `BrowserView` 时将其设为 `true`。仓库示例已启用；新模板的 Debug 构建默认启用，包括 Visual Studio F5 和默认的 `dotnet run`。Release 默认关闭；需要排查 Release 版本时，可显式执行由[独立 NuGet 工具](https://www.nuget.org/packages/Wivaryn.Cli)提供的命令 `dotnet wivaryn build -devtools`，该选项会为整个应用启用 WebView 开发者工具。此选项应仅用于受控调试构建，不要将启用开发者工具的版本作为正式生产版本发布。

- Windows：在 WebView 中按 `F12` 或 `Ctrl+Shift+I`；启用默认右键菜单时也可选择“检查”。
- Linux：在 WebView 中按 `Ctrl+Shift+I` 打开检查器。启用默认右键菜单后，也可尝试选择“Inspect Element”（检查元素）；菜单内容取决于 WebKitGTK 和点击的位置。
- macOS：启用开发者工具需要 macOS 13.3 或更高版本，否则创建窗口会失败。使用 `dotnet wivaryn dev` 或 `dotnet wivaryn build -devtools` 时，可在 WebView 中按 `Command+Option+I` 切换检查器。也可在 Safari 设置的“高级”中启用开发者功能，再从 Safari 的“开发”菜单中选择本机及应用的 WebView。

![Linux 上的 WebKit 开发者工具](images/linux-devtools.png)

![macOS 上的 WebKit 开发者工具](images/MacOS-devtools.png)

macOS 应用内快捷键通过[独立 NuGet 工具](https://www.nuget.org/packages/Wivaryn.Cli)提供的开发专用原生库调用 WebKit 私有 API。`dev` 从 CLI 加载该库；`build -devtools` 会将其嵌入 Release 程序资源，并在运行时提取到临时目录。默认 `build` 不包含该库。启用该选项的 macOS 构建不应提交 Mac App Store；Safari“开发”菜单检查使用公开 API。

快捷键由 AppKit 本地按键监听器捕获，仅在启用开发工具且成功加载开发库时注册；只处理当前活动窗口中获得焦点的 Wivaryn WebView，不拦截其他窗口或控件的按键。按住快捷键不会反复切换检查器，WebView 销毁时会移除监听器。

TrayDemo 和新项目模板启用了默认右键菜单；其他示例可按需关闭。该选项控制整个原生右键菜单（例如平台和点击目标支持的复制、粘贴操作），不单独控制 Inspector。新模板的 Release 默认关闭 `EnableDeveloperTools`，所以启用右键菜单不会因此启用开发者工具。右键菜单是否提供“全选”等具体条目取决于平台、WebView 和点击位置；页面文本可选择时，用户通常也能使用平台快捷键全选并复制。

`OpenExternalLinksInBrowser` 只影响用户点击的 HTTP/HTTPS 链接，不影响程序主动调用 `Navigate`。`LoadApplication` 加载的本地应用仍受其自身导航策略约束。

## 加载内容

### 导航到 URL

```csharp
browser.Navigate("https://example.com");
```

`Navigate` 要求绝对 URL。对于任意远程网页，页面可访问互联网，行为由页面本身和 WebView 决定。

[OnlineDocs 示例](https://github.com/wivaryn-apps/wivaryn/blob/main/samples/OnlineDocs/src/Program.cs)先加载本地 HTML 提示页，再导航到在线文档，并将 `OpenExternalLinksInBrowser` 设为 `false`，使用户点击的 HTTP/HTTPS 链接在当前 WebView 中打开。Windows 上还使用 `SetWindowTheme` 设置与提示页一致的背景色；该方法也会影响共用同一 WebView2 配置的 WebView 颜色方案。页面加载仍依赖网络和 WebView，提示页不能保证完全消除初始空白。

### 加载内存中的 HTML

```csharp
browser.NavigateToHtml("""
    <!doctype html>
    <html lang="zh-CN">
    <meta charset="utf-8">
    <title>My app</title>
    <h1>你好，Wivaryn</h1>
    </html>
    """);
```

单个提示页可以直接写成 HTML 字符串。包含 CSS、图片或 JavaScript 文件的应用，建议使用下面的内嵌站点。若需要在 Windows 上按名称注册允许网页调用的 C# 命令，参见 [LocalApplication](local-app.md)。

### 加载内嵌站点 {#embedded-site}

新版模板已包含下面的加载逻辑，直接修改 `wwwroot` 即可。`0.2.0-preview` 模板使用旧的文件加载方式，不适用下方的站点地址。

新项目模板使用 `NavigateToEmbeddedSite`，在首次导航前注册程序集中的 `Wivaryn.Web/` 资源，入口为 `index.html`。Windows 使用 WebView2 拦截 `https://wivaryn.localhost/`，macOS 和 Linux 使用 WebKit 的 `wivaryn://localhost/`。同一平台每次启动使用固定地址，不启动 HTTP 服务、不监听端口、不生成临时 HTML。

```csharp
using var browser = new BrowserView(options);
string external = Path.Combine(AppContext.BaseDirectory, "external");
browser.NavigateToEmbeddedSite(typeof(Program).Assembly, assetsDirectory: null,
    externalDirectory: Directory.Exists(external) ? external : null);
```

站点保留普通浏览器的消息通信和外部链接行为，不会启用 `LocalApplication` 的命令白名单和导航限制。只发布可信内容。可选的外置目录在注册时枚举，跳过符号链接和目录联接，文件内容在请求时读取。不要在该目录放置私密配置。

### 跨域 API 请求 {#cors}

如果开发时能访问 API，发布后却报跨域错误，请打开[开发者工具](#developer-tools)，在网络面板比较两次请求的 `Origin`。后端需要分别允许受信任的开发和发布来源。

固定地址便于配置后端白名单，不会取消 `fetch` 或 Axios 的 CORS 检查。例如 Windows 内嵌站点访问不同源的 API 时，后端可返回以下响应头（不带末尾斜杠）：

```http
Access-Control-Allow-Origin: https://wivaryn.localhost
```

使用自定义请求头或非简单请求时，后端还需正确响应 `OPTIONS` 预检。macOS 和 Linux 的自定义协议应以实际请求的 `Origin` 为准，不要直接放行 `null`。开发模式默认使用 `http://127.0.0.1:24173`，以终端显示的实际来源为准。

固定来源不是应用身份凭证，API 仍需独立认证。使用同一浏览器数据目录的内嵌站点可能共享同源存储，不同应用应使用独立的数据目录。原随机来源下的网页存储不会自动迁移。`LoadApplication` 的隔离来源不受此更改影响。

### 读取可执行文件旁的本地资源

通过 `file://` 加载的页面引用其他本地文件（例如随程序发布的 `assets/` 目录中的视频）时，Windows 和 Linux 默认允许；macOS 的 WKWebView 只允许读取页面所在目录。调用 `AllowFileAccess` 可在导航前声明页面允许读取的目录：

```csharp
using var browser = new BrowserView(options);
browser.AllowFileAccess(AppContext.BaseDirectory);
browser.Navigate(new Uri(pagePath).AbsoluteUri);
```

该目录必须是绝对路径。macOS 上若页面本身位于该目录之外（例如写入临时目录的页面），读取范围会放宽到两者的共同父目录。内嵌站点不需要调用 `AllowFileAccess`。

### 如何放置图片和视频 {#external-files}

新版模板会把 `wwwroot/assets/` 中的图片、样式和脚本打包进应用。需要单独替换的视频放在 `wwwroot/external/`，发布时一起分发 `external/` 目录。如果配置了 `build.frontendDist`，请在该目录下安排同样的文件结构。

旧模板（例如 `0.2.0-preview`）把 `wwwroot/assets/` 复制到外部。迁移到新版时，把需要保持外置的文件移到 `external/` 并更新页面中的引用。手动调用旧的 `assetsDirectory` 重载时，挂载路径仍是 `/assets/`。

例如，在单页应用里刷新 `/orders/42`，如果没有对应文件，内置开发服务和内嵌站点会返回 `index.html`，地址保持不变。这只适用于末段没有扩展名的页面导航。缺失的脚本、`/assets/`、`/external/` 下的文件以及普通 `fetch` 请求仍返回 404。为避免嵌套路由改变资源地址，使用以 `/` 开头的路径：

```html
<video src="/external/video.mp4" controls></video>
<img src="/assets/image.png" alt="">
<audio src="/external/audio.mp3" controls></audio>
```

## JavaScript 与 C# 双向通信 {#messages}

前端可以通过 `window.external.sendMessage` 向 .NET 发送字符串。C# 通过 `MessageReceived` 接收；发送回网页时，C# 调用 `SendMessage`，网页通过 `message` 事件接收。

```csharp
browser.MessageReceived += (_, message) =>
{
    Console.WriteLine($"JavaScript: {message}");
    browser.SendMessage($"C#: {message}");
};

browser.NavigateToHtml("""
    <!doctype html>
    <meta charset="utf-8">
    <button id="send">发送消息</button>
    <pre id="result"></pre>
    <script>
      document.getElementById('send').addEventListener('click', () => {
        window.external.sendMessage('你好，C#');
      });
      window.addEventListener('message', event => {
        document.getElementById('result').textContent = event.data;
      });
    </script>
    """);

browser.Run();
```

桥接接口传递的是字符串。需要传递对象时，建议在 JavaScript 端使用 `JSON.stringify`，在 C# 端解析 JSON；返回网页时同样约定清晰的 JSON 格式。

如需在导航完成后执行脚本，可订阅 `NavigationCompleted` 并调用 `ExecuteJavaScript`。不要在页面尚未完成导航时假设页面 DOM 已经存在。

## 线程与事件循环

`BrowserView` 的大多数操作必须在创建它的线程调用，包括导航、脚本执行和窗口操作。后台线程不能直接调用这些 UI 操作。

- `SendMessage`：在创建线程立即向页面派发 `message` 事件。
- `PostMessage`：可从任意线程排队发送消息，由 UI 事件循环执行。
- `InvokeAsync`：将任意操作排队到创建线程。
- `SendMessageAsync`：排队发送；任务完成表示消息已提交到 UI 线程，不表示 JavaScript 已处理。
- `ProcessEvents`：嵌入式 WebView 的宿主应定期在创建线程调用；独立窗口使用 `Run()`。

示例：

```csharp
await browser.SendMessageAsync("后台任务已完成");
```

在独立线程上调用 `SendMessageAsync` 没有问题；但同步调用 `SendMessage` 仍要求处于拥有该 WebView 的线程。

## 错误与生命周期

可按需要订阅以下事件：

- `NavigationCompleted`：导航完成。
- `MessageReceived`：网页发送了消息。
- `Error`：WebView 或脚本执行错误。
- `PolicyDenied`：导航策略拒绝了请求。
- `ProcessFailed`：WebView 进程异常。
- `Closed`：窗口已关闭。

应在事件处理器中记录错误或执行明确的恢复流程，不要默默忽略。调用 `Close()` 会关闭窗口；调用 `Dispose()` 会销毁对象和原生资源。

## 窗口嵌入与平台限定

`BrowserView.CreateEmbedded(parentHandle, options)` 可将 WebView 创建为现有原生窗口的子窗口。嵌入模式由宿主负责消息循环，并定期调用 `ProcessEvents()`；它不能调用独立窗口的 `Run()`。

Windows、macOS 和 Linux 独立窗口均可使用自定义标题栏、窗口状态管理和拖动功能。可通过 `SupportsWindowManagement` 判断基本窗口管理能力。前端用法和平台差异见[窗口大小与自定义标题栏](window.md)。
