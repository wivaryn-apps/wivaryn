using System.Diagnostics;
using System.Text.Json;
using Xunit;

namespace Wivaryn.Tests;

public sealed class SampleReferenceTests
{
    [Theory]
    [InlineData("samples", "TrayDemo", true, false)]
    [InlineData("samples", "NativeMessageBoxDemo", true, false)]
    [InlineData("samples", "OnlineDocs", true, true)]
    [InlineData("samples", "Standalone", true, true)]
    [InlineData("samples", "CustomWindow", true, true)]
    [InlineData("templates", "WivarynTemplate", false, true)]
    public void LocalSourceUsesLocalBridgeAndSeparateBuildPaths(string category, string sample,
        bool defaultPackage, bool defaultProject)
    {
        string directory = category == "templates" ? "wivaryn" : sample;
        string project = Path.Combine(RepositoryRoot(), category, directory, $"{sample}.csproj");
        using var package = Evaluate(project, false);
        using var local = Evaluate(project, true);

        JsonElement packageItems = package.RootElement.GetProperty("Items");
        JsonElement localItems = local.RootElement.GetProperty("Items");
        Assert.Equal(defaultPackage, packageItems.GetProperty("PackageReference").EnumerateArray()
            .Any(item => item.GetProperty("Identity").GetString() == "Wivaryn"));
        Assert.Equal(defaultProject, packageItems.GetProperty("ProjectReference").EnumerateArray()
            .Any(item => item.GetProperty("Filename").GetString() == "Wivaryn"));
        Assert.Empty(localItems.GetProperty("PackageReference").EnumerateArray());
        Assert.Single(localItems.GetProperty("ProjectReference").EnumerateArray(),
            item => item.GetProperty("Filename").GetString() == "Wivaryn");

        JsonElement packageProperties = package.RootElement.GetProperty("Properties");
        JsonElement localProperties = local.RootElement.GetProperty("Properties");
        string? nativeName = localProperties.GetProperty("BrowserNativeLibraryName").GetString();
        var native = Assert.Single(localItems.GetProperty("None").EnumerateArray(),
            item => Path.GetFileName(item.GetProperty("Identity").GetString()) == nativeName);
        Assert.Equal("Always", native.GetProperty("CopyToOutputDirectory").GetString());
        Assert.Equal("Always", native.GetProperty("CopyToPublishDirectory").GetString());
        foreach (string property in new[] { "BaseOutputPath", "BaseIntermediateOutputPath" })
            Assert.NotEqual(packageProperties.GetProperty(property).GetString(),
                localProperties.GetProperty(property).GetString());
    }

    private static JsonDocument Evaluate(string project, bool local)
    {
        var startInfo = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (string argument in new[]
        {
            "msbuild", project, "-nologo", "-getItem:PackageReference,ProjectReference,None",
            "-getProperty:BaseOutputPath,BaseIntermediateOutputPath,BrowserNativeLibraryName",
            $"-p:WivarynUseLocalSource={local.ToString().ToLowerInvariant()}"
        })
            startInfo.ArgumentList.Add(argument);
        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Failed to start dotnet.");
        string output = process.StandardOutput.ReadToEnd();
        string error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        Assert.True(process.ExitCode == 0, error + output);
        return JsonDocument.Parse(output);
    }

    private static string RepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "Wivaryn.sln")))
                return directory.FullName;
        throw new DirectoryNotFoundException("Cannot locate the Wivaryn repository.");
    }
}
