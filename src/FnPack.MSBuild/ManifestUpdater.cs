using System.Text.RegularExpressions;

namespace FnPack.MSBuild;

internal static class ManifestUpdater
{
    public static string Update(string text, string version, string platform)
    {
        text = SetField(text, "version", version);
        if (!string.IsNullOrEmpty(platform))
        {
            text = SetField(text, "platform", platform);
        }

        return text;
    }

    private static string SetField(string text, string name, string value)
        => Regex.Replace(text, $@"(?m)^{name}([ \t]*)=[^\r\n]*", name + "$1= " + value, RegexOptions.None, TimeSpan.FromSeconds(1));
}
