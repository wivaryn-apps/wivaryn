using System.Reflection;

namespace Wivaryn;

public sealed unsafe partial class BrowserView
{
    /// <summary>Opens a loopback development server and keeps same-origin links in the WebView.</summary>
    public void NavigateToDevelopmentServer(Uri url)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(url);
        if (!url.IsAbsoluteUri || url.Scheme is not ("http" or "https") || !url.IsLoopback || url.UserInfo.Length != 0)
            throw new ArgumentException("A loopback HTTP(S) development URL is required.", nameof(url));
        if (_navigationRequested || _application is not null)
            throw new InvalidOperationException("Configure the development server before any navigation.");
        if ((NativeMethods.Features() & 8192) == 0)
            throw new PlatformNotSupportedException("Development servers require an updated native bridge.");
        Check(NativeMethods.SetDevOrigin(_native, url.GetLeftPart(UriPartial.Authority) + "/"));
        Navigate(url.AbsoluteUri);
    }

    /// <summary>
    /// Loads Wivaryn.Web/ resources before the first navigation. An optional trusted directory
    /// is mounted at assets/. This does not enable the LocalApplication command bridge.
    /// </summary>
    public void NavigateToEmbeddedSite(Assembly assembly, string? assetsDirectory = null) =>
        NavigateToEmbeddedSite(assembly, assetsDirectory, null);

    /// <summary>Mounts optional trusted directories at /assets/ (legacy) and /external/.</summary>
    public void NavigateToEmbeddedSite(Assembly assembly, string? assetsDirectory, string? externalDirectory)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(assembly);
        if (_navigationRequested || _application is not null)
            throw new InvalidOperationException("Register the embedded site before any navigation.");
        if ((NativeMethods.Features() & 4096) == 0)
            throw new PlatformNotSupportedException("Embedded sites require an updated native bridge.");

        const string prefix = "Wivaryn.Web/";
        string[] names = assembly.GetManifestResourceNames();
        if (!names.Contains(prefix + "index.html", StringComparer.Ordinal))
            throw new InvalidOperationException("The embedded Wivaryn.Web/index.html is missing.");

        string origin = OperatingSystem.IsWindows() ? "https://wivaryn.localhost/" : "wivaryn://localhost/";
        foreach (string name in names)
        {
            string path;
            if (name.StartsWith(prefix, StringComparison.Ordinal))
                path = name[prefix.Length..].Replace('\\', '/');
            else if (name is "Wivaryn.Icon.app-icon.ico" or "Wivaryn.Icon.app-icon.png")
                path = name["Wivaryn.Icon.".Length..];
            else
                continue;

            using Stream stream = assembly.GetManifestResourceStream(name)
                ?? throw new InvalidOperationException($"Cannot read embedded resource '{name}'.");
            byte[] content = new byte[checked((int)stream.Length)];
            stream.ReadExactly(content);
            fixed (byte* bytes = content)
                Check(NativeMethods.SiteResource(_native, origin, path, SiteMime(path), bytes, content.Length, null));
        }

        if (assetsDirectory is not null) Mount("assets", assetsDirectory);
        if (externalDirectory is not null) Mount("external", externalDirectory);
        Navigate(origin + "index.html");

        void Mount(string prefix, string directory)
        {
            string root = Path.GetFullPath(directory);
            if ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
                throw new IOException($"The {prefix} directory cannot be a symbolic link or junction.");
            var options = new EnumerationOptions
            {
                RecurseSubdirectories = true,
                AttributesToSkip = FileAttributes.ReparsePoint,
                IgnoreInaccessible = false
            };
            foreach (string file in Directory.EnumerateFiles(root, "*", options))
            {
                string path = prefix + "/" + Path.GetRelativePath(root, file).Replace('\\', '/');
                Check(NativeMethods.SiteResource(_native, origin, path, SiteMime(path), null, 0, file));
            }
        }
    }

    private static string SiteMime(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".html" or ".htm" => "text/html",
        ".js" or ".mjs" => "text/javascript",
        ".css" => "text/css",
        ".json" or ".map" => "application/json",
        ".wasm" => "application/wasm",
        ".txt" => "text/plain",
        ".xml" => "application/xml",
        ".svg" => "image/svg+xml",
        ".ico" => "image/x-icon",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".gif" => "image/gif",
        ".webp" => "image/webp",
        ".avif" => "image/avif",
        ".woff" => "font/woff",
        ".woff2" => "font/woff2",
        ".ttf" => "font/ttf",
        ".otf" => "font/otf",
        ".mp4" => "video/mp4",
        ".webm" => "video/webm",
        ".mp3" => "audio/mpeg",
        ".wav" => "audio/wav",
        ".ogg" => "audio/ogg",
        ".m4a" => "audio/mp4",
        ".pdf" => "application/pdf",
        _ => "application/octet-stream"
    };
}
