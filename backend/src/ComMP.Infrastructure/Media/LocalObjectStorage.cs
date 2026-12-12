using ComMP.Application.Content;
using Microsoft.Extensions.Options;

namespace ComMP.Infrastructure.Media;

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>"local" for now; an S3-compatible adapter (Cloudflare R2) comes with staging (D-11).</summary>
    public string Provider { get; set; } = "local";

    /// <summary>Folder for the local provider; a relative path is resolved against <see cref="BaseDirectory"/>. One folder per product.</summary>
    public string LocalRoot { get; set; } = string.Empty;

    /// <summary>Set by the API to the product folder (deployments/{product}); falls back to the content root.</summary>
    public string? BaseDirectory { get; set; }
}

/// <summary>Development object storage on the local disk. Keys are server-generated, so no client path reaches the disk.</summary>
public sealed class LocalObjectStorage(IOptions<StorageOptions> options, string contentRoot) : IObjectStorage
{
    private readonly string _root = Path.GetFullPath(Path.Combine(options.Value.BaseDirectory ?? contentRoot, options.Value.LocalRoot));

    public async Task PutAsync(string key, byte[] bytes, string contentType, CancellationToken ct)
    {
        var path = PathOf(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path, bytes, ct).ConfigureAwait(false);
    }

    public async Task<byte[]?> GetAsync(string key, CancellationToken ct)
    {
        var path = PathOf(key);
        return File.Exists(path) ? await File.ReadAllBytesAsync(path, ct).ConfigureAwait(false) : null;
    }

    public Task DeleteAsync(string key, CancellationToken ct)
    {
        var path = PathOf(key);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }

    private string PathOf(string key)
    {
        var path = Path.GetFullPath(Path.Combine(_root, key));
        return path.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            ? path
            : throw new InvalidOperationException("Storage key escapes the storage root.");
    }
}
