# 外置资源 / External files

将需要按需读取的大文件放在这里。例如 `wwwroot/external/video.mp4` 会复制到可执行文件旁的 `external/video.mp4`，不会嵌入程序。部署时保留该目录。只放允许网页读取的可信文件。本说明文件不会复制到输出目录。

Put large files here to load them on demand. The template copies this directory (except this README) beside the executable instead of embedding it. Deploy the directory with your application. Only include trusted files intended for the page.

```html
<video src="/external/video.mp4" controls></video>
```

`wwwroot/assets/` 用于 Vite 等工具生成的内嵌资源。使用 History 路由时从站点根目录引用文件，避免深层路径改变相对地址。

`wwwroot/assets/` is embedded for Vite and other bundlers. Use root-relative paths with History routing so nested routes resolve the same files.
