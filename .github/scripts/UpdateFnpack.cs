using System.Text.RegularExpressions;

var docsUri = "https://developer.fnnas.com/docs/cli/fnpack/";
var downloadBaseUri = "https://static2.fnnas.com/fnpack/";
using var httpClient = new HttpClient();
var html = await httpClient.GetStringAsync(docsUri);
var match = Regex.Match(html, @"fnpack-(\d+\.\d+\.\d+)-", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
if (!match.Success)
{
    throw new InvalidOperationException($"Could not parse fnpack version from {docsUri}");
}

var version = match.Groups[1].Value;
Console.WriteLine($"Detected fnpack version {version}");

var outputPath = Environment.GetEnvironmentVariable("GITHUB_OUTPUT");
if (!string.IsNullOrEmpty(outputPath))
{
    await File.AppendAllTextAsync(outputPath, $"version={version}{Environment.NewLine}");
}

var toolsDirectory = Path.Combine("src", "FnPack.MSBuild", "tools");
Directory.CreateDirectory(toolsDirectory);
foreach (var existingFile in Directory.GetFiles(toolsDirectory, "*", SearchOption.AllDirectories))
{
    File.Delete(existingFile);
}

var assets = new[]
{
    (Platform: "linux", Architecture: "amd64", Directory: "linux-x64", FileName: "fnpack"),
    (Platform: "linux", Architecture: "arm", Directory: "linux-arm64", FileName: "fnpack"),
    (Platform: "darwin", Architecture: "amd64", Directory: "osx-x64", FileName: "fnpack"),
    (Platform: "darwin", Architecture: "arm64", Directory: "osx-arm64", FileName: "fnpack"),
    (Platform: "windows", Architecture: "amd64", Directory: "win-x64", FileName: "fnpack.exe"),
};
foreach (var asset in assets)
{
    var uri = $"{downloadBaseUri}fnpack-{version}-{asset.Platform}-{asset.Architecture}";
    var destinationPath = Path.Combine(toolsDirectory, asset.Directory, asset.FileName);
    Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
    Console.WriteLine($"Downloading {asset.Platform}-{asset.Architecture} from {uri}");
    using var response = await httpClient.GetAsync(uri);
    response.EnsureSuccessStatusCode();
    await using var output = File.Create(destinationPath);
    await response.Content.CopyToAsync(output);
    await output.FlushAsync();
    if (output.Length == 0)
    {
        throw new InvalidOperationException($"Downloaded fnpack binary is empty: {uri}");
    }
}
