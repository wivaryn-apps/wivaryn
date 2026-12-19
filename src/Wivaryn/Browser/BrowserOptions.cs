using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Wivaryn;

public sealed class BrowserOptions
{
    private string _applicationIdentifier = GetDefaultApplicationIdentifier();
    private string? _userDataDirectory;
    private bool _hasExplicitUserDataDirectory;

    [JsonPropertyName("title")]
    public string Title { get; set; } = "Wivaryn";
    /// <summary>Stable reverse-DNS application identifier used to isolate browser data between applications.</summary>
    [JsonPropertyName("identifier")]
    public string ApplicationIdentifier
    {
        get => _applicationIdentifier;
        set => _applicationIdentifier = value;
    }

    [JsonPropertyName("width")]
    public int Width { get; set; } = 1024;
    [JsonPropertyName("height")]
    public int Height { get; set; } = 768;
    [JsonPropertyName("enableDeveloperTools")]
    public bool EnableDeveloperTools { get; set; }
    [JsonPropertyName("enableDefaultContextMenu")]
    public bool EnableDefaultContextMenu { get; set; } = true;
    /// <summary>Opens user-activated HTTP(S) links in the system browser instead of this WebView.</summary>
    [JsonPropertyName("openExternalLinksInBrowser")]
    public bool OpenExternalLinksInBrowser { get; set; } = true;
    /// <summary>Lets a standalone Windows page draw its title bar while retaining the native resize frame.</summary>
    [JsonPropertyName("useCustomTitleBar")]
    public bool UseCustomTitleBar { get; set; }

    /// <summary>Optional final directory name for browser data on Windows and Linux.</summary>
    [JsonPropertyName("browserCacheName")]
    public string? BrowserCacheName { get; set; }

    /// <summary>Linux standalone application ID matching an installed .desktop filename, without its extension.</summary>
    [JsonPropertyName("linuxApplicationId")]
    public string? LinuxApplicationId { get; set; }

    /// <summary>Standalone window icon path: ICO on Windows, a GdkPixbuf-supported image on Linux.</summary>
    [JsonPropertyName("icon")]
    public string? IconPath { get; set; }

    /// <summary>Windows standalone window icon path. Overrides IconPath on Windows.</summary>
    [JsonPropertyName("winIcon")]
    public string? WindowsIconPath { get; set; }

    // Keep reading the previous JSON name while serializing only the canonical winIcon key.
    [JsonPropertyName("windowsIcon")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? LegacyWindowsIconPath
    {
        get => null;
        set
        {
            if (WindowsIconPath is null)
                WindowsIconPath = value;
        }
    }

    /// <summary>Linux standalone window icon path. Overrides IconPath on Linux.</summary>
    [JsonPropertyName("linuxIcon")]
    public string? LinuxIconPath { get; set; }

    /// <summary>macOS Dock icon path. Overrides IconPath on macOS.</summary>
    [JsonPropertyName("macIcon")]
    public string? MacIconPath { get; set; }

    /// <summary>Overrides the WebView data directory on Windows and Linux; relative JSON paths use the config file directory.</summary>
    [JsonPropertyName("userDataDirectory")]
    public string UserDataDirectory
    {
        get => _hasExplicitUserDataDirectory
            ? _userDataDirectory!
            : GetDefaultUserDataDirectory(ApplicationIdentifier, BrowserCacheName);
        set
        {
            _userDataDirectory = value;
            _hasExplicitUserDataDirectory = true;
        }
    }

    internal bool HasExplicitUserDataDirectory => _hasExplicitUserDataDirectory;
    internal bool HasCustomUserDataDirectory =>
        _hasExplicitUserDataDirectory &&
        !string.Equals(Path.GetFullPath(UserDataDirectory),
            Path.GetFullPath(GetDefaultUserDataDirectory(ApplicationIdentifier, BrowserCacheName)),
            OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

    /// <summary>Loads window options from a JSON file. Relative paths are resolved beside the app first.</summary>
    public static BrowserOptions Load(string path = "wivaryn.json")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        string fullPath = Path.IsPathRooted(path)
            ? Path.GetFullPath(path)
            : ResolveRelativePath(path);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException("The Wivaryn JSON configuration file was not found.", fullPath);

        string json;
        try
        {
            json = File.ReadAllText(fullPath);
            var options = JsonSerializer.Deserialize(json, BrowserOptionsJsonContext.Default.BrowserOptions)
                ?? throw new InvalidDataException("The Wivaryn JSON configuration cannot be null.");
            options.Validate();
            if (options.HasExplicitUserDataDirectory)
                options.UserDataDirectory = ResolveConfiguredPath(fullPath, options.UserDataDirectory);
            ResolveIconPath(fullPath, options, nameof(options.IconPath), value => options.IconPath = value);
            ResolveIconPath(fullPath, options, nameof(options.WindowsIconPath), value => options.WindowsIconPath = value);
            ResolveIconPath(fullPath, options, nameof(options.LinuxIconPath), value => options.LinuxIconPath = value);
            ResolveIconPath(fullPath, options, nameof(options.MacIconPath), value => options.MacIconPath = value);
            return options;
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"Invalid Wivaryn JSON configuration: {fullPath}", exception);
        }
        catch (DecoderFallbackException exception)
        {
            throw new InvalidDataException($"Invalid Wivaryn JSON configuration encoding: {fullPath}", exception);
        }
    }

