# 静态资源

将页面运行时需要从磁盘读取的资源文件放在这里，例如图片、视频、音频及其他文件。构建和发布会保留目录结构，将这些文件复制到应用可执行文件旁的 `assets/` 目录。例如，`wwwroot/assets/video.mp4` 会复制为可执行文件旁的 `assets/video.mp4`。在 `wwwroot/index.html` 中使用 `assets/` 开头的相对路径引用：

```html
<video src="assets/video.mp4" controls></video>
<img src="assets/image.png" alt="">
<audio src="assets/audio.mp3" controls></audio>
```

模板会将可执行文件所在目录设为页面相对 URL 的基准，因此无需在 HTML 中写入开发机上的绝对路径。图片、音频及其他类型资源也可用相同方式引用。

## 发布时的资源处理

`dotnet wivaryn build` 发布 NativeAOT 单文件可执行程序，但本目录中的文件**不会嵌入该可执行文件**。它们会复制到发布输出中的 `assets/` 目录，运行时必须保留在应用可执行文件旁，页面才能读取。`dotnet run` 也会将它们复制到构建输出目录。

除 `wwwroot/assets/` 外，模板会将 `wwwroot/` 下的所有文件嵌入应用。`wwwroot/index.html` 是默认入口，TypeScript 文件会以源文件形式嵌入，不会自动编译。默认的 `wivaryn.json` 配置也会嵌入应用。Release 构建可从可执行文件中读取这些资源；Debug 构建还会将配置和图片文件复制到构建输出目录，供开发时使用。

---

# Static assets

Put resource files that the page needs to load from disk at runtime here, such as images, video, audio, and other files. Building and publishing preserve the directory structure and copy these files to the `assets/` directory beside the application executable. For example, `wwwroot/assets/video.mp4` is copied to `assets/video.mp4` beside the application executable. Reference it from `wwwroot/index.html` with a relative path beginning with `assets/`:

```html
<video src="assets/video.mp4" controls></video>
<img src="assets/image.png" alt="">
<audio src="assets/audio.mp3" controls></audio>
```

The template sets the executable directory as the base for page-relative URLs, so there is no need to use a development-machine absolute path in the HTML. Images, audio, and other resource types can be referenced the same way.

## Publishing behavior

`dotnet wivaryn build` publishes a NativeAOT single-file executable, but files in this directory are **not embedded in that executable**. They are copied to the publish output under `assets/` and must remain there beside the application executable for the page to load them. `dotnet run` also copies them to the build output.

The template embeds every file under `wwwroot/`, except for files under `wwwroot/assets/`. `wwwroot/index.html` is the default entry point, and TypeScript files are embedded as source without being compiled automatically. The default `wivaryn.json` configuration is also embedded. In Release, these resources are available from the executable; Debug also copies the configuration and image files to the build output for development.
