namespace FnPack.MSBuild;

internal sealed class ManifestUpdate(string text, string? warning)
{
    public string Text { get; } = text;

    public string? Warning { get; } = warning;
}