    private static string ResolveRelativePath(string path)
    {
        string besideApp = Path.Combine(AppContext.BaseDirectory, path);
        if (File.Exists(besideApp))
            return Path.GetFullPath(besideApp);
        return Path.GetFullPath(path);
    }

    private static string ResolveConfiguredPath(string configPath, string path) =>
        Path.GetFullPath(Path.IsPathRooted(path)
            ? path
            : Path.Combine(Path.GetDirectoryName(configPath) ?? AppContext.BaseDirectory, path));

    private static void ResolveIconPath(string configPath, BrowserOptions options, string propertyName,
        Action<string> setPath)
    {
        string? path = propertyName switch
        {
            nameof(IconPath) => options.IconPath,
            nameof(WindowsIconPath) => options.WindowsIconPath,
            nameof(LinuxIconPath) => options.LinuxIconPath,
            nameof(MacIconPath) => options.MacIconPath,
            _ => null
        };
        if (path is not null && !Path.IsPathRooted(path))
        {
            setPath(Path.GetFullPath(Path.Combine(
                Path.GetDirectoryName(configPath) ?? AppContext.BaseDirectory,
                path)));
        }
    }

    internal void Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(Title);
        ArgumentException.ThrowIfNullOrWhiteSpace(ApplicationIdentifier);
        ArgumentException.ThrowIfNullOrWhiteSpace(UserDataDirectory);
        if (Title.Contains('\0') || ApplicationIdentifier.Contains('\0') || UserDataDirectory.Contains('\0'))
            throw new ArgumentException("Title, application identifier, and user data directory cannot contain embedded null characters.");
        if (BrowserCacheName is not null &&
            (string.IsNullOrWhiteSpace(BrowserCacheName) ||
             BrowserCacheName is "." or ".." ||
             BrowserCacheName.Any(character => !char.IsAsciiLetterOrDigit(character) &&
                 character is not '.' and not '-' and not '_')))
            throw new ArgumentException("Browser cache name must be a single folder name using letters, digits, dots, hyphens, or underscores.",
                nameof(BrowserCacheName));
        if (!IsValidApplicationIdentifier(ApplicationIdentifier))
            throw new ArgumentException("The application identifier must use reverse-DNS segments containing only letters, digits, or hyphens.",
                nameof(ApplicationIdentifier));
        if (LinuxApplicationId is not null && LinuxApplicationId.Contains('\0'))
            throw new ArgumentException("Linux application ID cannot contain embedded null characters.", nameof(LinuxApplicationId));
        if (IconPath is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(IconPath);
            if (IconPath.Contains('\0'))
                throw new ArgumentException("The icon path cannot contain embedded null characters.", nameof(IconPath));
        }
        foreach ((string? path, string name) in
            new[] { (WindowsIconPath, nameof(WindowsIconPath)), (LinuxIconPath, nameof(LinuxIconPath)),
                (MacIconPath, nameof(MacIconPath)) })
        {
            if (path is not null)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(path);
                if (path.Contains('\0'))
                    throw new ArgumentException("The icon path cannot contain embedded null characters.", name);
            }
        }
        if (Width <= 0 || Height <= 0)
            throw new ArgumentOutOfRangeException(nameof(Width), "Window dimensions must be positive.");
        if (LinuxApplicationId is not null &&
            (string.IsNullOrWhiteSpace(LinuxApplicationId) || LinuxApplicationId.Contains('\0')))
            throw new ArgumentException("Linux application ID cannot be empty or contain null characters.");
    }

    internal static string GetDefaultApplicationIdentifier(string? assemblyName = null)
    {
        assemblyName ??= Assembly.GetEntryAssembly()?.GetName().Name ?? "Wivaryn";
        string normalized = new string(assemblyName.ToLowerInvariant()
            .Select(character => char.IsAsciiLetterOrDigit(character) || character == '-' ? character : '-')
            .ToArray());
        while (normalized.Contains("--", StringComparison.Ordinal))
            normalized = normalized.Replace("--", "-", StringComparison.Ordinal);
        normalized = normalized.Trim('-');
        return "com.wivaryn." + (normalized.Length == 0 ? "application" : normalized);
    }

    private static bool IsValidApplicationIdentifier(string value) =>
        value.Split('.') is { Length: >= 2 } segments &&
        segments.All(segment => segment.Length != 0 &&
            segment.All(character => char.IsAsciiLetterOrDigit(character) || character == '-'));

    private static string GetDefaultUserDataDirectory(string identifier, string? browserCacheName)
    {
        string root;
        if (OperatingSystem.IsWindows())
        {
            root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        }
        else if (OperatingSystem.IsMacOS())
        {
            root = Path.Combine(GetHomeDirectory(), "Library", "Application Support");
        }
        else if (OperatingSystem.IsLinux())
        {
            string xdgDataHome = Environment.GetEnvironmentVariable("XDG_DATA_HOME") ?? string.Empty;
            root = Path.IsPathRooted(xdgDataHome)
                ? xdgDataHome
                : Path.Combine(GetHomeDirectory(), ".local", "share");
        }
        else
        {
            root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        }

        if (string.IsNullOrWhiteSpace(root))
            throw new InvalidOperationException("The platform application data directory could not be determined.");
        string directory = Path.Combine(root, identifier);
        return browserCacheName is null ? directory : Path.Combine(directory, browserCacheName);
    }

    private static string GetHomeDirectory()
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrWhiteSpace(home))
            return home;
        home = Environment.GetEnvironmentVariable("HOME") ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(home))
            return home;
        throw new InvalidOperationException("The current user's home directory could not be determined.");
    }
}
