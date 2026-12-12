using System.Text.RegularExpressions;

namespace FnPack.MSBuild;

internal static class ManifestUpdater
{
    private static readonly TimeSpan _regexTimeout = TimeSpan.FromSeconds(1);

    public static string Update(string text, string version, string platform)
    {
        text = SetField(text, "version", version);
        if (!string.IsNullOrEmpty(platform))
        {
            text = SetField(text, "platform", platform);
        }

        return text;
    }

    public static string GetAppName(string text)
    {
        var match = Regex.Match(text, @"(?m)^appname[ \t]*=[ \t]*([^\r\n]*)", RegexOptions.None, _regexTimeout);

        return match.Groups[1].Value.Trim();
    }

    public static bool HasField(string text, string name)
        => Regex.IsMatch(text, $@"(?m)^{name}[ \t]*=", RegexOptions.None, _regexTimeout);

    private static string SetField(string text, string name, string value)
        => Regex.Replace(text, $@"(?m)^{name}([ \t]*)=[^\r\n]*", name + "$1= " + value, RegexOptions.None, _regexTimeout);
}
