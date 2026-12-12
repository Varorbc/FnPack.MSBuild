using System.Diagnostics;

namespace FnPack.MSBuild.Tests;

public sealed class PackFpkTargetTests : IDisposable
{
    private static readonly string _currentDirectory = Directory.GetCurrentDirectory();
    private readonly string _projectPath = Path.Combine(_currentDirectory, $"pack-{Guid.NewGuid():N}.proj");
    private readonly string _publishDir = Path.Combine(_currentDirectory, $"publish-{Guid.NewGuid():N}");
    private readonly string _appDir = Path.Combine(_currentDirectory, $"app-{Guid.NewGuid():N}");
    private readonly string _outputFile = Path.Combine(_currentDirectory, $"output-{Guid.NewGuid():N}");

    [Fact]
    public void SkipsTargetWhenFnPackSkipBuildIsTrue()
    {
        WriteProject();

        var (exitCode, _) = Run("PackFpk", ("FnPackSkipBuild", "true"), ("TargetFramework", "net11.0"), ("RuntimeIdentifier", "linux-x64"));

        Assert.Equal(0, exitCode);
    }

    [Fact]
    public void FailsWithoutAppDirectory()
    {
        WriteProject();

        var (exitCode, output) = Run("PackFpk", ("TargetFramework", "net11.0"), ("RuntimeIdentifier", "linux-x64"));

        Assert.NotEqual(0, exitCode);
        Assert.Contains("FnPackAppDir", output);
    }

    [Fact]
    public void StagesAppAndPublishOutput()
    {
        WriteProject();
        Directory.CreateDirectory(_publishDir);
        File.WriteAllText(Path.Combine(_publishDir, "demo.dll"), "binary");
        File.WriteAllText(Path.Combine(_publishDir, "old.fpk"), "stale");
        Directory.CreateDirectory(Path.Combine(_appDir, "cmd"));
        Directory.CreateDirectory(Path.Combine(_appDir, "app", "server"));
        File.WriteAllText(Path.Combine(_appDir, "manifest"), "appname=demo\nversion=0.0.1\nplatform=x86\n");
        File.WriteAllText(Path.Combine(_appDir, "cmd", "main"), "#!/bin/sh");
        File.WriteAllText(Path.Combine(_appDir, "app", "server", "stale.dll"), "stale");

        var (exitCode, _) = Run("StageFnPackApp",
            ("FnPackAppDir", _appDir),
            ("PublishDir", _publishDir + Path.DirectorySeparatorChar),
            ("TargetFramework", "net11.0"),
            ("PackageVersion", "3.2.1"),
            ("RuntimeIdentifier", "linux-arm64"));

        Assert.Equal(0, exitCode);
        Assert.Equal("appname=demo\nversion= 3.2.1\nplatform= arm\n", File.ReadAllText(Path.Combine(_publishDir, "fnpack", "manifest")));
        Assert.Equal("#!/bin/sh", File.ReadAllText(Path.Combine(_publishDir, "fnpack", "cmd", "main")));
        Assert.Equal("binary", File.ReadAllText(Path.Combine(_publishDir, "fnpack", "app", "server", "demo.dll")));
        Assert.False(File.Exists(Path.Combine(_publishDir, "fnpack", "app", "server", "stale.dll")));
        Assert.False(File.Exists(Path.Combine(_publishDir, "fnpack", "app", "server", "old.fpk")));
    }

    [Fact]
    public void ResolvesOutputDirToPublishDir()
    {
        Directory.CreateDirectory(_publishDir);
        File.WriteAllText(Path.Combine(_publishDir, "demo.dll"), "binary");
        Directory.CreateDirectory(_appDir);
        File.WriteAllText(Path.Combine(_appDir, "manifest"), "appname=demo\nversion=0.0.1\nplatform=x86\n");
        WriteProject();

        var (exitCode, _) = Run("WriteOutputDir",
            ("FnPackAppDir", _appDir),
            ("PublishDir", _publishDir + Path.DirectorySeparatorChar),
            ("TargetFramework", "net11.0"),
            ("RuntimeIdentifier", "linux-x64"),
            ("PackageVersion", "1.0.0"),
            ("OutputFile", _outputFile));

        Assert.Equal(0, exitCode);
        Assert.Equal(_publishDir + Path.DirectorySeparatorChar, File.ReadAllText(_outputFile).Trim());
    }

