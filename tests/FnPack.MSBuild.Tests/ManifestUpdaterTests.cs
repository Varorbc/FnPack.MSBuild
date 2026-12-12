namespace FnPack.MSBuild.Tests;

public sealed class ManifestUpdaterTests
{
    private const string BaseManifest = "appname=demo\nversion=0.0.1\nos_min_version=0.9.0\nplatform=x86\n";

    [Fact]
    public void ReplacesVersionAndLeavesOtherFieldsIntact()
    {
        var text = Update(BaseManifest, "1.2.3");

        Assert.Contains("version= 1.2.3", text);
        Assert.Contains("os_min_version=0.9.0", text);
        Assert.Contains("platform=x86", text);
    }

    [Fact]
    public void KeepsWhitespaceAroundVersionSeparator()
    {
        var text = Update("appname=demo\nversion \t= 0.0.1\n", "1.2.3");

        Assert.Contains("version \t= 1.2.3", text);
    }

    [Fact]
    public void ReplacesPlatform()
    {
        var text = Update(BaseManifest, "1.0.0", "arm");

        Assert.Contains("version= 1.0.0", text);
        Assert.Contains("platform= arm", text);
    }

    [Fact]
    public void KeepsPlatformWhenEmpty()
    {
        var text = Update(BaseManifest, "1.0.0");

        Assert.Contains("platform=x86", text);
    }

    [Fact]
    public void LeavesManifestWithoutVersionFieldUntouched()
    {
        var text = Update("appname=demo\nplatform=x86\n", "1.0.0");

        Assert.Equal("appname=demo\nplatform=x86\n", text);
    }

    [Fact]
    public void LeavesManifestWithoutPlatformFieldUntouched()
    {
        var text = Update("appname=demo\nversion=0.0.1", "1.0.0", "arm");

        Assert.Equal("appname=demo\nversion= 1.0.0", text);
    }

    [Theory]
    [InlineData("version=1.0.0\n", true)]
    [InlineData("version  = 1.0.0\n", true)]
    [InlineData("os_min_version=0.9.0\n", false)]
    public void DetectsFieldPresence(string text, bool expected) => Assert.Equal(expected, ManifestUpdater.HasField(text, "version"));

    [Theory]
    [InlineData("appname               = fnpack-sample\nversion=1.0.0\n", "fnpack-sample")]
    [InlineData("appname=demo\n", "demo")]
    public void ReadsAppName(string text, string expected) => Assert.Equal(expected, ManifestUpdater.GetAppName(text));

    [Fact]
    public void ReturnsEmptyAppNameWhenMissing() => Assert.Equal(string.Empty, ManifestUpdater.GetAppName("version=1.0.0\n"));

    private static string Update(string text, string version, string platform = "")
        => ManifestUpdater.Update(text, version, platform);
}
