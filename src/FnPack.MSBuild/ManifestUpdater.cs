using System.Text.RegularExpressions;

namespace FnPack.MSBuild;

internal static class ManifestUpdater
{
    public static ManifestUpdate Update(string text, string version, string platform, string runtimeIdentifier, string platformTarget)
    {
        text = SetField(text, "version", version);
        var (resolved, warning) = ResolvePlatform(platform, runtimeIdentifier, platformTarget);
        if (resolved is not null)
        {
            text = SetField(text, "platform", resolved);
        }

        return new ManifestUpdate(text, warning);
    }

    private static (string? Platform, string? Warning) ResolvePlatform(string platform, string runtimeIdentifier, string platformTarget)
    {
        if (!string.IsNullOrEmpty(platform))
        {
            return (platform, null);
        }

        var architecture = GetArchitecture(runtimeIdentifier, platformTarget);
        if (string.IsNullOrEmpty(architecture))
        {
            return (null, null);
        }

        var resolved = architecture.ToLowerInvariant() switch
        {
            "x64" or "amd64" or "x86_64" or "x86" or "i686" => "x86",
            "arm64" or "aarch64" or "arm" => "arm",
            _ => null,
        };

        return resolved is null
            ? (null, $"无法从 RuntimeIdentifier {runtimeIdentifier} / PlatformTarget {platformTarget} 推断 platform，保持 manifest 原值")
            : (resolved, null);
    }

    private static string GetArchitecture(string runtimeIdentifier, string platformTarget)
    {
        if (!string.IsNullOrEmpty(runtimeIdentifier))
        {
            return runtimeIdentifier.Substring(runtimeIdentifier.LastIndexOf('-') + 1);
        }

        if (!string.Equals(platformTarget, "AnyCPU", StringComparison.OrdinalIgnoreCase))
        {
            return platformTarget;
        }

        return string.Empty;
    }

    private static string SetField(string text, string name, string value)
        => Regex.Replace(text, $@"(?m)^{name}([ \t]*)=[^\r\n]*", name + "$1= " + value, RegexOptions.None, TimeSpan.FromSeconds(1));
}
