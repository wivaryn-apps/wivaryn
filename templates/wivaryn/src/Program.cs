using Wivaryn;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        BrowserOptions options = BrowserOptions.Load();
        Uri? devUrl = null;
//-:cnd:noEmit
#if DEBUG
        options.EnableDeveloperTools = true;
        if (Environment.GetEnvironmentVariable("WIVARYN_DEV_URL") is string address)
            devUrl = new Uri(address, UriKind.Absolute);
#endif
//+:cnd:noEmit
        bool smoke = args.Contains("--smoke-test");
        if (smoke) options.UseCustomTitleBar = true;
        using var browser = new BrowserView(options);
        TrayIcon? CreateTray()
        {
            try
            {
                return new TrayIcon(new TrayOptions
                {
                    ToolTip = "Wivaryn",
                    IconPath = options.GetPlatformIconPath(),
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
        bool passed = false;
        if (smoke)
        {
            bool closeRequested = false;
            browser.Closing += (_, e) => { closeRequested = true; e.Cancel = true; };
            timeout.CancelAfter(TimeSpan.FromSeconds(20));
            browser.Error += (_, message) => throw new InvalidOperationException(message);
            browser.NavigationCompleted += (_, url) =>
            {
                var expected = devUrl ?? new Uri(OperatingSystem.IsWindows()
                    ? "https://wivaryn.localhost/index.html" : "wivaryn://localhost/index.html");
                if (devUrl is null)
                {
                    var route = new Uri(expected, "/users/123?tab=1");
                    if (new Uri(url) == expected)
                    {
                        browser.Navigate(route.AbsoluteUri);
                        return;
                    }
                    expected = route;
                }
                if (new Uri(url) != expected)
                    throw new InvalidOperationException($"Unexpected page URL: {url}");
                browser.ExecuteJavaScript("""
                    const logo = document.getElementById('logo');
                    if (!logo || !document.querySelector('h1')?.textContent.includes('Hello Wivaryn')) {
                        window.external.sendMessage('wivaryn-demo-failed');
                    } else {
                        void logo.decode().then(async () => {
                            const api = window.wivaryn.window;
                            await api.maximize();
                            if (typeof await api.isMaximized() !== 'boolean') throw new Error('Invalid window state');
                            await api.restore();
                            await api.close();
                            await api.show();
                        }).then(
                            () => window.external.sendMessage('wivaryn-demo-ok'),
                            error => window.external.sendMessage('wivaryn-demo-failed: ' + error));
                    }
                    """);
            };
            browser.MessageReceived += (_, message) =>
            {
                passed = closeRequested && message == "wivaryn-demo-ok";
                if (passed)
                    Console.WriteLine(message);
                else if (!closeRequested && message == "wivaryn-demo-ok")
                    Console.Error.WriteLine("The window close request did not reach the application.");
                else
                    Console.Error.WriteLine(message);
                browser.Close();
            };
        }
        if (devUrl is not null)
            browser.NavigateToDevelopmentServer(devUrl);
        else
        {
            string external = Path.Combine(AppContext.BaseDirectory, "external");
            browser.NavigateToEmbeddedSite(typeof(Program).Assembly, assetsDirectory: null,
                externalDirectory: Directory.Exists(external) ? external : null);
        }
        browser.Run(timeout.Token);
        return smoke && !passed ? 1 : 0;
    }
}
