using Microsoft.Build.Framework;
using Task = Microsoft.Build.Utilities.Task;

namespace FnPack.MSBuild;

public sealed class UpdateManifest : Task
{
    [Required]
    public string ManifestPath { get; set; } = string.Empty;

    [Required]
    public string Version { get; set; } = string.Empty;

    public string Platform { get; set; } = string.Empty;

    public string RuntimeIdentifier { get; set; } = string.Empty;

    public string PlatformTarget { get; set; } = string.Empty;

    public override bool Execute()
    {
        var result = ManifestUpdater.Update(File.ReadAllText(ManifestPath), Version, Platform, RuntimeIdentifier, PlatformTarget);
        File.WriteAllText(ManifestPath, result.Text);
        if (result.Warning is not null)
        {
            Log.LogWarning(result.Warning);
        }

        return true;
    }
}
