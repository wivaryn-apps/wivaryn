using Wivaryn;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            bool smoke = args.Contains("--smoke-test");
            bool passed = false;
            using var timeout = new CancellationTokenSource();
            using var view = new BrowserView(BrowserOptions.Load());
            if (OperatingSystem.IsWindows())
            {
                view.SetWindowTheme(false, 0xF7F8FA);
                view.MessageReceived += (_, message) =>
                {
                    if (message == "system-menu") view.ShowSystemMenu();
                    else if (message.StartsWith("resize-", StringComparison.Ordinal))
                        view.BeginResize(message switch
                        {
                            "resize-left" => BrowserResizeEdge.Left,
                            "resize-right" => BrowserResizeEdge.Right,
                            "resize-top" => BrowserResizeEdge.Top,
                            "resize-top-left" => BrowserResizeEdge.TopLeft,
                            "resize-top-right" => BrowserResizeEdge.TopRight,
                            "resize-bottom" => BrowserResizeEdge.Bottom,
                            "resize-bottom-left" => BrowserResizeEdge.BottomLeft,
                            "resize-bottom-right" => BrowserResizeEdge.BottomRight,
                            _ => throw new InvalidOperationException($"Unknown resize command: {message}")
                        });
                };
            }
            if (smoke)
            {
                timeout.CancelAfter(TimeSpan.FromSeconds(25));
                view.NavigationCompleted += (_, _) => view.ExecuteJavaScript("""
                    void (async () => {
                        const button = document.getElementById('maximize');
                        if (getComputedStyle(document.querySelector('.titlebar')).display !== 'flex')
                            throw new Error('Missing title bar stylesheet');
                        button.click();
                        await updateWindowState();
                        if (window.chrome?.webview && (button.title !== '还原' ||
                            document.querySelectorAll('.resize').length !== 8))
                            throw new Error('Maximize or resize handles failed');
                        document.querySelector('[data-wivaryn-drag]').dispatchEvent(
                            new MouseEvent('dblclick', { bubbles: true }));
                        await updateWindowState();
                        if (window.chrome?.webview && button.title !== '最大化')
                            throw new Error('Restore failed');
                        window.external.sendMessage('smoke-ok');
                    })().catch(error => window.external.sendMessage(String(error)));
                    """);
                view.MessageReceived += (_, message) =>
                {
                    if (message != "smoke-ok") throw new InvalidOperationException(message);
                    passed = true;
                    view.Close();
                };
            }
            view.NavigateToEmbeddedSite(typeof(Program).Assembly);
            BrowserApplication.Run(timeout.Token);
            if (smoke && passed) Console.WriteLine("custom-window-ok");
            return smoke && !passed ? 1 : 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }
}
