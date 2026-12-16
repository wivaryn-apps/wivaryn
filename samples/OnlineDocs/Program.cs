using Wivaryn;

internal static class Program
{
    private const string DocsUrl = "https://wivaryn-apps.github.io/wivaryn/";

    [STAThread]
    private static int Main()
    {
        try
        {
            using var browser = new BrowserView(new BrowserOptions
            {
                Title = "Wivaryn 使用文档",
                Width = 1280,
                Height = 900,
                EnableDeveloperTools = true,
                OpenExternalLinksInBrowser = false
            });
            if (browser.SupportsWindowManagement)
                browser.SetWindowTheme(dark: false, backgroundRgb: 0xF5F7FA);
            bool docsNavigationStarted = false;
            browser.NavigationCompleted += (_, url) =>
            {
                Console.WriteLine($"Loaded: {url}");
                if (docsNavigationStarted) return;
                docsNavigationStarted = true;
                browser.Navigate(DocsUrl);
            };
            browser.Error += (_, error) => Console.Error.WriteLine(error);
            browser.NavigateToHtml("""
                <!doctype html>
                <html lang="zh-CN">
                <meta charset="utf-8">
                <meta name="viewport" content="width=device-width, initial-scale=1">
                <title>正在加载 Wivaryn 文档</title>
                <style>
                  body {
                    display: grid;
                    min-height: 100vh;
                    margin: 0;
                    place-items: center;
                    background: #f5f7fa;
                    color: #344054;
                    font: 16px system-ui, sans-serif;
                  }
                  main { text-align: center; }
                  .spinner {
                    width: 32px;
                    height: 32px;
                    margin: 0 auto 16px;
                    border: 3px solid #d0d5dd;
                    border-top-color: #2563eb;
                    border-radius: 50%;
                    animation: spin 0.8s linear infinite;
                  }
                  @keyframes spin { to { transform: rotate(360deg); } }
                </style>
                <main>
                  <div class="spinner" aria-hidden="true"></div>
                  <div>正在加载 Wivaryn 在线文档…</div>
                </main>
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