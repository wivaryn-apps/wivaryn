using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Wivaryn.Cli;

internal static class Program
{
    internal const string DeveloperToolsEnvironmentVariable = "WIVARYN_DEVELOPER_TOOLS";

    private static int Main(string[] args)
    {
        if (args.Length == 0 || args[0] is "-h" or "--help")
        {
            Console.WriteLine("Usage: dotnet wivaryn <dev|build|publish> [dotnet arguments]");
            Console.WriteLine("   or: dotnet tool run wivaryn <dev|build|publish> [dotnet arguments]");
            Console.WriteLine("Example: dotnet wivaryn dev");
            return args.Length == 0 ? 1 : 0;
        }

        ProcessStartInfo? startInfo = CreateStartInfo(args);
        if (startInfo is null)
        {
            Console.Error.WriteLine($"Unknown command: {args[0]}. Use dotnet wivaryn --help.");
            return 1;
        }

        if (OperatingSystem.IsMacOS() && args[0] == "dev")
        {
            string? error = ConfigureMacDeveloperTools(startInfo, AppContext.BaseDirectory, RuntimeInformation.ProcessArchitecture);
            if (error is not null)
            {
                Console.Error.WriteLine(error);
                return 1;
            }
        }

        try
        {
            using Process process = Process.Start(startInfo)
                ?? throw new InvalidOperationException("Failed to start dotnet.");
            process.WaitForExit();
            return process.ExitCode;
        }
        catch (Win32Exception error)
        {
            Console.Error.WriteLine($"Could not start dotnet: {error.Message}");
            return 1;
        }
    }

    internal static ProcessStartInfo? CreateStartInfo(string[] args)
    {
        if (args.Length == 0 || args[0] is not ("dev" or "build" or "publish"))
            return null;

        var startInfo = new ProcessStartInfo("dotnet") { UseShellExecute = false };
        startInfo.Environment.Remove("WIVARYN_MACOS_DEVTOOLS_LIBRARY");
        if (args[0] == "dev")
        {
            startInfo.ArgumentList.Add("watch");
            startInfo.ArgumentList.Add("run");
            if (OperatingSystem.IsLinux())
                ConfigureLinuxDevelopmentEnvironment(startInfo);
        }
        else
        {
            startInfo.ArgumentList.Add(args[0] == "build" ? "publish" : args[0]);
        }

        string[] forwardedArguments = args[1..];
        if (args[0] is ("build" or "publish") &&
            !forwardedArguments.Any(argument =>
                argument is "-c" or "--configuration" || argument.StartsWith("--configuration=", StringComparison.Ordinal)))
        {
            startInfo.ArgumentList.Add("-c");
            startInfo.ArgumentList.Add("Release");
        }

        foreach (string argument in forwardedArguments)
            startInfo.ArgumentList.Add(argument);

        if (args[0] == "dev")
            startInfo.Environment[DeveloperToolsEnvironmentVariable] = "1";
        else
            startInfo.Environment.Remove(DeveloperToolsEnvironmentVariable);

        return startInfo;
    }

    internal static void ConfigureLinuxDevelopmentEnvironment(ProcessStartInfo startInfo)
    {
        string[] variables = ["GTK_PATH", "GTK_EXE_PREFIX", "GTK_IM_MODULE_FILE", "GIO_MODULE_DIR"];
        foreach (string variable in variables)
        {
            // Snap VS Code records the environment from before its GTK/GIO overrides.
            if (!startInfo.Environment.TryGetValue(variable + "_VSCODE_SNAP_ORIG", out string? original))
                continue;

            if (string.IsNullOrEmpty(original))
                startInfo.Environment.Remove(variable);
            else
                startInfo.Environment[variable] = original;
        }
    }

    internal static string? ConfigureMacDeveloperTools(ProcessStartInfo startInfo, string baseDirectory, Architecture architecture)
    {
        string? rid = architecture switch
        {
            Architecture.X64 => "osx-x64",
            Architecture.Arm64 => "osx-arm64",
            _ => null
        };
        if (rid is null)
            return $"The macOS development inspector does not support architecture {architecture}.";

        string path = Path.Combine(baseDirectory, "native", rid, "libwivaryn_macos_devtools.dylib");
        if (!File.Exists(path))
            return $"The macOS development inspector is missing: {path}";

        startInfo.Environment["WIVARYN_MACOS_DEVTOOLS_LIBRARY"] = path;
        return null;
    }
}
