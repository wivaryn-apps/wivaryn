# 快速开始

本页将从安装项目模板开始，创建并运行第一个 Wivaryn 应用。

## 1. 准备环境

需要安装：

- .NET SDK 8、9、10 或 11（选择不低于项目目标框架的版本）。
- Windows：需要 Microsoft Edge WebView2 Runtime。大多数 Windows 10/11 设备已安装；如果目标机没有，请从 [微软 WebView2 下载页](https://developer.microsoft.com/microsoft-edge/webview2/)下载并安装。
- Linux：WebKitGTK 4.1；使用系统托盘时还需要 AppIndicator 运行时。
- macOS：系统自带 WKWebView。

### 安装 .NET SDK {#install-dotnet-sdk}

先检查 SDK 版本：

```sh
dotnet --version
dotnet --list-sdks
```

如果命令不可用或没有可用的 SDK，请从 [.NET 下载页面](https://dotnet.microsoft.com/download/dotnet)安装适合操作系统和架构的 **SDK** 8、9、10 或 11，然后重新打开终端检查。SDK 版本不能低于项目目标框架；模板默认目标框架是 .NET 8。

**开发和构建需要 SDK**：仅安装 Runtime 无法安装模板或构建项目；SDK 已包含对应版本的 Runtime。只运行应用时，通常只需兼容的 Runtime；默认模板允许使用更高主版本的运行时。NativeAOT 发布的应用通常无需另装 .NET Runtime，但仍需满足系统 WebView 等平台依赖。

如果提示找不到 `dotnet`，请检查安装是否完成以及 `PATH` 是否包含 .NET 安装目录。如果已安装 SDK 但 `dotnet --version` 仍报错，请查看当前目录或其上级目录是否有 `global.json` 限制 SDK 版本。运行本仓库示例时，根目录的 `global.json` 要求 10.0.400 或更高的 10.0 正式版 SDK。

也可以使用微软的跨平台工具 [dotnetup](https://learn.microsoft.com/dotnet/core/tools/dotnetup/getting-started)安装和管理 SDK；该工具目前处于公开预览。请按官方说明安装 `dotnetup` 并运行 `dotnetup init`，选择需要的 SDK 版本。Windows 默认的 `everywhere` 模式会修改系统 `PATH` 并可能影响已有 .NET 安装；如需避免这些影响，可在自定义设置中选择 `shell` 模式。完成设置后重新打开终端验证。

Windows 上创建 WebView 的线程必须是 STA 线程；模板已在 `Main` 上标记 `[STAThread]`。如果手动创建入口点，也要保留此特性。

## 2. 安装模板并创建项目

根据 `dotnet --version` 显示的 SDK 版本，选择以下命令安装最新模板包，包括预览版：

```bash
# .NET SDK 8 或 9
dotnet new install 'Wivaryn::*-*'

# .NET SDK 10 或 11
dotnet new install 'Wivaryn@*-*'
```

SDK 9.0.200 及以上也支持 `@`，可使用后一条命令避免 `::` 弃用提示。

Windows、Linux 和 macOS 上均可使用以下命令创建项目：

```sh
dotnet new wivaryn -n MyWivarynApp -o MyWivarynApp
```

`-n` 用于指定生成的项目名称，`-o` 用于指定输出目录；请将 `MyWivarynApp` 替换为自己的项目名称。

默认目标框架为 .NET 8。在 Windows、Linux 和 macOS 上，都可以用 `--framework` 选择其他受支持框架；请确认已安装不低于目标框架版本的 SDK：

```sh
dotnet new wivaryn -n MyWivarynApp -o MyWivarynApp --framework net9.0
dotnet new wivaryn -n MyWivarynApp -o MyWivarynApp --framework net10.0
dotnet new wivaryn -n MyWivarynApp -o MyWivarynApp --framework net11.0
```

已有项目可在项目目录中添加或更新到最新兼容版本（包含预览版）：

```powershell
dotnet add package Wivaryn --prerelease
```

命令会将选中的版本写入项目文件；后续更新需要重新运行命令。

进入项目目录：

```sh
cd MyWivarynApp
```

开发时运行热重载：

```sh
dotnet wivaryn dev
```

发布 NativeAOT 单文件：

```sh
dotnet wivaryn build
```

模板默认启用 NativeAOT，并将前端文件嵌入应用。应用使用系统 WebView，无需打包 Chromium 内核，因此发布包更小。修改网页后重新运行即可验证界面。

### 使用命令行工具 {#command-line-tools}

创建项目时确认安装[独立发布的 Wivaryn CLI NuGet 工具](https://www.nuget.org/packages/Wivaryn.Cli)，即可在项目目录使用以下命令。Visual Studio 用户也可以直接按 F5 运行，不需要安装 CLI。CLI 以 .NET 8 为目标，未安装 .NET 8 时允许使用更高大版本运行时启动；应用本身仍需目标框架对应的 SDK 和运行时：

```powershell
dotnet wivaryn dev
dotnet wivaryn build
```

`dev` 调用 `dotnet watch run`；`build` 调用 `dotnet publish -c Release`，默认使用模板配置的当前平台 RID，生成 NativeAOT 单文件。可传入 `-r` 指定目标 RID、`-o` 指定输出目录。macOS 上，`build` 会自动将发布结果打包为 `<输出目录>/<项目名>.app`，并根据 `wivaryn.json` 的 `macIcon`（或 `icon`）生成 Finder 图标；默认模板已配置示例图标。

Linux x64 / ARM64 上，默认模板会同时生成 ELF 和 AppImage。CLI 按架构自动还原 NuGet 工具包，无需手动安装 `appimagetool`。可用 `--format elf` 或 `--format appimage` 只发布一种格式。详见 [Linux 发布：ELF 和 AppImage](deployment.md#linux-publish)。

Test、UAT、Prod 部署都使用 `build`。新模板的 Debug 构建默认启用开发者工具，Release 默认关闭；需要时可用 `dotnet wivaryn build -devtools` 显式启用。启用该选项的 macOS 构建包含 WebKit 私有 API helper，不适用于 Mac App Store。

模板工具清单指定了 CLI 版本；如果创建项目时未恢复 CLI，可在项目目录手动恢复。也可在确认兼容后指定版本更新：

```powershell
# 恢复清单中指定的版本
dotnet tool restore

# 更新到指定版本
dotnet tool update Wivaryn.Cli --local --version <版本号>
```

检出已有项目后，可运行 `dotnet tool restore` 恢复项目指定的 CLI 版本。

维护者发布 Wivaryn 包前，应在仓库的 [Directory.Build.props](https://github.com/wivaryn-apps/wivaryn/blob/main/Directory.Build.props) 中设置已发布、兼容的 `WivarynCliVersion`。打包时该版本写入模板的工具清单；发布工作流会验证模板能恢复并启动该 CLI。

## 3. 运行仓库示例和模板项目

克隆仓库后，可在仓库根目录运行：

```powershell
dotnet run --project .\samples\OnlineDocs\OnlineDocs.csproj
dotnet run --project .\samples\Standalone\Standalone.csproj
dotnet run --project .\samples\TrayDemo\TrayDemo.csproj
dotnet run --project .\templates\wivaryn\WivarynTemplate.csproj
dotnet run --project .\samples\CustomWindow\CustomWindow.csproj
```

`OnlineDocs` 加载在线 Wivaryn 使用文档，需要网络连接。`CustomWindow` 示例使用 Windows 专属能力。`OnlineDocs`、`Standalone`、`TrayDemo` 和模板项目是跨平台的，但各平台仍需要对应的 WebView/桌面运行时。运行 NativeAOT 项目时，首次构建可能需要本机平台的 C/C++ 编译工具链。

仓库示例和新模板的 Debug 构建默认启用开发者工具。启用开发者工具时，macOS 需要 13.3 或更高版本。各平台的打开方式和生产环境注意事项见[开发者工具](browser.md#developer-tools)。

## 4. 下一步

- 想加载远程网页或直接提供 HTML：阅读[浏览器窗口与消息通信](browser.md)。
- 想把 HTML、CSS、JavaScript 随应用一起发布，并调用 C#：阅读[本地 Web 应用与命令](local-app.md)。
- 准备分发程序：阅读[托盘、发布与平台说明](deployment.md)。

## 常见创建问题

### `No templates or subcommands found`

确认模板安装成功：

```powershell
dotnet new list wivaryn
```

如需重新安装，请使用上方与 SDK 版本对应的安装命令。

### 找不到 .NET SDK

执行 `dotnet --list-sdks` 检查 SDK。目标 `net10.0` 或 `net11.0` 时，机器必须安装相应版本或更高版本的 SDK；仅安装运行时不够。

使用 SDK 10.0.400 发布 NativeAOT 时，模板为 .NET 8、9、10 分别选择 8.0.34、9.0.23、10.0.16，以避开 GHSA-p3jp-9v83-76w9。显式指定的 `RuntimeFrameworkVersion` 优先。正式版 .NET 11 已包含修复，使用 SDK 默认补丁版本。仓库根目录的 `global.json` 选择 SDK 10；验证 .NET 11 时，请在仓库外生成项目并切换到该目录运行 `dotnet --version`，确认使用 SDK 11 或更高版本。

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
