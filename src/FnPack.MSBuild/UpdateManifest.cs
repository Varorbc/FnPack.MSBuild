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

    [Output]
    public string AppName { get; set; } = string.Empty;

    public override bool Execute()
    {
        var text = File.ReadAllText(ManifestPath);
        AppName = ManifestUpdater.GetAppName(text);
        if (string.IsNullOrEmpty(AppName))
        {
            Log.LogError("manifest 配置不完整，缺少 appname：{0}", ManifestPath);

            return false;
        }

        if (!ManifestUpdater.HasField(text, "version"))
        {
            Log.LogError("manifest 配置不完整，缺少 version：{0}", ManifestPath);

            return false;
        }

        if (!string.IsNullOrEmpty(Platform) && !ManifestUpdater.HasField(text, "platform"))
        {
            Log.LogError("manifest 配置不完整，缺少 platform：{0}", ManifestPath);

            return false;
        }

        File.WriteAllText(ManifestPath, ManifestUpdater.Update(text, Version, Platform));

        return true;
    }
}