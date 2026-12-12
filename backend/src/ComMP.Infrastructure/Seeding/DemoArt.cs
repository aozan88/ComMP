using ComMP.Infrastructure.Media;
using SkiaSharp;

namespace ComMP.Infrastructure.Seeding;

/// <summary>
/// Draws the demo images at seed time, so the repository holds no binary assets and every image is
/// fictional and our own work (D-26): abstract shapes, never a photo or a likeness of a real person.
/// </summary>
internal static class DemoArt
{
    public static byte[] Draw(string art, string primary, string accent, int width = 1600, int height = 1200)
    {
        var p = SKColor.Parse(primary);
        var a = SKColor.Parse(accent);
        using var bitmap = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(bitmap))
        {
            using var bg = new SKPaint();
            bg.Shader = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(width, height), [p, Mix(p, a, 0.35f)], SKShaderTileMode.Clamp);
            canvas.DrawRect(0, 0, width, height, bg);
            using var fill = new SKPaint();
            fill.IsAntialias = true;
            fill.Color = a.WithAlpha(230);
            using var soft = new SKPaint();
            soft.IsAntialias = true;
            soft.Color = SKColors.White.WithAlpha(40);
            float cx = width / 2f, cy = height / 2f;
            switch (art)
            {
                case "portrait":
                    canvas.DrawCircle(cx, cy, height * 0.42f, soft);
                    canvas.DrawCircle(cx, cy - (height * 0.1f), height * 0.14f, fill);
                    canvas.DrawRoundRect(SKRect.Create(cx - (height * 0.24f), cy + (height * 0.08f), height * 0.48f, height * 0.36f), height * 0.2f, height * 0.2f, fill);
                    break;
                case "event":
                    for (var i = 5; i >= 1; i--)
                    {
                        canvas.DrawCircle(cx, cy, height * 0.09f * i, i % 2 == 0 ? soft : fill);
                    }

                    break;
                default:
                    using (var stroke = new SKPaint())
                    {
                        stroke.IsAntialias = true;
                        stroke.Style = SKPaintStyle.Stroke;
                        stroke.StrokeWidth = height * 0.025f;
                        stroke.Color = a.WithAlpha(220);
                        for (var i = 0; i < 4; i++)
                        {
                            using var builder = new SKPathBuilder();
                            var y = (height * 0.3f) + (i * height * 0.13f);
                            builder.MoveTo(0, y);
                            builder.CubicTo(width * 0.3f, y - (height * 0.12f), width * 0.6f, y + (height * 0.12f), width, y);
                            using var path = builder.Detach();
                            canvas.DrawPath(path, stroke);
                        }
                    }

                    break;
            }
        }

        return SkiaImageProcessor.Encode(bitmap);
    }

    private static SKColor Mix(SKColor x, SKColor y, float t) => new(
        (byte)(x.Red + ((y.Red - x.Red) * t)), (byte)(x.Green + ((y.Green - x.Green) * t)), (byte)(x.Blue + ((y.Blue - x.Blue) * t)));
}
