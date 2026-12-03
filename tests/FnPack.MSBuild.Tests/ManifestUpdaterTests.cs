namespace FnPack.MSBuild.Tests;

public sealed class ManifestUpdaterTests
{
    private const string BaseManifest = "appname=demo\nversion=0.0.1\nos_min_version=0.9.0\nplatform=x86\n";

    [Fact]
    public void ReplacesVersionAndLeavesOtherFieldsIntact()
    {
        var result = Update(BaseManifest, "1.2.3");

        Assert.Contains("version= 1.2.3", result.Text);
        Assert.Contains("os_min_version=0.9.0", result.Text);
        Assert.Contains("platform=x86", result.Text);
        Assert.Null(result.Warning);
    }

    [Fact]
    public void KeepsWhitespaceAroundVersionSeparator()
    {
        var result = Update("appname=demo\nversion \t= 0.0.1\n", "1.2.3");

        Assert.Contains("version \t= 1.2.3", result.Text);
    }

    [Theory]
    [InlineData("linux-x64", "x86")]
    [InlineData("linux-musl-x64", "x86")]
    [InlineData("win-x64", "x86")]
    [InlineData("Linux-X64", "x86")]
    [InlineData("linux-arm64", "arm")]
    [InlineData("osx-arm64", "arm")]
    [InlineData("linux-arm", "arm")]
    [InlineData("linux-aarch64", "arm")]
    [InlineData("LINUX-ARM64", "arm")]
    public void InfersPlatformFromRuntimeIdentifier(string runtimeIdentifier, string expected)
    {
        var result = Update(BaseManifest, "1.0.0", runtimeIdentifier: runtimeIdentifier);

        Assert.Contains($"platform= {expected}", result.Text);
        Assert.Null(result.Warning);
    }

    [Fact]
    public void ExplicitPlatformOverridesRuntimeIdentifier()
    {
        var result = Update(BaseManifest, "1.0.0", platform: "arm", runtimeIdentifier: "linux-x64", platformTarget: "x64");

        Assert.Contains("platform= arm", result.Text);
    }

    [Theory]
    [InlineData("x64", "x86")]
    [InlineData("X64", "x86")]
    [InlineData("arm64", "arm")]
    [InlineData("ARM64", "arm")]
    [InlineData("arm", "arm")]
    public void InfersPlatformFromPlatformTargetWhenRuntimeIdentifierMissing(string platformTarget, string expected)
    {
        var result = Update(BaseManifest, "1.0.0", platformTarget: platformTarget);

        Assert.Contains($"platform= {expected}", result.Text);
        Assert.Null(result.Warning);
    }

    [Fact]
    public void RuntimeIdentifierTakesPriorityOverPlatformTarget()
    {
        var result = Update(BaseManifest, "1.0.0", runtimeIdentifier: "linux-arm64", platformTarget: "x64");

        Assert.Contains("platform= arm", result.Text);
    }

    [Fact]
    public void AnyCpuPlatformTargetKeepsManifestPlatform()
    {
        var result = Update(BaseManifest, "1.0.0", platformTarget: "AnyCPU");

        Assert.Contains("platform=x86", result.Text);
        Assert.Null(result.Warning);
    }

    [Fact]
    public void UnknownPlatformTargetWarnsAndKeepsPlatform()
    {
        var result = Update(BaseManifest, "1.0.0", platformTarget: "sparc");

        Assert.Contains("platform=x86", result.Text);
        Assert.NotNull(result.Warning);
        Assert.Contains("sparc", result.Warning);
    }

    [Fact]
    public void KeepsManifestPlatformWithoutRuntimeIdentifier()
    {
        var result = Update(BaseManifest, "1.0.0");

        Assert.Contains("platform=x86", result.Text);
        Assert.Null(result.Warning);
    }

    [Theory]
    [InlineData("linux-loongarch64")]
    [InlineData("linux-riscv64")]
    [InlineData("linux-s390x")]
    public void UnknownRuntimeIdentifierWarnsAndKeepsPlatform(string runtimeIdentifier)
    {
        var result = Update(BaseManifest, "1.0.0", runtimeIdentifier: runtimeIdentifier);

        Assert.Contains("platform=x86", result.Text);
        Assert.NotNull(result.Warning);
        Assert.Contains(runtimeIdentifier, result.Warning);
    }

    [Fact]
    public void LeavesManifestWithoutPlatformFieldUntouched()
    {
        var result = Update("appname=demo\nversion=0.0.1", "1.0.0", runtimeIdentifier: "linux-arm64");

        Assert.Equal("appname=demo\nversion= 1.0.0", result.Text);
    }

    [Fact]
    public void LeavesManifestWithoutVersionFieldUntouched()
    {
        var result = Update("appname=demo\nplatform=x86\n", "1.0.0");

        Assert.Equal("appname=demo\nplatform=x86\n", result.Text);
    }

    private static ManifestUpdate Update(string text, string version, string platform = "", string runtimeIdentifier = "", string platformTarget = "")
        => ManifestUpdater.Update(text, version, platform, runtimeIdentifier, platformTarget);
}
