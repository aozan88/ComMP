namespace ComMP.ArchitectureTests;

/// <summary>
/// D-13: global query filters are defence in depth for hard boundaries; bypassing them
/// with IgnoreQueryFilters() is allowed only in the files listed here, each with a reason.
/// </summary>
public sealed class QueryFilterBypassTests
{
    private static readonly HashSet<string> AllowList = new(StringComparer.Ordinal)
    {
        // "src/ComMP.Infrastructure/...cs", // reason
    };

    [Fact]
    public void IgnoreQueryFilters_is_used_only_in_allow_listed_files()
    {
        var backend = FindBackendDir();
        var offenders = Directory.EnumerateFiles(Path.Combine(backend, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(f => File.ReadAllText(f).Contains("IgnoreQueryFilters", StringComparison.Ordinal))
            .Select(f => Path.GetRelativePath(backend, f).Replace('\\', '/'))
            .Where(f => !AllowList.Contains(f))
            .ToList();

        Assert.True(offenders.Count == 0, $"IgnoreQueryFilters outside the allow-list: {string.Join(", ", offenders)}");
    }

    private static string FindBackendDir()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "ComMP.sln")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("backend/ComMP.sln not found.");
    }
}
