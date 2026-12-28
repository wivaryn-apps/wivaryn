using System.Text;

namespace Wivaryn;

internal static class LinuxDesktop
{
    internal static void TryRegister(string id, string title, string icon)
    {
        try
        {
            string? process = Environment.ProcessPath;
            if (process is null || Path.GetFileName(process) == "dotnet")
                return;
            string? dataHome = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
            if (!Path.IsPathFullyQualified(dataHome ?? ""))
                dataHome = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share");
            string executable = ResolveExecutable(process, Environment.GetEnvironmentVariable("APPDIR"),
                Environment.GetEnvironmentVariable("APPIMAGE"));
            Register(dataHome!, id, title, icon, executable);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException)
        {
            Console.Error.WriteLine($"Warning: could not register Linux desktop icon: {error.Message}");
        }
    }

    internal static string ResolveExecutable(string process, string? appDir, string? image)
    {
        if (string.IsNullOrEmpty(appDir) || !Path.IsPathFullyQualified(appDir) ||
            !process.StartsWith(Path.TrimEndingDirectorySeparator(appDir) + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            return process;
        if (string.IsNullOrEmpty(image) || !Path.IsPathFullyQualified(image) || !File.Exists(image))
            throw new InvalidDataException("Could not locate the original AppImage.");
        return image;
    }

    internal static void Register(string dataHome, string id, string title, string icon, string executable)
    {
        if (id.Length > 255 || !id.Contains('.') || id.Split('.').Any(part => part.Length == 0 ||
            !(char.IsAsciiLetter(part[0]) || part[0] == '_') ||
            part.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '_' or '-'))))
            throw new InvalidDataException("Invalid Linux desktop application ID.");
        if (!Path.IsPathFullyQualified(dataHome) || !Path.IsPathFullyQualified(executable) ||
            dataHome.Any(char.IsControl) || executable.Any(char.IsControl))
            throw new InvalidDataException("Desktop paths must be absolute and contain no control characters.");

        string launcher = Path.Combine(dataHome, "applications", id + ".desktop");
        const string marker = "X-Wivaryn-Mode=runtime";
        bool exists = File.Exists(launcher);
        if (exists && !File.ReadLines(launcher).Contains(marker))
            return;

        string extension = Path.GetExtension(icon).ToLowerInvariant();
        if (extension is not (".png" or ".svg" or ".xpm"))
            throw new InvalidDataException("Linux desktop icons must use PNG, SVG or XPM.");
        string installedIcon = Path.Combine(dataHome, "wivaryn", "icons", id + extension);
        string command = executable.Replace("\\", "\\\\").Replace("\"", "\\\"")
            .Replace("$", "\\$").Replace("`", "\\`").Replace("%", "%%");
        string entry = $"[Desktop Entry]\nType=Application\nName={Escape(title)}\nExec=\"{Escape(command)}\"\n" +
            $"Icon={Escape(installedIcon)}\nTerminal=false\nStartupWMClass={id}\n{marker}\n";
        WriteIfChanged(installedIcon, File.ReadAllBytes(icon), overwrite: true);
        WriteIfChanged(launcher, Encoding.UTF8.GetBytes(entry), overwrite: exists);
    }

    private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("\n", "\\n")
        .Replace("\r", "\\r").Replace("\t", "\\t");

    private static void WriteIfChanged(string path, byte[] content, bool overwrite)
    {
        if (File.Exists(path) && File.ReadAllBytes(path).AsSpan().SequenceEqual(content))
            return;
        string directory = Directory.CreateDirectory(Path.GetDirectoryName(path)!).FullName;
        string temporary = Path.Combine(directory, Path.GetRandomFileName());
        try
        {
            using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                file.Write(content);
            File.Move(temporary, path, overwrite);
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
