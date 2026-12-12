using System.Text.RegularExpressions;

var docsUri = new UriBuilder
{
    Scheme = Uri.UriSchemeHttps,
    Host = "developer.fnnas.com",
    Path = "/docs/cli/fnpack/",
}.Uri;
var downloadBaseUri = new UriBuilder
{
    Scheme = Uri.UriSchemeHttps,
    Host = "static2.fnnas.com",
    Path = "/fnpack/",
}.Uri;

using var httpClient = new HttpClient();
httpClient.Timeout = TimeSpan.FromMinutes(2);
using var docsTimeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
var html = await httpClient.GetStringAsync(docsUri, docsTimeout.Token);
var match = Regex.Match(
    html,
    @"fnpack-(\d+\.\d+\.\d+)-",
    RegexOptions.CultureInvariant,
    TimeSpan.FromSeconds(1));
if (!match.Success)
{
    throw new InvalidOperationException($"Could not parse fnpack version from {docsUri}");
}

var version = match.Groups[1].Value;
Console.WriteLine($"Detected fnpack version {version}");

var outputPath = Environment.GetEnvironmentVariable("GITHUB_OUTPUT")
    ?? throw new InvalidOperationException("GITHUB_OUTPUT is not set");
await File.AppendAllTextAsync(outputPath, $"version={version}{Environment.NewLine}");

var assets = new[]
{
    (Platform: "linux", Architecture: "amd64", Directory: "linux-x64", FileName: "fnpack"),
    (Platform: "linux", Architecture: "arm64", Directory: "linux-arm64", FileName: "fnpack"),
    (Platform: "darwin", Architecture: "amd64", Directory: "osx-x64", FileName: "fnpack"),
    (Platform: "darwin", Architecture: "arm64", Directory: "osx-arm64", FileName: "fnpack"),
    (Platform: "windows", Architecture: "amd64", Directory: "win-x64", FileName: "fnpack.exe"),
};

var downloadDirectory = Path.Combine(Path.GetTempPath(), $"fnpack-update-{Guid.NewGuid():N}");
Directory.CreateDirectory(downloadDirectory);

try
{
    foreach (var asset in assets)
    {
        var suffix = asset.FileName.EndsWith(".exe", StringComparison.Ordinal) ? ".exe" : string.Empty;
        var uri = new Uri(
            downloadBaseUri,
            $"fnpack-{version}-{asset.Platform}-{asset.Architecture}{suffix}");
        var downloadPath = Path.Combine(downloadDirectory, $"{asset.Directory}-{asset.FileName}");

        Console.WriteLine($"Downloading {asset.Platform}-{asset.Architecture} from {uri}");
        using var downloadTimeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        using var response = await httpClient.GetAsync(uri, downloadTimeout.Token);
        response.EnsureSuccessStatusCode();

        await using var output = File.Create(downloadPath);
        await response.Content.CopyToAsync(output, downloadTimeout.Token);
        await output.FlushAsync(downloadTimeout.Token);

        if (output.Length == 0)
        {
            throw new InvalidOperationException($"Downloaded fnpack binary is empty: {uri}");
        }
    }

    foreach (var asset in assets)
    {
        var sourcePath = Path.Combine(downloadDirectory, $"{asset.Directory}-{asset.FileName}");
        var destinationPath = Path.Combine(
            "src",
            "FnPack.MSBuild",
            "tools",
            asset.Directory,
            asset.FileName);

        File.Copy(sourcePath, destinationPath, overwrite: true);
    }
}
finally
{
    Directory.Delete(downloadDirectory, recursive: true);
}
