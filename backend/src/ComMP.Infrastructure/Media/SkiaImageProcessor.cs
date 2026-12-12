using ComMP.Application.Content;
using ComMP.Domain.Common;
using ComMP.Domain.Content;
using SkiaSharp;

namespace ComMP.Infrastructure.Media;

/// <summary>
/// Image checks and renditions with SkiaSharp (D-11). The type is decided by the file signature, not the
/// client's MIME header; dimensions are capped; the public rendition is a fresh JPEG encode, so EXIF,
/// GPS and every other metadata block of the upload is dropped.
/// </summary>
public sealed class SkiaImageProcessor : IImageProcessor
{
    public const int MaxPixels = 40_000_000;
    public const int MaxEdge = 8000;
    public const int MinEdge = 200;
    public const int PublicLongEdge = 2048;
    private const int Quality = 85;

    public ProcessedImage Process(ReadOnlySpan<byte> upload)
    {
        var contentType = Sniff(upload) ?? throw new DomainException("validation", "Only JPEG, PNG or WebP images are accepted.");
        using var data = SKData.CreateCopy(upload);
        using var codec = SKCodec.Create(data) ?? throw new DomainException("validation", "The image could not be read.");
        var (w, h) = (codec.Info.Width, codec.Info.Height);
        if (w > MaxEdge || h > MaxEdge || (long)w * h > MaxPixels)
        {
            throw new DomainException("validation", $"The image is too large (max {MaxEdge} px per side).");
        }

        if (w < MinEdge || h < MinEdge)
        {
            throw new DomainException("validation", $"The image is too small (min {MinEdge} px per side).");
        }

        using var decoded = SKBitmap.Decode(codec) ?? throw new DomainException("validation", "The image could not be decoded.");
        using var upright = Orient(decoded, codec.EncodedOrigin);
        var scale = Math.Min(1.0, (double)PublicLongEdge / Math.Max(upright.Width, upright.Height));
        var size = new SKSizeI(Math.Max(1, (int)Math.Round(upright.Width * scale)), Math.Max(1, (int)Math.Round(upright.Height * scale)));
        using var resized = scale < 1.0 ? upright.Resize(size, new SKSamplingOptions(SKCubicResampler.Mitchell)) : null;
        var final = resized ?? upright;
        return new ProcessedImage(contentType, Encode(final), final.Width, final.Height);
    }

    public byte[] Crop(byte[] publicJpeg, AspectRatio aspect)
    {
        var (tw, th) = aspect switch
        {
            AspectRatio.Square => (1080, 1080),
            AspectRatio.Portrait => (1080, 1350),
            _ => (1200, 630),
        };
        using var source = SKImage.FromEncodedData(publicJpeg) ?? throw new InvalidOperationException("Stored rendition is unreadable.");
        var targetRatio = (float)tw / th;
        var srcRatio = (float)source.Width / source.Height;
        var src = srcRatio > targetRatio
            ? SKRect.Create((source.Width - (source.Height * targetRatio)) / 2, 0, source.Height * targetRatio, source.Height)
            : SKRect.Create(0, (source.Height - (source.Width / targetRatio)) / 2, source.Width, source.Width / targetRatio);
        using var surface = SKSurface.Create(new SKImageInfo(tw, th, SKColorType.Rgba8888, SKAlphaType.Premul));
        surface.Canvas.Clear(SKColors.White);
        surface.Canvas.DrawImage(source, src, SKRect.Create(0, 0, tw, th), new SKSamplingOptions(SKCubicResampler.Mitchell), null);
        using var snapshot = surface.Snapshot();
        using var encoded = snapshot.Encode(SKEncodedImageFormat.Jpeg, Quality);
        return encoded.ToArray();
    }

    /// <summary>The real type from the first bytes: JPEG, PNG or WebP. Anything else is refused.</summary>
    public static string? Sniff(ReadOnlySpan<byte> b)
    {
        if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF)
        {
            return "image/jpeg";
        }

        if (b.Length >= 8 && b[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
        {
            return "image/png";
        }

        return b.Length >= 12 && b[..4].SequenceEqual("RIFF"u8) && b[8..12].SequenceEqual("WEBP"u8) ? "image/webp" : null;
    }

    /// <summary>Encodes as JPEG on white (transparent areas would turn black otherwise). The encoder writes no EXIF.</summary>
    public static byte[] Encode(SKBitmap bitmap)
    {
        ArgumentNullException.ThrowIfNull(bitmap);
        using var surface = SKSurface.Create(new SKImageInfo(bitmap.Width, bitmap.Height, SKColorType.Rgba8888, SKAlphaType.Premul));
        surface.Canvas.Clear(SKColors.White);
        surface.Canvas.DrawBitmap(bitmap, 0, 0, SKSamplingOptions.Default, null);
        using var image = surface.Snapshot();
        using var encoded = image.Encode(SKEncodedImageFormat.Jpeg, Quality);
        return encoded.ToArray();
    }

    /// <summary>Applies the EXIF orientation before the metadata is dropped, so photos stay upright.</summary>
    private static SKBitmap Orient(SKBitmap bitmap, SKEncodedOrigin origin)
    {
        if (origin == SKEncodedOrigin.TopLeft)
        {
            return bitmap.Copy();
        }

        var swap = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var result = new SKBitmap(swap ? bitmap.Height : bitmap.Width, swap ? bitmap.Width : bitmap.Height);
        using var canvas = new SKCanvas(result);
        float w = bitmap.Width, h = bitmap.Height;
        switch (origin)
        {
            case SKEncodedOrigin.TopRight: canvas.Scale(-1, 1); canvas.Translate(-w, 0); break;
            case SKEncodedOrigin.BottomRight: canvas.RotateDegrees(180); canvas.Translate(-w, -h); break;
            case SKEncodedOrigin.BottomLeft: canvas.Scale(1, -1); canvas.Translate(0, -h); break;
            case SKEncodedOrigin.LeftTop: canvas.RotateDegrees(90); canvas.Scale(1, -1); break;
            case SKEncodedOrigin.RightTop: canvas.Translate(h, 0); canvas.RotateDegrees(90); break;
            case SKEncodedOrigin.RightBottom: canvas.Translate(h, w); canvas.RotateDegrees(90); canvas.Scale(-1, 1); canvas.Translate(-w, 0); break;
            case SKEncodedOrigin.LeftBottom: canvas.Translate(0, w); canvas.RotateDegrees(-90); break;
        }

        canvas.DrawBitmap(bitmap, 0, 0, SKSamplingOptions.Default, null);
        return result;
    }
}
