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

    public override bool Execute()
    {
        File.WriteAllText(ManifestPath, ManifestUpdater.Update(File.ReadAllText(ManifestPath), Version, Platform));

        return true;
    }
}