    [Fact]
    public void ResolvesPublishDirDefinedAfterTargetsImport()
    {
        Directory.CreateDirectory(_publishDir);
        File.WriteAllText(Path.Combine(_publishDir, "demo.dll"), "binary");
        Directory.CreateDirectory(_appDir);
        File.WriteAllText(Path.Combine(_appDir, "manifest"), "appname=demo\nversion=0.0.1\nplatform=x86\n");
        WriteProject(_publishDir + Path.DirectorySeparatorChar);

        var (exitCode, _) = Run("StageFnPackApp",
            ("FnPackAppDir", _appDir),
            ("TargetFramework", "net11.0"),
            ("RuntimeIdentifier", "linux-x64"),
            ("PackageVersion", "1.2.3"));

        Assert.Equal(0, exitCode);
        Assert.True(File.Exists(Path.Combine(_publishDir, "fnpack", "manifest")));
        Assert.True(File.Exists(Path.Combine(_publishDir, "fnpack", "app", "server", "demo.dll")));
    }

    [Fact]
    public void RemovesStagingDirectory()
    {
        WriteProject();
        Directory.CreateDirectory(_publishDir);
        File.WriteAllText(Path.Combine(_publishDir, "demo.dll"), "binary");
        Directory.CreateDirectory(_appDir);
        File.WriteAllText(Path.Combine(_appDir, "manifest"), "appname=demo\nversion=0.0.1\nplatform=x86\n");

        var (exitCode, _) = Run("StageFnPackApp;CleanFnPackStaging",
            ("FnPackAppDir", _appDir),
            ("PublishDir", _publishDir + Path.DirectorySeparatorChar),
            ("TargetFramework", "net11.0"),
            ("RuntimeIdentifier", "linux-x64"),
            ("PackageVersion", "1.0.0"));

        Assert.Equal(0, exitCode);
        Assert.False(Directory.Exists(Path.Combine(_publishDir, "fnpack")));
    }

    [Fact]
    public void ResolvesRelativePublishDir()
    {
        var relativeDir = $"relative-{Guid.NewGuid():N}";
        var publishDir = Path.Combine(_currentDirectory, relativeDir);
        Directory.CreateDirectory(publishDir);
        File.WriteAllText(Path.Combine(publishDir, "demo.dll"), "binary");
        Directory.CreateDirectory(_appDir);
        File.WriteAllText(Path.Combine(_appDir, "manifest"), "appname=demo\nversion=0.0.1\nplatform=x86\n");
        WriteProject();

        var (exitCode, _) = Run("StageFnPackApp",
            ("FnPackAppDir", _appDir),
            ("PublishDir", relativeDir + Path.DirectorySeparatorChar),
            ("TargetFramework", "net11.0"),
            ("RuntimeIdentifier", "linux-x64"),
            ("PackageVersion", "1.0.0"));

        Assert.Equal(0, exitCode);
        Assert.True(File.Exists(Path.Combine(publishDir, "fnpack", "manifest")));
        Assert.True(File.Exists(Path.Combine(publishDir, "fnpack", "app", "server", "demo.dll")));
        DeleteDirectory(publishDir);
    }

