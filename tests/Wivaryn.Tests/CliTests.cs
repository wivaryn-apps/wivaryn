using Wivaryn.Cli;
using System.Runtime.InteropServices;
using Xunit;

namespace Wivaryn.Tests;

public sealed class CliTests
{
    [Theory]
    [InlineData(null, 1)]
    [InlineData("--help", 0)]
    public void HelpShowsCompleteLocalToolCommands(string? argument, int expectedExitCode)
    {
        var startInfo = new System.Diagnostics.ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true
        };
        startInfo.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "Wivaryn.Cli.dll"));
        if (argument is not null)
            startInfo.ArgumentList.Add(argument);

        using var process = System.Diagnostics.Process.Start(startInfo)!;
        string output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();

        Assert.Equal(expectedExitCode, process.ExitCode);
        Assert.Contains("dotnet wivaryn <dev|build>", output);
        Assert.Contains("dotnet tool run wivaryn <dev|build>", output);
        Assert.Contains("dotnet wivaryn dev", output);
        Assert.Contains("dotnet wivaryn build -devtools", output);
        Assert.Contains("not suitable for the Mac App Store", output);
    }

    [Theory]
    [InlineData("--version")]
    [InlineData("-v")]
    public void VersionCommandShowsCliAndWivarynVersions(string argument)
    {
        var startInfo = new System.Diagnostics.ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true
        };
        startInfo.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "Wivaryn.Cli.dll"));
        startInfo.ArgumentList.Add(argument);

        using var process = System.Diagnostics.Process.Start(startInfo)!;
        string output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();

        Assert.Equal(0, process.ExitCode);
        Assert.Contains("Wivaryn CLI: 0.1.0-preview4", output);
        Assert.Contains("Wivaryn: 0.1.0-preview5", output);
    }

    [Theory]
    [InlineData("GTK_PATH")]
    [InlineData("GTK_EXE_PREFIX")]
    [InlineData("GTK_IM_MODULE_FILE")]
    [InlineData("GIO_MODULE_DIR")]
    public void LinuxDevelopmentRemovesSnapOverridesWhenOriginalWasEmpty(string variable)
    {
        var info = new System.Diagnostics.ProcessStartInfo("dotnet");
        info.Environment.Clear();
        info.Environment[variable] = "/snap/code/276/usr";
        info.Environment[variable + "_VSCODE_SNAP_ORIG"] = "";

        Program.ConfigureLinuxDevelopmentEnvironment(info);

        Assert.False(info.Environment.ContainsKey(variable));
    }

    [Theory]
    [InlineData("GTK_PATH")]
    [InlineData("GTK_EXE_PREFIX")]
    [InlineData("GTK_IM_MODULE_FILE")]
    [InlineData("GIO_MODULE_DIR")]
    public void LinuxDevelopmentRestoresOriginalModuleConfiguration(string variable)
    {
        var info = new System.Diagnostics.ProcessStartInfo("dotnet");
        info.Environment.Clear();
        info.Environment[variable] = "/snap/code/276/usr";
        info.Environment[variable + "_VSCODE_SNAP_ORIG"] = "/custom/modules";

        Program.ConfigureLinuxDevelopmentEnvironment(info);

        Assert.Equal("/custom/modules", info.Environment[variable]);
    }

    [Fact]
    public void LinuxDevelopmentPreservesEnvironmentWithoutMatchingSnapMarkers()
    {
        var info = new System.Diagnostics.ProcessStartInfo("dotnet");
        info.Environment.Clear();
        info.Environment["GTK_PATH"] = "/custom/gtk";
        info.Environment["GIO_MODULE_DIR"] = "/custom/gio";
        info.Environment["LD_LIBRARY_PATH"] = "/custom/lib";
        info.Environment["UNRELATED_VSCODE_SNAP_ORIG"] = "";

        Program.ConfigureLinuxDevelopmentEnvironment(info);

        Assert.Equal("/custom/gtk", info.Environment["GTK_PATH"]);
        Assert.Equal("/custom/gio", info.Environment["GIO_MODULE_DIR"]);
        Assert.Equal("/custom/lib", info.Environment["LD_LIBRARY_PATH"]);
        Assert.False(info.Environment.ContainsKey("GTK_EXE_PREFIX"));
        Assert.False(info.Environment.ContainsKey("GTK_IM_MODULE_FILE"));
    }

    [Fact]
    public void DevCommandEnablesToolsAndForwardsArguments()
    {
        var info = Program.CreateStartInfo(["dev", "--project", "path with spaces"]);

        Assert.NotNull(info);
        Assert.Equal(new[] { "watch", "run", "--project", "path with spaces" }, info.ArgumentList);
    }

    [Fact]
    public void BuildCommandPublishesReleaseWithoutEnablingTools()
    {
        var info = Program.CreateStartInfo(["build", "-c", "Release"]);

        Assert.NotNull(info);
        Assert.Equal(new[] { "publish", "-c", "Release" }, info.ArgumentList);
        Assert.False(info.Environment.ContainsKey("WIVARYN_MACOS_DEVTOOLS_LIBRARY"));
    }

    [Fact]
    public void BuildCommandEnablesDeveloperToolsOnlyWhenRequested()
    {
        var info = Program.CreateStartInfo(["build", "-devtools", "-r", "osx-arm64"]);

        Assert.NotNull(info);
        Assert.Equal(new[]
        {
            "publish", "-c", "Release", "-r", "osx-arm64",
            "-p:WivarynEnableDeveloperTools=true"
        }, info.ArgumentList);
    }

    [Fact]
    public void BuildCommandDefaultsToReleasePublish()
    {
        var info = Program.CreateStartInfo(["build", "-r", "linux-x64"]);

        Assert.NotNull(info);
        Assert.Equal(new[] { "publish", "-c", "Release", "-r", "linux-x64" }, info.ArgumentList);
    }

    [Fact]
    public void BuildCommandPreservesExplicitConfiguration()
    {
        var info = Program.CreateStartInfo(["build", "--configuration=Debug"]);

        Assert.NotNull(info);
        Assert.Equal(new[] { "publish", "--configuration=Debug" }, info.ArgumentList);
    }

    [Theory]
    [InlineData(Architecture.X64, "osx-x64")]
    [InlineData(Architecture.Arm64, "osx-arm64")]
    public void MacDevelopmentCommandsSelectMatchingInspector(Architecture architecture, string rid)
    {
        var directory = Directory.CreateTempSubdirectory("wivaryn-cli-test-");
        string nativeDirectory = Path.Combine(directory.FullName, "native", rid);
        string library = Path.Combine(nativeDirectory, "libwivaryn_macos_devtools.dylib");
        try
        {
            Directory.CreateDirectory(nativeDirectory);
            File.WriteAllText(library, "");
            var info = Program.CreateStartInfo(["dev"])!;
            Assert.Null(Program.ConfigureMacDeveloperTools(info, directory.FullName, architecture));
            Assert.Equal(library, info.Environment["WIVARYN_MACOS_DEVTOOLS_LIBRARY"]);
        }
        finally
        {
            File.Delete(library);
            Directory.Delete(nativeDirectory);
            Directory.Delete(Path.Combine(directory.FullName, "native"));
            directory.Delete();
        }
    }

    [Theory]
    [InlineData(Architecture.X64, "osx-x64")]
    [InlineData(Architecture.Arm64, "osx-arm64")]
    public void MacBuildEmbedsMatchingInspectorResource(Architecture architecture, string rid)
    {
        var directory = Directory.CreateTempSubdirectory("wivaryn-cli-test-");
        string nativeDirectory = Path.Combine(directory.FullName, "native", rid);
        string library = Path.Combine(nativeDirectory, "libwivaryn_macos_devtools.dylib");
        try
        {
            Directory.CreateDirectory(nativeDirectory);
            File.WriteAllText(library, "");
            var info = Program.CreateStartInfo(["build", "-devtools"])!;
            Assert.Null(Program.ConfigureMacDeveloperTools(info, directory.FullName, architecture, forBuild: true));
            Assert.Contains($"-p:WivarynMacDeveloperToolsDirectory={Path.Combine(directory.FullName, "native")}",
                info.ArgumentList);
            Assert.False(info.Environment.ContainsKey("WIVARYN_MACOS_DEVTOOLS_LIBRARY"));
        }
        finally
        {
            File.Delete(library);
            Directory.Delete(nativeDirectory);
            Directory.Delete(Path.Combine(directory.FullName, "native"));
            directory.Delete();
        }
    }

    [Fact]
    public void MissingMacInspectorIsReported()
    {
        var info = Program.CreateStartInfo(["dev"])!;
        string missingDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string? error = Program.ConfigureMacDeveloperTools(info, missingDirectory, Architecture.X64);
        Assert.NotNull(error);
        Assert.Contains(missingDirectory, error);
        Assert.False(info.Environment.ContainsKey("WIVARYN_MACOS_DEVTOOLS_LIBRARY"));
    }

    [Fact]
    public void UnsupportedMacArchitectureIsReported()
    {
        var info = Program.CreateStartInfo(["dev"])!;
        string? error = Program.ConfigureMacDeveloperTools(info, Path.GetTempPath(), Architecture.X86);
        Assert.NotNull(error);
        Assert.Contains("X86", error);
        Assert.False(info.Environment.ContainsKey("WIVARYN_MACOS_DEVTOOLS_LIBRARY"));
    }

    [Fact]
    public void UnknownCommandIsRejected() => Assert.Null(Program.CreateStartInfo(["unknown"]));

    [Theory]
    [InlineData("check")]
    [InlineData("test")]
    [InlineData("publish")]
    public void RemovedCommandsAreRejected(string command) => Assert.Null(Program.CreateStartInfo([command]));
}
