using Xunit;

namespace Wivaryn.Tests;

public sealed class TemplateWebPageTests
{
    private static readonly string AssetDirectory = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "wivaryn assets & more"));
    private static readonly string ExpectedHref = System.Net.WebUtility.HtmlEncode(
        new Uri(AssetDirectory + Path.DirectorySeparatorChar).AbsoluteUri);

    [Fact]
    public void BaseIsInsertedAtTheStartOfHead()
    {
        string html = WebPage.WithBaseDirectory("<!doctype html>\n<html><head>\n<title>x</title></head><body></body></html>", AssetDirectory);
        Assert.Equal($"<!doctype html>\n<html><head><base href=\"{ExpectedHref}\">\n<title>x</title></head><body></body></html>", html);
        Assert.EndsWith("/", ExpectedHref);
    }

    [Fact]
    public void BaseFollowsTheDoctypeWhenThereIsNoHead()
    {
        string html = WebPage.WithBaseDirectory("<!DOCTYPE html><h1>Hi</h1>", AssetDirectory);
        Assert.Equal($"<!DOCTYPE html><base href=\"{ExpectedHref}\"><h1>Hi</h1>", html);
        Assert.StartsWith("<base", WebPage.WithBaseDirectory("<h1>Hi</h1>", AssetDirectory));
    }

    [Fact]
    public void ExistingBaseIsPreserved()
    {
        const string html = "<html><head><base href=\"https://example.com/\"></head></html>";
        Assert.Same(html, WebPage.WithBaseDirectory(html, AssetDirectory));
    }
}
