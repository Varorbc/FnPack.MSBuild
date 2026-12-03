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
    public void LeavesManifestWithoutPlatformFieldUntouched()
    {
        var text = Update("appname=demo\nversion=0.0.1", "1.0.0", "arm");

        Assert.Equal("appname=demo\nversion= 1.0.0", text);
    }

    [Fact]
    public void LeavesManifestWithoutVersionFieldUntouched()
    {
        var text = Update("appname=demo\nplatform=x86\n", "1.0.0");

        Assert.Equal("appname=demo\nplatform=x86\n", text);
    }

    private static string Update(string text, string version, string platform = "")
        => ManifestUpdater.Update(text, version, platform);
}
