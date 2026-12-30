# 快速开始

跟着前 3 步，创建一个显示 **Hello Wivaryn** 的桌面窗口，再把页面改成自己的内容。默认项目不需要 Node.js，也不用下载 Wivaryn 源码。

## 1. 检查运行环境 {#install-dotnet-sdk}

打开终端，查看 .NET SDK 版本：

```sh
dotnet --version
```

如果没有显示版本号，先安装 [.NET SDK](https://dotnet.microsoft.com/download/dotnet) 8、9、10 或 11，然后重新打开终端。请选 **SDK**，只安装 Runtime 不能创建项目。

| 系统 | 还需要准备什么 |
|---|---|
| Windows | 大多数设备已有 WebView2。缺少时安装 [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)。 |
| macOS | 系统自带 WKWebView。模板默认开启调试工具，调试时需要 macOS 13.3 或更高版本。 |
| Linux | 在图形桌面中运行，安装 [WebKitGTK 4.1 和托盘依赖](deployment.md#runtime)。 |

## 2. 安装模板

**按上一步的版本号只选一条命令。** 下面的命令会安装最新可用模板，包括预览版。

**SDK 9.0.200 及以上（包括 10 和 11）：**

```sh
dotnet new install "Wivaryn@*-*"
```

**SDK 8 或低于 9.0.200 的 SDK 9：**

```sh
dotnet new install "Wivaryn::*-*"
```

## 3. 创建、运行并修改首页

在你准备存放项目的目录执行以下命令。如果提示是否运行 `dotnet tool restore`，可选择允许，它会下载项目指定的命令行工具。

```sh
dotnet new wivaryn -n MyWivarynApp -o MyWivarynApp
cd MyWivarynApp
dotnet run
```

看到 **Hello Wivaryn** 窗口就成功了。使用 Visual Studio 时，也可以打开生成的 `MyWivarynApp.csproj`，按 **F5** 运行。

1. 退出应用。关闭窗口后如果程序还在托盘里，打开托盘菜单，选择 **Quit**。选择 **Show window** 可以重新显示窗口。
2. 打开 `wwwroot/index.html`，将 `<h1>Hello Wivaryn</h1>` 改成 `<h1>我的第一个应用</h1>`，保存。
3. 在同一项目目录再次运行 `dotnet run`。窗口中应显示新的文字。

| 想修改什么 | 在哪里改 |
|---|---|
| 页面内容、样式、按钮 | `wwwroot/index.html` |
| 窗口标题、宽高和图标 | [项目根目录的 `wivaryn.json`](window.md) |
| 启动逻辑、托盘菜单、接收网页消息 | [`src/Program.cs`](browser.md#messages) |

模板默认使用 .NET 8。如果希望新项目使用 .NET 10，在创建命令末尾加 `--framework net10.0`。也可以选 `net9.0` 或 `net11.0`，SDK 版本不能低于所选版本。

## 4. 开发时自动刷新 {#command-line-tools}

以下命令都在**包含 `.csproj` 的目录**运行。第一条恢复项目指定的 [Wivaryn CLI](https://www.nuget.org/packages/Wivaryn.Cli)，第二条启动应用并监听文件变化。

```sh
dotnet tool restore
dotnet wivaryn dev
```

按 **Ctrl+C** 停止开发服务。只关闭窗口不会停止文件监听。修改 C# 代码时，`dotnet watch` 会尝试热重载，部分改动需要重启。

> **先确认模板版本。** 如果 `wivaryn.json` 没有 `dev` 和 `build` 两节（例如 NuGet 的 `0.2.0-preview` 模板），仍可使用 `dotnet run`。下面的内置开发服务和 Vite 配置需要配套的新版模板、框架和 CLI。用 `dotnet wivaryn dev --help` 查看是否支持 `--dev-url`。仅更新 CLI 不会改写已生成的项目。

新版模板默认在 `http://127.0.0.1:24173` 提供页面。修改 `wwwroot/index.html` 并保存，桌面窗口和已打开的浏览器页面会自动刷新。

| 需要 | 做法 |
|---|---|
| 同时打开系统浏览器 | `dotnet wivaryn dev --open-browser`。浏览器可预览页面，但不能调用桌面窗口里的 C#。 |
| 每次都打开浏览器 | 把 `wivaryn.json` 的 `dev` 中的 `openBrowser` 改为 `true`。 |
| 端口已被占用 | 把 `dev` 中的 `port` 改成空闲端口，例如 `24174`，再启动。`host` 只支持 `127.0.0.1` 或 `localhost`。 |
| 不启动开发服务 | 使用 `dotnet run` 或 F5，修改网页后重新运行。 |

### 单独安装 CLI {#install-cli}

[Wivaryn CLI](https://www.nuget.org/packages/Wivaryn.Cli) 是独立的 .NET 工具，不必安装模板或克隆源码。推荐在已有项目的 `.csproj` 目录安装为**项目本地工具**。如果项目没有 `.config/dotnet-tools.json`，先创建工具清单；已有清单则跳过第一条命令：

```sh
dotnet new tool-manifest
dotnet tool install Wivaryn.Cli --local --prerelease
dotnet wivaryn --version
```

`--prerelease` 允许安装预览版。将工具清单提交到版本控制，其他开发者或 CI 在项目目录运行 `dotnet tool restore` 即可还原清单指定的版本。如果清单已经包含 `Wivaryn.Cli`，直接运行 `dotnet tool restore`，无需再次安装；要更新版本，可运行 `dotnet tool update Wivaryn.Cli --local --prerelease`。

也可以为当前用户安装**全局工具**，然后在项目目录运行：

```sh
dotnet tool install Wivaryn.Cli --global --prerelease
wivaryn --version
wivaryn dev
```

全局工具使用 `wivaryn` 命令，不会写入项目工具清单；本地工具使用 `dotnet wivaryn`，版本由清单固定。若找不到全局命令，请检查 [.NET 工具目录是否在 PATH 中](https://learn.microsoft.com/dotnet/core/tools/troubleshoot-usage-issues#global-tools)。

单独安装 CLI 不会添加 `Wivaryn` 应用包或生成项目；开发和发布仍需在已有 Wivaryn 项目中进行。旧版 CLI 的运行时要求见[常见问题](#cli-net-8)。

## 5. 发布给其他人 {#publish}

先停止开发服务，按[发布指南](deployment.md#publish)安装当前系统需要的编译工具。在项目目录执行：

```sh
dotnet wivaryn build -o publish
```

打开项目下的 `publish` 目录。Windows 运行 `MyWivarynApp.exe`，macOS 打开 `MyWivarynApp.app`，Linux 运行 `MyWivarynApp` 或 [AppImage](deployment.md#linux-publish)。如果有外置文件夹，记得一起复制。发布后的应用不需要开发服务器。

## 可选：接入 Vue、React 等 Vite 项目 {#vite}

**只写 HTML、CSS 和 JavaScript 可以跳过本节。** 下面两种方式任选一种。

**已有正在运行的 Vite 服务：** 保持前端终端打开，在 Wivaryn 项目目录运行以下命令，把地址替换为 Vite 打印的实际地址：

```sh
dotnet wivaryn dev --dev-url http://127.0.0.1:5173
```

**让 CLI 自动启动和构建 Vite：** 以下示例假设 `package.json` 与 `.csproj` 在同一目录，前端依赖已安装，并且 `npm run dev` 和 `npm run build` 可单独运行。只替换 `wivaryn.json` 中的 `dev` 和 `build` 两节，保留其他窗口配置。

```json
{
  "dev": {
    "beforeDevCommand": "npm run dev -- --host 127.0.0.1 --port 5173 --strictPort",
    "devUrl": "http://127.0.0.1:5173"
  },
  "build": {
    "beforeBuildCommand": "npm run build",
    "frontendDist": "dist"
  }
}
```

- `dotnet wivaryn dev` 先启动 Vite，最多等待 60 秒，服务就绪后打开窗口。前端热更新由 Vite 处理。按 Ctrl+C 会停止 CLI 启动的服务。指定 `--dev-url` 则跳过启动命令。
- `dotnet wivaryn build -o publish` 先执行 `npm run build`，再打包 `dist`。`frontendDist` 必须指向包含 `index.html` 的项目子目录，不需要把文件复制到 `wwwroot`。
- 若启动超时，检查终端中 Vite 的地址与 `devUrl` 是否一致。只支持本机 HTTP(S) 地址。两个命令都在项目目录中通过系统 Shell 执行，请先确认配置可信。

## 可选：已有 .NET 项目或仓库示例

为已有 .NET 项目添加 WebView，可以在项目目录运行 `dotnet add package Wivaryn --prerelease`，再参考[创建窗口](browser.md)。这不会生成模板或安装 CLI。

只想看示例可以直接[浏览示例代码](index.md#samples)。如果已克隆仓库，在仓库根目录运行下面任意一条命令。仓库使用 `global.json` 选择 SDK，需要 10.0.400 或更高的 10.0 正式版 SDK。

```sh
dotnet run --project samples/OnlineDocs
dotnet run --project samples/Standalone
dotnet run --project samples/TrayDemo
dotnet run --project samples/CustomWindow
```

`OnlineDocs` 加载在线 Wivaryn 使用文档，需要网络连接。`CustomWindow` 演示如何用 HTML 和 JavaScript [自定义标题栏](window.md)。这些示例和模板项目均为跨平台应用，各平台仍需要对应的 WebView/桌面运行时。运行 NativeAOT 项目时，首次构建可能需要本机平台的 C/C++ 编译工具链。

仓库示例和新模板的 Debug 构建默认启用开发者工具。启用开发者工具时，macOS 需要 13.3 或更高版本。各平台的打开方式和生产环境注意事项见[开发者工具](browser.md#developer-tools)。

## 下一步

- 想加载远程网页或直接提供 HTML：阅读[浏览器窗口与消息通信](browser.md)。
- 想让网页调用 C#：跨平台使用[双向消息](browser.md#messages)，Windows 还可使用[带白名单的命令](local-app.md)。
- 准备分发程序：阅读[托盘、发布与平台说明](deployment.md)。

## 常见创建问题

### 找不到 `dotnet wivaryn` 命令

确认当前目录包含 `.csproj` 和 `.config/dotnet-tools.json`，运行 `dotnet tool restore`。如果项目没有工具清单，先执行 `dotnet new tool-manifest`，再执行 `dotnet tool install Wivaryn.Cli --local --prerelease`。这只安装命令行工具，不会改写项目源码。

### `No templates or subcommands found`

确认模板安装成功：

```powershell
dotnet new list wivaryn
```

如需重新安装，请使用上方与 SDK 版本对应的安装命令。

### 找不到 .NET SDK

执行 `dotnet --list-sdks` 检查 SDK。目标 `net10.0` 或 `net11.0` 时，机器必须安装相应版本或更高版本的 SDK；仅安装运行时不够。

如果已安装正确的 SDK，重新打开终端，在项目目录运行 `dotnet --version`。若版本仍不符合预期，检查当前目录或上级目录的 `global.json` 是否限定了 SDK 版本。

### 发布提示引用的 `src\Wivaryn\Wivaryn.csproj` 不存在

这是旧模板生成的仓库相对项目引用，不是 CLI 还原失败。独立应用应使用 NuGet 包，无需克隆 Wivaryn 源码。删除生成项目文件中指向 `..\..\src\Wivaryn\Wivaryn.csproj` 的 `ProjectReference`，然后在项目目录运行：

```powershell
dotnet add package Wivaryn --prerelease
dotnet wivaryn build
```

如果项目已有带条件的 `Wivaryn` `PackageReference`，请先删除其 `Condition`，让包引用始终生效。本地开发版模板应使用同次构建的 `Wivaryn` 包，并配置相应的本地 NuGet 源，避免使用缺少新 API 的旧包。更新 CLI 不会修改已生成的项目文件。

### CLI 提示必须安装 .NET 8，但机器已安装更新版本

如果错误指向工具目录中的 `Wivaryn.Cli.dll`，说明失败的是 CLI 启动，而不是应用发布。旧版 CLI（如 `0.1.0-preview3`）默认不能使用更高大版本运行时；应用的 `dotnet publish` 成功不会改变 CLI 的运行时要求。

可并行安装与当前架构匹配的 .NET 8 运行时，或更新到包含运行时向前兼容配置的 CLI 版本。macOS/Linux 上也可先仅对本次命令允许跨大版本运行：

```bash
DOTNET_ROLL_FORWARD=Major dotnet wivaryn dev
```

此环境变量会被开发子进程继承，适合临时验证；它不等于已验证应用在新运行时上的全部兼容性。长期使用应安装应用目标框架对应的运行时，或将项目目标框架改为已安装且受支持的版本。仅安装 .NET 11 时，新项目可通过 `dotnet new wivaryn -n MyWivarynApp --framework net11.0` 创建。

### Windows 上创建窗口失败

确认程序运行在 STA 线程，并安装 Microsoft Edge WebView2 Runtime。模板入口点已经包含 `[STAThread]`。

### Linux / Ubuntu 启动排障 {#linux-ubuntu-startup}

#### WebKit 报 `GLIBC_PRIVATE` / `__libc_pthread_init`

如果日志同时出现系统的 `WebKitNetworkProcess` 和 `/snap/core20/current/.../libpthread.so.0`，说明 WebKit 子进程加载了 Snap 中的 `libpthread`，与系统 glibc 不兼容。随后出现的 `WebKit encountered an internal error` 是网络子进程退出后的错误，不代表应用没有编译成功。

即使 .NET 安装在 `~/.dotnet` 而不是 Snap 中，Snap 版 VS Code 的终端仍可能通过 `GTK_PATH`、`GTK_EXE_PREFIX`、`GTK_IM_MODULE_FILE` 或 `GIO_MODULE_DIR` 注入 Snap 模块路径；只清除 `LD_LIBRARY_PATH` / `LD_PRELOAD` 不一定能解决。

CLI 的 Linux `dev` 启动逻辑会根据上述变量对应的 `_VSCODE_SNAP_ORIG` 标记恢复原值；原值为空时仅从子进程环境移除该变量。没有对应标记的变量保持不变，不修改当前终端、`build` 或 `publish` 的环境。此修复需要包含该改动的 CLI 版本，仅更新 `Wivaryn` 应用包不会更新已安装的 CLI。

尚未使用包含修复的 CLI、且确认上述四个变量由 Snap VS Code 注入时，可在同一项目目录临时验证完整的 `dev` 流程：

```bash
env -u GTK_PATH -u GTK_EXE_PREFIX -u GTK_IM_MODULE_FILE -u GIO_MODULE_DIR \
  dotnet wivaryn dev
```

如果仍失败，继续检查：

1. 关闭当前运行，从 Ubuntu 系统终端启动，不要使用 Snap 版 IDE 的集成终端。
2. 检查 `command -v dotnet` 和 `readlink -f "$(command -v dotnet)"`。如果 SDK 来自 `/snap/`，请改用非 Snap 安装的 .NET SDK，并确认当前终端选择的是该 SDK。
3. 如果仍继承了动态库环境变量，可在项目目录中仅对本次启动移除它们：

   ```bash
   env -u LD_LIBRARY_PATH -u LD_PRELOAD dotnet wivaryn dev
   ```

不要删除、替换或软链接系统/Snap 中的 `libc`、`libpthread`，也不要通过禁用 WebKit 沙箱处理此问题。如果清理后仍报错，请提供 Ubuntu 版本、`dotnet --info` 以及以下环境检查结果（分享前检查并隐藏敏感信息）：

```bash
printenv | grep -E '^(LD_|SNAP|GTK_|GIO_|LIBGL_|WEBKIT_)'
```

#### 虚拟机出现 DRI2 / DRI3 或 `No 3D enabled`

这些是显卡加速相关警告，与上面的 glibc 冲突不同；应先解决库冲突。可检查虚拟机的 3D 加速和来宾图形驱动。如果仍有渲染失败或空白窗口，可临时尝试软件渲染：

```bash
env -u LD_LIBRARY_PATH -u LD_PRELOAD \
  LIBGL_ALWAYS_SOFTWARE=1 WEBKIT_DISABLE_DMABUF_RENDERER=1 \
  dotnet wivaryn dev
```

该设置仅用于本次启动排障，软件渲染可能降低性能，不建议未经验证就设为全局环境变量。

#### 为什么 `dev` 会重启应用而不是热重载？

`dotnet wivaryn dev` 调用 `dotnet watch run`，默认以 JIT 方式运行。新模板在 Debug 配置下不再默认启用 `PublishAot`，无需还原 NativeAOT 编译器；Release 发布仍默认启用 NativeAOT。

如果旧项目在 Debug 下也启用了 `PublishAot`，`dotnet watch` 可能提示不支持热重载，并在文件变化时重启应用。这个提示与上面的 glibc 冲突无关。要在本次开发会话中启用热重载，可以临时覆盖该属性：

```bash
dotnet wivaryn dev --property:PublishAot=false
```

请使用完整的 `--property`，因为 `dotnet watch` 可能将 `-p` 解析为 `--project`。该参数不会更改项目的 NativeAOT 发布配置。对于 .NET 不支持热重载的修改，仍需重启应用。
