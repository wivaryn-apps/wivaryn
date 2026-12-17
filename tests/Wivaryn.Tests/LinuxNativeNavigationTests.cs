using System.Net;
using System.Net.Sockets;
using System.Text;
using Xunit;

namespace Wivaryn.Tests;

public sealed class LinuxNativeFactAttribute : FactAttribute
{
    public LinuxNativeFactAttribute()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("WB_NATIVE_TESTS") != "1")
            Skip = "Requires Linux, a graphical session, the native bridge and WB_NATIVE_TESTS=1.";
    }
}

public sealed class LinuxNativeNavigationTests
{
    [LinuxNativeFact]
    public void GoingBackDuringPendingNavigationDoesNotRaiseError()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            using var view = new BrowserView();
            string origin = $"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}";
            string? loaded = null;
            view.NavigationCompleted += (_, uri) => loaded = uri;

            foreach (string path in new[] { "/first", "/second" })
            {
                var connection = listener.AcceptTcpClientAsync(timeout.Token).AsTask();
                view.Navigate(origin + path);
                PumpUntil(view, () => connection.IsCompleted, timeout.Token);
                using (var client = connection.GetAwaiter().GetResult())
                {
                    client.ReceiveTimeout = 10000;
                    using var reader = new StreamReader(client.GetStream(), Encoding.ASCII, leaveOpen: true);
                    string? line;
                    do { line = reader.ReadLine(); }
                    while (!string.IsNullOrEmpty(line));
                    Assert.NotNull(line);
                    byte[] response = Encoding.ASCII.GetBytes(
                        "HTTP/1.1 200 OK\r\nContent-Type: text/html\r\nContent-Length: 13\r\nConnection: close\r\n\r\n<html></html>");
                    client.GetStream().Write(response);
                }
                PumpUntil(view, () => loaded == origin + path, timeout.Token);
            }

            var pending = listener.AcceptTcpClientAsync(timeout.Token).AsTask();
            view.Navigate(origin + "/pending");
            PumpUntil(view, () => pending.IsCompleted, timeout.Token);
            using var pendingClient = pending.GetAwaiter().GetResult();
            loaded = null;
            view.ExecuteJavaScript("setTimeout(() => history.back(), 0)");
            PumpUntil(view, () => loaded == origin + "/first", timeout.Token);
            Assert.True(view.IsOpen);
        }
        finally { listener.Stop(); }
    }

    [LinuxNativeFact]
    public void ReplacingPendingNavigationDoesNotRaiseError()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            using var view = new BrowserView();
            bool loaded = false;
            view.NavigationCompleted += (_, _) => loaded = true;
            var connection = listener.AcceptTcpClientAsync(timeout.Token).AsTask();
            view.Navigate($"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/");
            PumpUntil(view, () => connection.IsCompleted, timeout.Token);
            using var client = connection.GetAwaiter().GetResult();

            view.NavigateToHtml("<html>Replacement</html>");
            PumpUntil(view, () => loaded, timeout.Token);
            Assert.True(view.IsOpen);
        }
        finally { listener.Stop(); }
    }

    [LinuxNativeFact]
    public void FailedNavigationStillRaisesError()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            using var view = new BrowserView();
            string? error = null;
            view.Error += (_, message) => error = message;
            var connection = listener.AcceptTcpClientAsync(timeout.Token).AsTask();
            view.Navigate($"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/");
            PumpUntil(view, () => connection.IsCompleted, timeout.Token);
            connection.GetAwaiter().GetResult().Dispose();
            listener.Stop();

            PumpUntil(view, () => error is not null, timeout.Token);
            Assert.False(string.IsNullOrWhiteSpace(error));
        }
        finally { listener.Stop(); }
    }

    private static void PumpUntil(BrowserView view, Func<bool> condition, CancellationToken cancellationToken)
    {
        while (!condition())
        {
            cancellationToken.ThrowIfCancellationRequested();
            view.ProcessEvents();
            Thread.Sleep(1);
        }
    }
}
