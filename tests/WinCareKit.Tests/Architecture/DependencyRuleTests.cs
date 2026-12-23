using System.IO;
using System.Xml.Linq;
using Xunit;

namespace WinCareKit.Tests.Architecture;

/// <summary>
/// Enforces ADR 0001 (docs/adr/0001-clean-architecture-layers.md) against the
/// real project files, so a forbidden reference fails CI instead of relying
/// on review alone.
/// </summary>
public sealed class DependencyRuleTests
{
    private static readonly string RepositoryRoot = FindRepositoryRoot();

    public static TheoryData<string, string[]> AllowedProjectReferences => new()
    {
        { "WinCareKit.Domain", [] },
        { "WinCareKit.Application", ["WinCareKit.Domain"] },
        { "WinCareKit.Windows", ["WinCareKit.Application"] },
        { "WinCareKit.Infrastructure", ["WinCareKit.Application"] },
        {
            "WinCareKit.App",
            ["WinCareKit.Application", "WinCareKit.Infrastructure", "WinCareKit.Windows"]
        },
    };

    [Theory]
    [MemberData(nameof(AllowedProjectReferences))]
    public void ProjectReferences_MatchAdr0001(string projectName, string[] allowedReferences)
    {
        string[] actualReferences = ReadProjectReferences(projectName);

        Assert.Equal(
            allowedReferences.OrderBy(name => name, StringComparer.Ordinal),
            actualReferences.OrderBy(name => name, StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("WinCareKit.Domain", "net10.0")]
    [InlineData("WinCareKit.Application", "net10.0")]
    [InlineData("WinCareKit.Infrastructure", "net10.0")]
    [InlineData("WinCareKit.Windows", "net10.0-windows")]
    [InlineData("WinCareKit.App", "net10.0-windows")]
    public void TargetFramework_MatchesLayer(string projectName, string expectedFramework)
    {
        XDocument project = LoadProject(projectName);
        string? framework = project.Descendants("TargetFramework").SingleOrDefault()?.Value;

        Assert.Equal(expectedFramework, framework);
    }

    [Theory]
    [InlineData("WinCareKit.Domain")]
    [InlineData("WinCareKit.Application")]
    [InlineData("WinCareKit.Infrastructure")]
    [InlineData("WinCareKit.Windows")]
    public void NonUiProjects_DoNotUseWpf(string projectName)
    {
        XDocument project = LoadProject(projectName);
        string? useWpf = project.Descendants("UseWPF").SingleOrDefault()?.Value;

        Assert.NotEqual("true", useWpf, StringComparer.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("WinCareKit.Domain")]
    [InlineData("WinCareKit.Application")]
    public void CoreProjects_SourceDoesNotTouchWindowsApis(string projectName)
    {
        string[] forbiddenTokens =
        [
            "System.Windows",
            "Microsoft.Win32",
            "System.Management",
            "Process.Start",
            "DllImport",
            "LibraryImport",
        ];

        AssertSourceDoesNotContain(projectName, forbiddenTokens);
    }

    [Fact]
    public void App_SourceDoesNotCallWindowsApisDirectly()
    {
        string[] forbiddenTokens =
        [
            "Microsoft.Win32",
            "System.Management",
            "Process.Start",
            "DllImport",
            "LibraryImport",
        ];

        AssertSourceDoesNotContain("WinCareKit.App", forbiddenTokens);
    }

    private static void AssertSourceDoesNotContain(string projectName, string[] forbiddenTokens)
    {
        string projectDirectory = Path.Combine(RepositoryRoot, "src", projectName);
        IEnumerable<string> sourceFiles = Directory
            .EnumerateFiles(projectDirectory, "*.cs", SearchOption.AllDirectories)
            .Where(path => !IsBuildOutput(path));

        foreach (string sourceFile in sourceFiles)
        {
            string content = File.ReadAllText(sourceFile);
            foreach (string token in forbiddenTokens)
            {
                Assert.False(
                    content.Contains(token, StringComparison.Ordinal),
                    $"{projectName} source '{Path.GetFileName(sourceFile)}' contains forbidden token '{token}'.");
            }
        }
    }

    private static bool IsBuildOutput(string path)
    {
        string[] segments = path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return segments.Contains("bin", StringComparer.OrdinalIgnoreCase)
            || segments.Contains("obj", StringComparer.OrdinalIgnoreCase);
    }

    private static string[] ReadProjectReferences(string projectName)
    {
        XDocument project = LoadProject(projectName);
        return project
            .Descendants("ProjectReference")
            .Select(element => element.Attribute("Include")?.Value)
            .Where(include => include is not null)
            .Select(include => Path.GetFileNameWithoutExtension(include!.Replace('\\', '/')))
            .ToArray();
    }

    private static XDocument LoadProject(string projectName)
    {
        string path = Path.Combine(RepositoryRoot, "src", projectName, projectName + ".csproj");
        Assert.True(File.Exists(path), $"Project file not found: {path}");
        return XDocument.Load(path);
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "WinCareKit.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException(
            "Could not locate WinCareKit.slnx above the test output directory.");
    }
}
