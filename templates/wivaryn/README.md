# 运行你的 Wivaryn 应用

在包含 `.csproj` 的项目目录打开终端。默认页面不需要 Node.js。

```sh
dotnet tool restore
dotnet wivaryn dev
```

看到 **Hello Wivaryn** 桌面窗口后，打开 `wwwroot/index.html`，把 `<h1>Hello Wivaryn</h1>` 改成 `<h1>你好，桌面应用</h1>`。保存后，窗口会自动刷新。

- **停止开发**：在终端按 `Ctrl+C`。关闭窗口可能只是隐藏到托盘。托盘菜单的 **Show window** 可恢复窗口，**Quit** 可退出应用。
- **只运行一次**：执行 `dotnet run` 或在 Visual Studio 中按 F5。此时读取打包进程序的页面，不启动开发服务，修改网页后需重新运行。
- **同时在浏览器预览**：运行 `dotnet wivaryn dev --open-browser`。普通浏览器不能调用桌面窗口里的 C#，请回到应用里测试消息通信。

## 改哪里？

| 想做什么 | 修改位置 |
|---|---|
| 改页面、样式和交互 | `wwwroot/index.html`，也可以单独添加 CSS 和 JavaScript 文件 |
| 改窗口标题和大小 | 在 `wivaryn.json` 中修改 `title`、`width`、`height`，重新运行 |
| 改托盘菜单、启动逻辑或接收网页消息 | `src/Program.cs` |
| 换页面 Logo | `wwwroot/logo.png` |
| 换应用图标 | Windows 使用 `wwwroot/app-icon.ico`，macOS 和 Linux 使用 `wwwroot/app-icon.png` |

更多选项见[窗口配置](https://wivaryn-apps.github.io/wivaryn/window/)和[网页与 C# 通信](https://wivaryn-apps.github.io/wivaryn/browser/#messages)。

## 用 HTML 或 JS 控制窗口（Windows、macOS、Linux）

把下面的标题栏放进 `wwwroot/index.html` 的 `<body>`，无需修改 C#。要替换系统标题栏，在 `wivaryn.json` 中设置 `"useCustomTitleBar": true` 并重启应用。

```html
<header data-wivaryn-drag>
  我的应用
  <button data-wivaryn-action="minimize">最小化</button>
  <button data-wivaryn-action="toggle-maximize">最大化 / 还原</button>
  <button data-wivaryn-action="close">关闭</button>
</header>
```

按住标题栏可拖动，双击可切换最大化。关闭和点击系统关闭按钮一样，默认隐藏到托盘。也可以直接调用 `await wivaryn.window.toggleMaximize()`，或用 `await wivaryn.window.isMaximized()` 查询状态。TypeScript 项目请将根目录的 `wivaryn.d.ts` 纳入 `tsconfig.json` 的 `include`。

仅应用内的内嵌站点和已配置的本机开发站点会自动注入 API。普通浏览器预览时请先判断 `window.wivaryn`。macOS 的最大化使用系统缩放，不进入全屏空间；Linux 的实际窗口状态和拖动行为由桌面窗口管理器决定。

## 发布给其他人

在目标系统上安装 [Native AOT 编译工具](https://learn.microsoft.com/zh-cn/dotnet/core/deploying/native-aot/#prerequisites)，停止开发服务后运行：

```sh
dotnet wivaryn build -o publish
```

打开项目下的 `publish` 目录。Windows 找 `.exe`，macOS 复制整个 `.app`，Linux 可选原生程序或 AppImage。`dotnet build` 只编译项目，不是上述发布命令。

| 项目中的文件 | 在页面中引用 | 发布时 |
|---|---|---|
| `wwwroot/assets/photo.png` | `<img src="/assets/photo.png" alt="照片">` | 嵌入程序 |
| `wwwroot/external/intro.mp4` | `<video src="/external/intro.mp4" controls></video>` | 保留输出中的 `external/` 目录，一起分发 |

默认发布的程序不启动本地 HTTP 服务，也不占用开发端口。页面、图标和 `wivaryn.json` 已嵌入程序。如果在可执行文件旁另放一份 `wivaryn.json`，它会**完整替换**内嵌配置，而不是只覆盖个别字段。

目标电脑仍需要系统网页组件：Windows 使用 WebView2，macOS 自带 WKWebView，Linux 需要 WebKitGTK 4.1，托盘还需要 AppIndicator。参见[部署说明](https://wivaryn-apps.github.io/wivaryn/deployment/#runtime)。

## 常见问题

- **提示端口被占用**：开发地址默认是 `http://127.0.0.1:24173`。把 `wivaryn.json` 的 `dev` 中的 `port` 改为空闲端口，例如 `24174`，再启动。`host` 只允许 `127.0.0.1` 或 `localhost`。
- **每次都想打开浏览器**：把 `dev` 中的 `openBrowser` 改为 `true`，默认是 `false`。
- **没有自动刷新**：确认用的是 `dotnet wivaryn dev`。若终端没有显示开发地址，请检查 `.config/dotnet-tools.json` 中的 CLI 是否支持该模板，再运行 `dotnet tool restore`。
- **页面能打开，API 请求失败**：在[开发者工具](https://wivaryn-apps.github.io/wivaryn/browser/#developer-tools)中查看请求的 `Origin`。开发与发布使用不同地址，后端需要允许对应的[跨域请求](https://wivaryn-apps.github.io/wivaryn/browser/#cors)。
- **子页面找不到图片**：使用 `/assets/photo.png` 这样的根路径。刷新 `/users/123` 之类的页面时，内置服务和内嵌站点会返回首页，缺失的静态资源不会返回首页。

## 可选：使用 Vite

如果 Vite 已经在运行，直接连接它，把地址换成终端实际显示的本机地址：

```sh
dotnet wivaryn dev --dev-url http://127.0.0.1:5173
```

也可以让 CLI 管理 Vite。先确认在 `.csproj` 所在目录能运行 `npm run dev` 和 `npm run build`。只替换 `wivaryn.json` 中的 `dev` 和 `build` 两节，保留其他配置：

```json
{
  "dev": {
    "beforeDevCommand": "npm run dev -- --host 127.0.0.1 --port 5173 --strictPort",
    "devUrl": "http://127.0.0.1:5173",
    "openBrowser": false
  },
  "build": {
    "beforeBuildCommand": "npm run build",
    "frontendDist": "dist"
  }
}
```

- `dotnet wivaryn dev` 会等待 Vite 就绪，最多 60 秒。按 `Ctrl+C` 停止它启动的服务。传入 `--dev-url` 会跳过启动命令。
- `dotnet wivaryn build` 会先构建前端，再从 `dist` 打包。确认构建后存在 `dist/index.html`，外置文件放到 `dist/external/`。桌面图标仍放在 `wwwroot`。
- 这些命令在项目目录中执行，只运行可信配置。直接执行 `dotnet run` 或 `dotnet publish` 不会运行这些前端命令。

[使用文档](https://wivaryn-apps.github.io/wivaryn/) · [GitHub](https://github.com/wivaryn-apps/wivaryn) · [AtomGit](https://atomgit.com/wivaryn-apps/wivaryn) · [Gitee](https://gitee.com/wivaryn-apps/wivaryn)
