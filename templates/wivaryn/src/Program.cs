using Wivaryn;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        var assembly = typeof(Program).Assembly;
        using var htmlStream = assembly.GetManifestResourceStream("WivarynTemplate.IndexHtml")
            ?? throw new InvalidOperationException("The embedded wwwroot/index.html is missing.");
        using var reader = new StreamReader(htmlStream);
        string html = reader.ReadToEnd();
        using var logoStream = assembly.GetManifestResourceStream("WivarynTemplate.Logo")
            ?? throw new InvalidOperationException("The embedded wwwroot/logo.png is missing.");
        using var logoBytes = new MemoryStream();
        logoStream.CopyTo(logoBytes);
        html = html.Replace("src=\"logo.png\"",
            $"src=\"data:image/png;base64,{Convert.ToBase64String(logoBytes.ToArray())}\"",
            StringComparison.Ordinal);

        string pagePath = Path.Combine(Path.GetTempPath(), $"Wivaryn-{Guid.NewGuid():N}.html");
        File.WriteAllText(pagePath, html, new System.Text.UTF8Encoding(false));
        try
        {
            BrowserOptions options = BrowserOptions.Load();
//-:cnd:noEmit
#if DEBUG
            options.EnableDeveloperTools = true;
#endif
//+:cnd:noEmit
            using var browser = new BrowserView(options);
            if (!browser.SupportsWindowVisibility)
                throw new InvalidOperationException("The native bridge does not support window visibility. Update the Wivaryn package.");
            TrayIcon? CreateTray()
            {
                try
                {
                    return new TrayIcon(new TrayOptions
                    {
                        ToolTip = "Wivaryn",
                        IconPath = Path.Combine(AppContext.BaseDirectory,
                            OperatingSystem.IsWindows() ? "app-icon.ico" : "app-icon.png"),
                        IsTemplateIcon = false
                    });
                }
                catch (InvalidOperationException exception) when (OperatingSystem.IsLinux())
                {
                    Console.Error.WriteLine($"System tray unavailable; closing the window will exit: {exception.Message}");
                    return null;
                }
            }
            using var tray = CreateTray();
            if (tray is not null)
            {
                void ShowWindow()
                {
                    browser.Show();
                    try { browser.Activate(); }
                    catch (InvalidOperationException exception)
                    {
                        Console.Error.WriteLine($"Could not activate the window: {exception.Message}");
                    }
                }
                var show = new TrayMenuItem("Show window");
                show.Click += (_, _) => ShowWindow();
                var quit = new TrayMenuItem("Quit");
                quit.Click += (_, _) => browser.Close();
                tray.SetMenu([show, quit]);
                tray.Click += (_, _) => ShowWindow();
                browser.Closing += (_, e) =>
                {
                    e.Cancel = true;
                    browser.Hide();
                };
            }
            using var timeout = new CancellationTokenSource();
            bool smoke = args.Contains("--smoke-test");
            bool passed = false;
            if (smoke)
            {
                timeout.CancelAfter(TimeSpan.FromSeconds(20));
                browser.NavigationCompleted += (_, _) => browser.ExecuteJavaScript("""
                    const logo = document.getElementById('logo');
                    if (!logo || !document.querySelector('h1')?.textContent.includes('Hello Wivaryn')) {
                        window.external.sendMessage('wivaryn-demo-failed');
                    } else {
                        logo.decode().then(
                            () => window.external.sendMessage('wivaryn-demo-ok'),
                            () => window.external.sendMessage('wivaryn-demo-failed'));
                    }
                    """);
                browser.MessageReceived += (_, message) =>
                {
                    passed = message == "wivaryn-demo-ok";
                    if (passed)
                        Console.WriteLine(message);
                    else
                        Console.Error.WriteLine(message);
                    browser.Close();
                };
            }
            browser.Navigate(new Uri(pagePath).AbsoluteUri);
            browser.Run(timeout.Token);
            return smoke && !passed ? 1 : 0;
        }
        finally
        {
            File.Delete(pagePath);
        }
    }
}
