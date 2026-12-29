using Wivaryn;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        using var browser = new BrowserView(BrowserOptions.Load());
        browser.Error += (_, error) => throw new InvalidOperationException(error);
        browser.MessageReceived += (_, message) =>
        {
            if (message == "host-info")
                browser.SendMessage($"C#: {Environment.OSVersion.Platform} · .NET {Environment.Version}");
        };

        bool smoke = args.Contains("--smoke-test");
        bool passed = false;
        using var timeout = new CancellationTokenSource();
        if (smoke)
        {
            timeout.CancelAfter(TimeSpan.FromSeconds(20));
            browser.NavigationCompleted += (_, _) => browser.ExecuteJavaScript("""
                void (async () => {
                  const open = id => document.querySelector(`[data-page="${id}"]`).click();
                  const home = document.querySelector('iframe').contentDocument;
                  home.querySelector('textarea').value = 'draft';
                  for (const id of ['statistics', 'users', 'files', 'settings']) {
                    open(id);
                    const frame = document.querySelector('iframe:not([hidden])');
                    await new Promise(resolve => frame.addEventListener('load', resolve, { once: true }));
                    if (frame.contentDocument.title !== frame.title) throw Error(id);
                  }
                  const settings = document.querySelector('iframe:not([hidden])').contentDocument;
                  const result = settings.querySelector('output');
                  new MutationObserver(() => {
                    if (!result.textContent.startsWith('C#:')) return;
                    open('home');
                    if (document.querySelector('iframe:not([hidden])').contentDocument.querySelector('textarea').value === 'draft')
                      window.external.sendMessage('navigation-ok');
                  }).observe(result, { childList: true });
                  settings.querySelector('button').click();
                })().catch(error => window.external.sendMessage('navigation-error: ' + error));
                """);
            browser.MessageReceived += (_, message) =>
            {
                if (message == "host-info") return;
                Console.WriteLine(message);
                passed = message == "navigation-ok";
                browser.Close();
            };
        }
        browser.NavigateToEmbeddedSite(typeof(Program).Assembly);
        browser.Run(timeout.Token);
        if (timeout.IsCancellationRequested) Console.Error.WriteLine("Navigation smoke test timed out.");
        return smoke && !passed ? 1 : 0;
    }
}