    [Fact]
    public void SkipsCleanupWithoutPublishDir()
    {
        var stagingDir = Path.Combine(_currentDirectory, "fnpack");
        Directory.CreateDirectory(stagingDir);
        File.WriteAllText(Path.Combine(stagingDir, "keep.txt"), "keep");
        WriteProject();

        try
        {
            var (exitCode, _) = Run("CleanFnPackStaging", ("TargetFramework", "net11.0"), ("RuntimeIdentifier", "linux-x64"));

            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(Path.Combine(stagingDir, "keep.txt")));
        }
        finally
        {
            DeleteDirectory(stagingDir);
        }
    }

    [Fact]
    public void ExcludesCustomOutputDirectory()
    {
        WriteProject();
        var outputDir = Path.Combine(_publishDir, "custom-output");
        Directory.CreateDirectory(outputDir);
        File.WriteAllText(Path.Combine(_publishDir, "demo.dll"), "binary");
        File.WriteAllText(Path.Combine(outputDir, "stale.txt"), "stale");
        Directory.CreateDirectory(_appDir);
        File.WriteAllText(Path.Combine(_appDir, "manifest"), "appname=demo\nversion=0.0.1\nplatform=x86\n");

        var (exitCode, _) = Run("WriteOutputDir",
            ("FnPackAppDir", _appDir),
            ("PublishDir", _publishDir + Path.DirectorySeparatorChar),
            ("TargetFramework", "net11.0"),
            ("PackageVersion", "1.0.0"),
            ("FnPackOutputDir", "custom-output" + Path.DirectorySeparatorChar),
            ("RuntimeIdentifier", "linux-arm64"),
            ("OutputFile", _outputFile));

        Assert.Equal(0, exitCode);
        Assert.Equal(outputDir + Path.DirectorySeparatorChar, File.ReadAllText(_outputFile).Trim());
        Assert.True(File.Exists(Path.Combine(_publishDir, "fnpack", "app", "server", "demo.dll")));
        Assert.False(File.Exists(Path.Combine(_publishDir, "fnpack", "app", "server", "stale.txt")));
    }

    [Fact]
    public void SkipsUnsupportedRuntimeIdentifier()
    {
        WriteProject();

        var (exitCode, _) = Run("PackFpk", ("TargetFramework", "net11.0"), ("RuntimeIdentifier", "win-x64"));

        Assert.Equal(0, exitCode);
        Assert.False(Directory.Exists(Path.Combine(_currentDirectory, "fnpack")));
    }

    [Theory]
    [InlineData("linux-x64", "x86")]
    [InlineData("linux-arm64", "arm")]
    public void RenamesOutputWithPlatform(string runtimeIdentifier, string platform)
    {
        WriteProject();
        Directory.CreateDirectory(_publishDir);
        File.WriteAllText(Path.Combine(_publishDir, "demo.dll"), "binary");
        File.WriteAllText(Path.Combine(_publishDir, "demo.fpk"), "package");
        Directory.CreateDirectory(_appDir);
        File.WriteAllText(Path.Combine(_appDir, "manifest"), "appname=demo\nversion=0.0.1\nplatform=x86\n");

        var (exitCode, _) = Run("StageFnPackApp;RenameFnPackOutput",
            ("FnPackAppDir", _appDir),
            ("PublishDir", _publishDir + Path.DirectorySeparatorChar),
            ("TargetFramework", "net11.0"),
            ("RuntimeIdentifier", runtimeIdentifier),
            ("PackageVersion", "1.0.0"));

        Assert.Equal(0, exitCode);
        Assert.False(File.Exists(Path.Combine(_publishDir, "demo.fpk")));
        Assert.True(File.Exists(Path.Combine(_publishDir, $"demo-{platform}.fpk")));
    }

    [Theory]
    [InlineData("linux-x64", "x86")]
    [InlineData("linux-arm64", "arm")]
    public void WritesPlatformFromRuntimeIdentifier(string runtimeIdentifier, string platform)
    {
        WriteProject();
        Directory.CreateDirectory(_publishDir);
        File.WriteAllText(Path.Combine(_publishDir, "demo.dll"), "binary");
        Directory.CreateDirectory(_appDir);
        File.WriteAllText(Path.Combine(_appDir, "manifest"), "appname=demo\nversion=0.0.1\nplatform=x86\n");

        var (exitCode, _) = Run("StageFnPackApp",
            ("FnPackAppDir", _appDir),
            ("PublishDir", _publishDir + Path.DirectorySeparatorChar),
            ("TargetFramework", "net11.0"),
            ("RuntimeIdentifier", runtimeIdentifier),
            ("PackageVersion", "1.0.0"));

        Assert.Equal(0, exitCode);
        Assert.Contains($"platform= {platform}", File.ReadAllText(Path.Combine(_publishDir, "fnpack", "manifest")));
    }

    [Fact]
    public void SkipsStageWithoutTargetFramework()
    {
        WriteProject();

        var (exitCode, _) = Run("StageFnPackApp", ("RuntimeIdentifier", "linux-x64"));

        Assert.Equal(0, exitCode);
        Assert.False(Directory.Exists(Path.Combine(_currentDirectory, "fnpack")));
    }

    [Fact]
    public void StagingDirIsAbsoluteForRelativePublishDir()
    {
        var relativeDir = $"relative-{Guid.NewGuid():N}";
        var publishDir = Path.Combine(_currentDirectory, relativeDir);
        Directory.CreateDirectory(publishDir);
        File.WriteAllText(Path.Combine(publishDir, "demo.dll"), "binary");
        Directory.CreateDirectory(_appDir);
        File.WriteAllText(Path.Combine(_appDir, "manifest"), "appname=demo\nversion=0.0.1\nplatform=x86\n");
        WriteProject();

        try
        {
            var (exitCode, _) = Run("WriteStagingDir",
                ("FnPackAppDir", _appDir),
                ("PublishDir", relativeDir + Path.DirectorySeparatorChar),
                ("TargetFramework", "net11.0"),
                ("RuntimeIdentifier", "linux-x64"),
                ("PackageVersion", "1.0.0"),
                ("OutputFile", _outputFile));

            Assert.Equal(0, exitCode);
            var stagingDir = File.ReadAllText(_outputFile).Trim();
            Assert.True(Path.IsPathRooted(stagingDir));
            Assert.Equal(
                Path.GetFullPath(Path.Combine(publishDir, "fnpack")),
                Path.GetFullPath(stagingDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        }
        finally
        {
            DeleteDirectory(publishDir);
        }
    }

    [Fact]
    public void CopiesPublishOutputWhenOutputDirIsAncestor()
    {
        WriteProject();
        var parentDir = Path.Combine(_currentDirectory, $"parent-{Guid.NewGuid():N}");
        var publishDir = Path.Combine(parentDir, "publish");
        Directory.CreateDirectory(publishDir);
        File.WriteAllText(Path.Combine(publishDir, "demo.dll"), "binary");
        Directory.CreateDirectory(_appDir);
        File.WriteAllText(Path.Combine(_appDir, "manifest"), "appname=demo\nversion=0.0.1\nplatform=x86\n");

        try
        {
            var (exitCode, _) = Run("StageFnPackApp",
                ("FnPackAppDir", _appDir),
                ("PublishDir", publishDir + Path.DirectorySeparatorChar),
                ("FnPackOutputDir", parentDir + Path.DirectorySeparatorChar),
                ("TargetFramework", "net11.0"),
                ("RuntimeIdentifier", "linux-x64"),
                ("PackageVersion", "1.0.0"));

            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(Path.Combine(publishDir, "fnpack", "app", "server", "demo.dll")));
        }
        finally
        {
            DeleteDirectory(parentDir);
        }
    }

    [Fact]
    public void RenamesOutputWithoutTrailingSlash()
    {
        WriteProject();
        Directory.CreateDirectory(_publishDir);
        File.WriteAllText(Path.Combine(_publishDir, "demo.dll"), "binary");
        var outputDir = Path.Combine(_publishDir, "out");
        Directory.CreateDirectory(outputDir);
        File.WriteAllText(Path.Combine(outputDir, "demo.fpk"), "package");
        Directory.CreateDirectory(_appDir);
        File.WriteAllText(Path.Combine(_appDir, "manifest"), "appname=demo\nversion=0.0.1\nplatform=x86\n");

        var (exitCode, _) = Run("StageFnPackApp;RenameFnPackOutput",
            ("FnPackAppDir", _appDir),
            ("PublishDir", _publishDir + Path.DirectorySeparatorChar),
            ("FnPackOutputDir", outputDir),
            ("TargetFramework", "net11.0"),
            ("RuntimeIdentifier", "linux-arm64"),
            ("PackageVersion", "1.0.0"));

        Assert.Equal(0, exitCode);
        Assert.False(File.Exists(Path.Combine(outputDir, "demo.fpk")));
        Assert.True(File.Exists(Path.Combine(outputDir, "demo-arm.fpk")));
    }

    [Fact]
    public void FailsWhenManifestMissing()
    {
        WriteProject();
        Directory.CreateDirectory(_publishDir);
        File.WriteAllText(Path.Combine(_publishDir, "demo.dll"), "binary");
        Directory.CreateDirectory(_appDir);

        var (exitCode, output) = Run("StageFnPackApp",
            ("FnPackAppDir", _appDir),
            ("PublishDir", _publishDir + Path.DirectorySeparatorChar),
            ("TargetFramework", "net11.0"),
            ("RuntimeIdentifier", "linux-x64"),
            ("PackageVersion", "1.0.0"));

        Assert.NotEqual(0, exitCode);
        Assert.Contains("manifest", output);
    }

    [Fact]
    public void FailsWhenPublishOutputEmpty()
    {
        WriteProject();
        Directory.CreateDirectory(_publishDir);
        Directory.CreateDirectory(_appDir);
        File.WriteAllText(Path.Combine(_appDir, "manifest"), "appname=demo\nversion=0.0.1\nplatform=x86\n");

        var (exitCode, output) = Run("StageFnPackApp",
            ("FnPackAppDir", _appDir),
            ("PublishDir", _publishDir + Path.DirectorySeparatorChar),
            ("TargetFramework", "net11.0"),
            ("RuntimeIdentifier", "linux-x64"),
            ("PackageVersion", "1.0.0"));

        Assert.NotEqual(0, exitCode);
        Assert.Contains("PublishDir", output);
    }

    [Fact]
    public void FailsWhenManifestLacksAppName()
    {
        WriteProject();
        Directory.CreateDirectory(_publishDir);
        File.WriteAllText(Path.Combine(_publishDir, "demo.dll"), "binary");
        Directory.CreateDirectory(_appDir);
        File.WriteAllText(Path.Combine(_appDir, "manifest"), "version=0.0.1\nplatform=x86\n");

        var (exitCode, output) = Run("StageFnPackApp",
            ("FnPackAppDir", _appDir),
            ("PublishDir", _publishDir + Path.DirectorySeparatorChar),
            ("TargetFramework", "net11.0"),
            ("RuntimeIdentifier", "linux-x64"),
            ("PackageVersion", "1.0.0"));

        Assert.NotEqual(0, exitCode);
        Assert.Contains("appname", output);
    }

    [Fact]
    public void FailsWhenManifestLacksVersion()
    {
        WriteProject();
        Directory.CreateDirectory(_publishDir);
        File.WriteAllText(Path.Combine(_publishDir, "demo.dll"), "binary");
        Directory.CreateDirectory(_appDir);
        File.WriteAllText(Path.Combine(_appDir, "manifest"), "appname=demo\nplatform=x86\n");

        var (exitCode, output) = Run("StageFnPackApp",
            ("FnPackAppDir", _appDir),
            ("PublishDir", _publishDir + Path.DirectorySeparatorChar),
            ("TargetFramework", "net11.0"),
            ("RuntimeIdentifier", "linux-x64"),
            ("PackageVersion", "1.0.0"));

        Assert.NotEqual(0, exitCode);
        Assert.Contains("version", output);
    }

    [Fact]
    public void FailsWhenManifestLacksPlatform()
    {
        WriteProject();
        Directory.CreateDirectory(_publishDir);
        File.WriteAllText(Path.Combine(_publishDir, "demo.dll"), "binary");
        Directory.CreateDirectory(_appDir);
        File.WriteAllText(Path.Combine(_appDir, "manifest"), "appname=demo\nversion=0.0.1\n");

        var (exitCode, output) = Run("StageFnPackApp",
            ("FnPackAppDir", _appDir),
            ("PublishDir", _publishDir + Path.DirectorySeparatorChar),
            ("TargetFramework", "net11.0"),
            ("RuntimeIdentifier", "linux-x64"),
            ("PackageVersion", "1.0.0"));

        Assert.NotEqual(0, exitCode);
        Assert.Contains("platform", output);
    }

    [Fact]
    public void CopiesPublishOutputWithoutTrailingPublishDir()
    {
        WriteProject();
        Directory.CreateDirectory(_publishDir);
        File.WriteAllText(Path.Combine(_publishDir, "demo.dll"), "binary");
        Directory.CreateDirectory(_appDir);
        File.WriteAllText(Path.Combine(_appDir, "manifest"), "appname=demo\nversion=0.0.1\nplatform=x86\n");

        var (exitCode, _) = Run("StageFnPackApp",
            ("FnPackAppDir", _appDir),
            ("PublishDir", _publishDir),
            ("TargetFramework", "net11.0"),
            ("RuntimeIdentifier", "linux-x64"),
            ("PackageVersion", "1.0.0"));

        Assert.Equal(0, exitCode);
        Assert.True(File.Exists(Path.Combine(_publishDir, "fnpack", "app", "server", "demo.dll")));
    }

    private void WriteProject(string? latePublishDir = null)
    {
        var targetsPath = Path.Combine(FindRepositoryRoot(), "src", "FnPack.MSBuild", "buildTransitive", "FnPack.MSBuild.targets");
        var tasksAssembly = typeof(ManifestUpdater).Assembly.Location;
        var lateGroup = latePublishDir is null
            ? string.Empty
            : $"""
            <PropertyGroup>
                <PublishDir>{latePublishDir}</PublishDir>
              </PropertyGroup>
            """;
        File.WriteAllText(_projectPath, $"""
            <Project>
              <PropertyGroup>
                <FnPackTasksAssembly>{tasksAssembly}</FnPackTasksAssembly>
              </PropertyGroup>
              <Import Project="{targetsPath}" />
              {lateGroup}
              <Target Name="WriteOutputDir" DependsOnTargets="StageFnPackApp">
                <WriteLinesToFile File="$(OutputFile)" Lines="$(_FnPackOutputDir)" Overwrite="true" />
              </Target>
              <Target Name="WriteStagingDir" DependsOnTargets="StageFnPackApp">
                <WriteLinesToFile File="$(OutputFile)" Lines="$(_FnPackStagingDir)" Overwrite="true" />
              </Target>
            </Project>
            """);
    }

    private (int ExitCode, string Output) Run(string target, params (string Key, string Value)[] properties)
    {
        var startInfo = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        startInfo.ArgumentList.Add("msbuild");
        startInfo.ArgumentList.Add(_projectPath);
        startInfo.ArgumentList.Add($"-t:{target}");
        startInfo.ArgumentList.Add("-nologo");
        startInfo.ArgumentList.Add("-v:m");
        foreach (var (key, value) in properties)
        {
            startInfo.ArgumentList.Add($"-p:{key}={value}");
        }

        using var process = Process.Start(startInfo)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        process.WaitForExit();

        return (process.ExitCode, output.GetAwaiter().GetResult() + error.GetAwaiter().GetResult());
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "FnPack.MSBuild.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("未找到仓库根目录 FnPack.MSBuild.slnx");
    }

    public void Dispose()
    {
        File.Delete(_projectPath);
        File.Delete(_outputFile);
        DeleteDirectory(_publishDir);
        DeleteDirectory(_appDir);
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
