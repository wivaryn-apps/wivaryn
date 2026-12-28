using System.Text.Json;
using Xunit;

namespace Wivaryn.Tests;

public sealed class CoreContractTests
{
    [Fact]
    public void LinuxDesktopRegistersOnceAndTracksMovedAppImage()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            string home = directory.FullName;
            string icon = Path.Combine(home, "original.png");
            string image = Path.Combine(home, "App 100%.AppImage");
            string mount = Path.Combine(home, ".mount_App");
            string process = Path.Combine(mount, "usr", "bin", "App");
            File.WriteAllText(icon, "first");
            File.WriteAllText(image, "image");
            Assert.Equal(image, LinuxDesktop.ResolveExecutable(process, mount, image));
            string elf = Path.Combine(home, "App");
            Assert.Equal(elf, LinuxDesktop.ResolveExecutable(elf, mount, image));
            void Register(string path) => LinuxDesktop.Register(home, "org.example.App", "App\nHidden=true", icon, path);
            Register(image);
            string launcher = Path.Combine(home, "applications", "org.example.App.desktop");
            string installed = Path.Combine(home, "wivaryn", "icons", "org.example.App.png");
            string entry = File.ReadAllText(launcher);
            Assert.Contains("Name=App\\nHidden=true\n", entry);
            Assert.Contains("App 100%%.AppImage\"\n", entry);
            Assert.Contains("StartupWMClass=org.example.App\n", entry);
            Assert.Equal("first", File.ReadAllText(installed));
            File.SetLastWriteTimeUtc(launcher, DateTime.UtcNow.AddHours(-1));
            DateTime original = File.GetLastWriteTimeUtc(launcher);
            Register(image);
            Assert.Equal(original, File.GetLastWriteTimeUtc(launcher));
            File.WriteAllText(icon, "updated");
            Register(elf);
            Assert.Equal("updated", File.ReadAllText(installed));
            Assert.DoesNotContain(".AppImage", File.ReadAllText(launcher));
            File.WriteAllText(launcher, "[Desktop Entry]\nName=Manual\n");
            Register(image);
            Assert.Equal("[Desktop Entry]\nName=Manual\n", File.ReadAllText(launcher));
            Assert.Throws<InvalidDataException>(() => LinuxDesktop.Register(home, "../bad", "App", icon, elf));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData("webshellapp", "com.wivaryn.webshellapp")]
    [InlineData("My.App-Test", "com.wivaryn.my-app-test")]
    [InlineData("123", null)]
    public void LegacyLinuxIconUsesMatchingDesktopId(string name, string? expected)
    {
        var options = new BrowserOptions { ApplicationIdentifier = BrowserOptions.GetDefaultApplicationIdentifier(name) };
        Assert.Null(options.ResolveLinuxWindowId());
        options.IconPath = "app-icon.png";
        Assert.Equal(expected, options.ResolveLinuxWindowId());
        options.LinuxApplicationId = "org.example.App";
        Assert.Equal("org.example.App", options.ResolveLinuxWindowId());
    }

    [Fact]
    public void LinuxDesktopIdOnlyAppliesToStandaloneLinuxWindows()
    {
        var options = new BrowserOptions { LinuxApplicationId = "org.example.App" };
        Assert.Equal(OperatingSystem.IsLinux() ? "org.example.App" : null, options.GetLinuxWindowId(embedded: false));
        if (OperatingSystem.IsLinux())
            Assert.Throws<PlatformNotSupportedException>(() => options.GetLinuxWindowId(embedded: true));
        else
            Assert.Null(options.GetLinuxWindowId(embedded: true));
        Assert.Equal("org.example.App", options.LinuxApplicationId);
    }

    [Fact]
    public void EmbeddedOptionsReusePlatformIconAndAllowExternalOverrides()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            VerifyEmbeddedOptions(directory);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static void VerifyEmbeddedOptions(DirectoryInfo directory)
    {
        BrowserOptions Load() => BrowserOptions.Load("wivaryn.json", directory.FullName, typeof(CoreContractTests).Assembly);
        string name = OperatingSystem.IsWindows() ? "app-icon.ico" : "app-icon.png";
        string cached = Assert.IsType<string>(Load().GetPlatformIconPath());
        using var icon = typeof(CoreContractTests).Assembly.GetManifestResourceStream("Wivaryn.Icon." + name)!;
        using var expected = new MemoryStream();
        icon.CopyTo(expected);
        Assert.Equal(expected.ToArray(), File.ReadAllBytes(cached));
        Assert.Equal(cached, Load().GetPlatformIconPath());
        Assert.Empty(directory.GetFiles());

        string external = Path.Combine(directory.FullName, name);
        File.WriteAllBytes(external, expected.ToArray());
        Assert.Equal(external, Load().GetPlatformIconPath());
        string config = Path.Combine(directory.FullName, "wivaryn.json");
        File.WriteAllText(config, """{"title":"External","userDataDirectory":"data"}""");
        Assert.Equal("External", Load().Title);
        Assert.Equal(Path.Combine(directory.FullName, "data"), Load().UserDataDirectory);
        File.WriteAllText(config, "{");
        Assert.Throws<InvalidDataException>(() => Load());
    }

    [Fact]
    public void BrowserOptionsCanBeLoadedFromJson()
    {
        string path = Path.Combine(Path.GetTempPath(), $"wivaryn-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(path, """
                {
                  "title": "JSON app",
                  "identifier": "com.example.jsonapp",
                  "browserCacheName": "browser-cache",
                  "width": 1200,
                  "height": 800,
                  "enableDefaultContextMenu": false,
                  "openExternalLinksInBrowser": false,
                  "userDataDirectory": "./browser-data",
                  "icon": "logo.png",
                  "winIcon": "logo.ico",
                  "linuxIcon": "logo.png",
                  "macIcon": "logo.png"
                }
                """);

            BrowserOptions options = BrowserOptions.Load(path);

            Assert.Equal("JSON app", options.Title);
            Assert.Equal("com.example.jsonapp", options.ApplicationIdentifier);
            Assert.Equal("browser-cache", options.BrowserCacheName);
            Assert.Equal(1200, options.Width);
            Assert.Equal(800, options.Height);
            Assert.False(options.EnableDefaultContextMenu);
            Assert.False(options.OpenExternalLinksInBrowser);
            Assert.Equal(Path.Combine(Path.GetDirectoryName(path)!, "browser-data"), options.UserDataDirectory);
            Assert.Equal(Path.Combine(Path.GetDirectoryName(path)!, "logo.png"), options.IconPath);
            Assert.Equal(Path.Combine(Path.GetDirectoryName(path)!, "logo.ico"), options.WindowsIconPath);
            Assert.Equal(Path.Combine(Path.GetDirectoryName(path)!, "logo.png"), options.LinuxIconPath);
            Assert.Equal(Path.Combine(Path.GetDirectoryName(path)!, "logo.png"), options.MacIconPath);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void BrowserOptionsReadsLegacyWindowsIconAndWritesCanonicalName()
    {
        string path = Path.Combine(Path.GetTempPath(), $"wivaryn-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(path, """{"windowsIcon":"legacy.ico"}""");
            BrowserOptions options = BrowserOptions.Load(path);

            Assert.Equal(Path.Combine(Path.GetDirectoryName(path)!, "legacy.ico"), options.WindowsIconPath);
            using JsonDocument serialized = JsonDocument.Parse(
                JsonSerializer.Serialize(options, BrowserOptionsJsonContext.Default.BrowserOptions));
            Assert.True(serialized.RootElement.TryGetProperty("winIcon", out _));
            Assert.False(serialized.RootElement.TryGetProperty("windowsIcon", out _));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void CanonicalWindowsIconTakesPrecedenceOverLegacyName()
    {
        string path = Path.Combine(Path.GetTempPath(), $"wivaryn-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(path, """{"windowsIcon":"legacy.ico","winIcon":"current.ico"}""");
            BrowserOptions options = BrowserOptions.Load(path);
            Assert.Equal(Path.Combine(Path.GetDirectoryName(path)!, "current.ico"), options.WindowsIconPath);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void DefaultContextMenuIsEnabledByDefaultAndCanBeDisabled()
    {
        Assert.True(new BrowserOptions().EnableDefaultContextMenu);
        Assert.False(new BrowserOptions { EnableDefaultContextMenu = false }.EnableDefaultContextMenu);
    }

    [Fact]
    public void DefaultApplicationDataDirectoryUsesThePlatformLocalDataRootAndIdentifier()
    {
        const string identifier = "com.example.browser";
        string homeDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string xdgDataHome = Environment.GetEnvironmentVariable("XDG_DATA_HOME") ?? string.Empty;
        string expectedRoot = OperatingSystem.IsWindows()
            ? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
            : OperatingSystem.IsMacOS()
                ? Path.Combine(homeDirectory, "Library", "Application Support")
                : Path.IsPathRooted(xdgDataHome)
                    ? xdgDataHome
                    : Path.Combine(homeDirectory, ".local", "share");

        var options = new BrowserOptions { ApplicationIdentifier = identifier };

        Assert.Equal(Path.Combine(expectedRoot, identifier), options.UserDataDirectory);
    }

    [Fact]
    public void BrowserCacheNameIsAppendedToTheTauriStyleApplicationDataDirectory()
    {
        const string identifier = "com.example.browser";
        var defaults = new BrowserOptions { ApplicationIdentifier = identifier };
        var named = new BrowserOptions
        {
            ApplicationIdentifier = identifier,
            BrowserCacheName = "webview-cache"
        };

        Assert.Equal(Path.Combine(defaults.UserDataDirectory, "webview-cache"), named.UserDataDirectory);
    }

    [Fact]
    public void DefaultApplicationIdentifierIsDerivedFromAssemblyName()
    {
        Assert.Equal("com.wivaryn.my-app", BrowserOptions.GetDefaultApplicationIdentifier("My App"));
    }

    [Theory]
    [InlineData("my-app")]
    [InlineData("com..example")]
    [InlineData("com.example/other")]
    public void ApplicationIdentifierMustBeAReverseDnsPathComponent(string identifier) =>
        Assert.Throws<ArgumentException>(() =>
            new BrowserOptions { ApplicationIdentifier = identifier }.Validate());

    [Theory]
    [InlineData("")]
    [InlineData("..")]
    [InlineData("browser/cache")]
    [InlineData("browser\\cache")]
    public void BrowserCacheNameMustBeASingleSafeDirectoryName(string name) =>
        Assert.Throws<ArgumentException>(() =>
            new BrowserOptions { BrowserCacheName = name }.Validate());

    [Fact]
    public void BuildDeveloperToolsSwitchEnablesToolsAcrossBrowserOptions()
    {
        const string switchName = "Wivaryn.EnableDeveloperTools";
        bool wasSet = AppContext.TryGetSwitch(switchName, out bool previousValue);
        try
        {
            AppContext.SetSwitch(switchName, false);
            Assert.False(BrowserView.IsDeveloperToolsEnabled(false));
            AppContext.SetSwitch(switchName, true);
            Assert.True(BrowserView.IsDeveloperToolsEnabled(false));
            Assert.True(BrowserView.IsDeveloperToolsEnabled(true));
        }
        finally
        {
            AppContext.SetSwitch(switchName, wasSet && previousValue);
        }
    }

    [Fact]
    public void CoreHasNoUiFrameworkDependencies()
    {
        var references = typeof(BrowserView).Assembly.GetReferencedAssemblies();
        Assert.DoesNotContain(references, reference =>
            reference.Name!.StartsWith("PresentationFramework", StringComparison.Ordinal) ||
            reference.Name.StartsWith("System.Windows.Forms", StringComparison.Ordinal));
    }

    [Fact]
    public void EmbeddedHostRequiresAParentBeforeLoadingNativeCode() =>
        Assert.Throws<ArgumentException>(() => BrowserView.CreateEmbedded(0));

    [Fact]
    public void CustomTitleBarIsOptInAndRejectedForEmbeddedHosts()
    {
        Assert.False(new BrowserOptions().UseCustomTitleBar);
        Assert.Throws<ArgumentException>(() => BrowserView.CreateEmbedded(1,
            new BrowserOptions { UseCustomTitleBar = true }));
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(100, 0)]
    [InlineData(-1, 100)]
    public void InvalidDimensionsAreRejectedBeforeLoadingNativeCode(int width, int height) =>
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new BrowserView(new BrowserOptions { Width = width, Height = height }));

    [Fact]
    public void InvalidTitleIsRejectedBeforeLoadingNativeCode() =>
        Assert.Throws<ArgumentException>(() => new BrowserView(new BrowserOptions { Title = "" }));

    [Fact]
    public void NativeMessageBoxRejectsEmptyMessageOrTitleBeforeShowing()
    {
        Assert.Throws<ArgumentException>(() => NativeMessageBox.Show(""));
        Assert.Throws<ArgumentException>(() => NativeMessageBox.Show("message", ""));
    }

    [Theory]
    [InlineData("message\0suffix", "title")]
    [InlineData("message", "title\0suffix")]
    public void NativeMessageBoxRejectsNullTerminatedText(string message, string title) =>
        Assert.Throws<ArgumentException>(() => NativeMessageBox.Show(message, title));

    [Fact]
    public void NativeMessageBoxRejectsUnknownIconsBeforeShowing() =>
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            NativeMessageBox.Show("message", icon: (NativeMessageBoxIcon)int.MaxValue));

    [Fact]
    public void OwnedMessageBoxRejectsNullOwnerBeforeLoadingNativeCode() =>
        Assert.Throws<ArgumentNullException>(() => NativeMessageBox.Show((BrowserView)null!, "message"));

    [Theory]
    [InlineData("")]
    [InlineData("icon\0.png")]
    public void MacDockIconRejectsInvalidPaths(string path) =>
        Assert.Throws<ArgumentException>(() => BrowserApplication.SetMacDockIcon(path));

    [Fact]
    public void MacDockIconRejectsOtherPlatforms()
    {
        if (!OperatingSystem.IsMacOS())
            Assert.Throws<PlatformNotSupportedException>(() => BrowserApplication.SetMacDockIcon("icon.png"));
    }

    [Theory]
    [InlineData("title\0suffix", "data")]
    [InlineData("title", "data\0suffix")]
    public void NullTerminatedOptionsAreRejected(string title, string directory) =>
        Assert.Throws<ArgumentException>(() => new BrowserView(new BrowserOptions
        {
            Title = title,
            UserDataDirectory = directory
        }));
}
