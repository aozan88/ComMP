using ComMP.Domain.Content;

namespace ComMP.Application.Content;

/// <summary>Object storage (D-11): the local filesystem in development, S3-compatible storage later.</summary>
public interface IObjectStorage
{
    Task PutAsync(string key, byte[] bytes, string contentType, CancellationToken ct);

    Task<byte[]?> GetAsync(string key, CancellationToken ct);

    Task DeleteAsync(string key, CancellationToken ct);
}

/// <summary>A checked, re-encoded upload. The public rendition carries no metadata (no EXIF or location).</summary>
public sealed record ProcessedImage(string OriginalContentType, byte[] PublicJpeg, int Width, int Height);

/// <summary>Image checks and renditions (D-11): signature check, size and pixel caps, metadata stripping, crops.</summary>
public interface IImageProcessor
{
    /// <summary>Validates the file by its signature and dimensions; throws a validation DomainException otherwise.</summary>
    ProcessedImage Process(ReadOnlySpan<byte> upload);

    /// <summary>A centre crop of a public rendition for a channel (JPEG).</summary>
    byte[] Crop(byte[] publicJpeg, AspectRatio aspect);
}
