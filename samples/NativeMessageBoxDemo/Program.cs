using Wivaryn;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        try
        {
            BrowserOptions options = BrowserOptions.Load();
            using var browser = new BrowserView(options);
            if (!browser.SupportsWindowVisibility)
                throw new InvalidOperationException("显示窗体需要支持窗口显示的原生桥接库，请重新构建原生桥接库。");
            using var tray = new TrayIcon(new TrayOptions
            {
                ToolTip = "Wivaryn 原生消息框示例",
                IconPath = Path.Combine(AppContext.BaseDirectory,
                    OperatingSystem.IsWindows() ? "app-icon.ico" : "app-icon.png"),
                IsTemplateIcon = false
            });
            tray.Error += (_, error) => Console.Error.WriteLine(error);
            if (OperatingSystem.IsWindows())
                tray.SetMenuTheme(dark: false);
            void ShowWindow()
            {
                browser.Show();
                try { browser.Activate(); }
                catch (InvalidOperationException exception)
                {
                    Console.Error.WriteLine($"无法激活窗体：{exception.Message}");
                }
            }
            browser.Closing += (_, e) =>
            {
                e.Cancel = true;
                browser.Hide();
            };
            var show = new TrayMenuItem("显示窗体");
            show.Click += (_, _) => ShowWindow();
            var quit = new TrayMenuItem("退出");
            quit.Click += (_, _) => browser.Close();
            tray.SetMenu([show, quit]);
            tray.Click += (_, _) => ShowWindow();
            browser.MessageReceived += (_, message) =>
            {
                if (message == "show-warning")
                {
                    NativeMessageBox.Show(
                        browser,
                        "操作无法完成。",
                        "提示",
                        NativeMessageBoxIcon.Warning);
                }
            };
            browser.Error += (_, error) => Console.Error.WriteLine(error);
            browser.NavigateToHtml("""
                <!doctype html>
                <html lang="zh-CN">
                <head>
                  <meta charset="utf-8">
                  <meta name="viewport" content="width=device-width, initial-scale=1">
                  <title>Wivaryn 原生消息框示例</title>
                  <style>
                    body { font: 16px system-ui, sans-serif; margin: 3rem; line-height: 1.6; }
                    button { padding: .6rem 1rem; cursor: pointer; }
                  </style>
                </head>
                <body>
                  <h1>原生消息框</h1>
                  <p>点击按钮，显示属于主窗口的系统警告框。</p>
                  <p>关闭窗口后会隐藏到托盘，左键单击托盘图标可重新显示；通过托盘菜单退出程序。</p>
                  <button type="button" onclick="window.external.sendMessage('show-warning')">显示警告框</button>
                </body>
                </html>
                """);
            browser.Run();
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }
}
