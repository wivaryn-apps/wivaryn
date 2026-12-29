using System.Diagnostics;
using System.Security;
using System.Text.Json;
using Xunit;

namespace Wivaryn.Tests;

public sealed class SampleReferenceTests
{
    [Theory]
    [InlineData(false, "255", false, true)]
    [InlineData(true, "255", false, true)]
    [InlineData(false, "0", false, false)]
    [InlineData(false, "255", true, false)]
    public void WindowsNativeToolchainRetryPreservesExistingConfiguration(
        bool modernCompiler, string discoveryExitCode, bool useEnvironmentalTools, bool expectRetry)
    {
        if (!OperatingSystem.IsWindows())
            return;

        string directory = Path.Combine(Path.GetTempPath(), $"wivaryn-toolchain-test-{Guid.NewGuid():N}");
        string buildDirectory = Path.Combine(directory, "build");
        Directory.CreateDirectory(buildDirectory);
        try
        {
            string helper = Path.Combine(buildDirectory, "findvcvarsall.bat");
            File.WriteAllText(helper, """
                @echo off
                echo %PATH% | findstr /C:WivarynLongPathSentinel >nul && exit /b 19
                echo C:\WivarynFakeToolchain\#
                echo C:\WivarynFakeLibraries
                """);
            string buildTasks = Path.Combine(directory, "tools", "netstandard", "ILCompiler.Build.Tasks.dll");
            string targets = Path.Combine(RepositoryRoot(), "src", "Wivaryn", "buildTransitive", "Wivaryn.targets");
            string project = Path.Combine(directory, "probe.proj");
            string command = modernCompiler ? $"&quot;{SecurityElement.Escape(helper)}&quot; x64" : "";
            File.WriteAllText(project, $"""
                <Project>
                  <PropertyGroup>
                    <PublishAot>true</PublishAot>
                    <_targetOS>win</_targetOS>
                    <_targetArchitecture>x64</_targetArchitecture>
                    <IlcBuildTasksPath>{SecurityElement.Escape(buildTasks)}</IlcBuildTasksPath>
                    <IlcUseEnvironmentalTools>{useEnvironmentalTools.ToString().ToLowerInvariant()}</IlcUseEnvironmentalTools>
                    <_FindVCVarsallCommand>{command}</_FindVCVarsallCommand>
                    <CppLinker>original-link</CppLinker>
                  </PropertyGroup>
                  <Import Project="{SecurityElement.Escape(targets)}" />
                  <Target Name="SetupOSSpecificProps">
                    <PropertyGroup><_VCVarsAllFound>{discoveryExitCode}</_VCVarsAllFound></PropertyGroup>
                  </Target>
                </Project>
                """);

            var startInfo = new ProcessStartInfo("dotnet")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            foreach (string argument in new[]
            {
                "msbuild", project, "-nologo", "-v:quiet", "-nodeReuse:false",
                "-target:SetupOSSpecificProps",
                "-getProperty:CppLinker", "-getItem:AdditionalNativeLibraryDirectories"
            })
                startInfo.ArgumentList.Add(argument);
            startInfo.Environment["PATH"] += @";C:\WivarynLongPathSentinel";
            using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Failed to start dotnet.");
            string output = process.StandardOutput.ReadToEnd();
            string error = process.StandardError.ReadToEnd();
            process.WaitForExit();
            Assert.True(process.ExitCode == 0, error + output);
            using var result = JsonDocument.Parse(output);
            string? linker = result.RootElement.GetProperty("Properties").GetProperty("CppLinker").GetString();
            Assert.Equal(expectRetry ? @"C:\WivarynFakeToolchain\link.exe" : "original-link", linker);
            var libraries = result.RootElement.GetProperty("Items").GetProperty("AdditionalNativeLibraryDirectories").EnumerateArray();
            if (expectRetry)
                Assert.Equal(@"C:\WivarynFakeLibraries", Assert.Single(libraries).GetProperty("Identity").GetString());
            else
                Assert.Empty(libraries);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Theory]
    [InlineData("samples", "TrayDemo", true, false)]
    [InlineData("samples", "NativeMessageBoxDemo", true, false)]
    [InlineData("samples", "OnlineDocs", true, true)]
    [InlineData("samples", "Standalone", true, true)]
    [InlineData("samples", "CustomWindow", true, true)]
    [InlineData("samples", "NavigationDemo", false, true)]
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
