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

关闭窗口后应用会留在系统托盘；左键单击托盘图标可显示窗口，右键菜单提供显示和退出操作。Linux 需要桌面环境支持 StatusNotifier 托盘；部分托盘宿主可能将左键用于菜单，可选择菜单中的“Show window”。如果 Linux 托盘不可用，程序会输出错误，关闭窗口时直接退出。窗口激活还可能受到系统焦点策略限制。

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





## 发布单文件


```powershell
```

Linux 和 macOS 上也**无需指定 `-r`**：

```bash
```


Windows 目标机必须安装 Microsoft Edge WebView2 Runtime；macOS 使用系统自带的 WKWebView，无需额外安装；Linux 运行前需要安装 WebKitGTK 4.1。详情见[部署文档](https://wivaryn-apps.github.io/wivaryn/deployment/)。



模板 demo 将 `BrowserOptions.OpenExternalLinksInBrowser` 设为 `true`，因此点击页面中的[Wivaryn 使用文档](https://wivaryn-apps.github.io/wivaryn/)和项目链接会交给系统默认浏览器打开。
