using Wivaryn.Cli;
using System.Runtime.InteropServices;
using Xunit;

namespace Wivaryn.Tests;

public sealed class CliTests
{
    [Theory]
    [InlineData("dev", "watch", "run")]
    [InlineData("check", "test", null)]
    public void DevelopmentCommandsEnableToolsAndForwardArguments(string command, string first, string? second)
    {
        var info = Program.CreateStartInfo([command, "--project", "path with spaces"]);

        Assert.NotNull(info);
        string[] expected = second is null
            ? [first, "--project", "path with spaces"]
            : [first, second, "--project", "path with spaces"];
        Assert.Equal(expected, info.ArgumentList);
        Assert.Equal("1", info.Environment[Program.DeveloperToolsEnvironmentVariable]);
    }

    [Theory]
    [InlineData("build")]
    [InlineData("publish")]
    public void BuildCommandsPublishReleaseWithoutEnablingTools(string command)
    {
        var info = Program.CreateStartInfo([command, "-c", "Release"]);

        Assert.NotNull(info);
        Assert.Equal(new[] { "publish", "-c", "Release" }, info.ArgumentList);
        Assert.False(info.Environment.ContainsKey(Program.DeveloperToolsEnvironmentVariable));
        Assert.False(info.Environment.ContainsKey("WIVARYN_MACOS_DEVTOOLS_LIBRARY"));
    }

    [Theory]
    [InlineData("build")]
    [InlineData("publish")]
    public void BuildCommandsDefaultToReleasePublish(string command)
    {
        var info = Program.CreateStartInfo([command, "-r", "linux-x64"]);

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

    [Fact]
    public void TestCommandIsReplacedByCheck() => Assert.Null(Program.CreateStartInfo(["test"]));
}
