using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;

namespace Encore.Views;

/// <summary>An album cover in the forms the windows need, and the colour they take from it.</summary>
public sealed record CoverArt(ImageSource Full, ImageSource Small, ImageSource Backdrop, Color Accent)
{
    public static CoverArt Load(byte[] bytes)
    {
        var small = Decode(bytes, 400);
        var tiny = new FormatConvertedBitmap(Decode(bytes, 24), PixelFormats.Bgr32, null, 0);
        var pixels = new byte[tiny.PixelWidth * tiny.PixelHeight * 4];
        tiny.CopyPixels(pixels, tiny.PixelWidth * 4, 0);
        return new CoverArt(Decode(bytes, 0), small, Blur(small), AccentOf(pixels));
    }

    /// <summary>The most vivid colour, brightened so it reads on black.</summary>
    /// <param name="pixels">Four bytes each: blue, green, red, unused.</param>
    public static Color AccentOf(ReadOnlySpan<byte> pixels)
    {
        double red = 0, green = 0, blue = 0;
        for (var i = 0; i + 3 < pixels.Length; i += 4)
        {
            double b = pixels[i], g = pixels[i + 1], r = pixels[i + 2];
            var weight = Math.Pow(Math.Max(r, Math.Max(g, b)) - Math.Min(r, Math.Min(g, b)), 2) + 1;
            red += r * weight;
            green += g * weight;
            blue += b * weight;
        }
        var top = Math.Max(1, Math.Max(red, Math.Max(green, blue)));
        byte Brighten(double c) => (byte)(70 + 185 * c / top);
        return Color.FromRgb(Brighten(red), Brighten(green), Brighten(blue));
    }

    /// <param name="width">Pixels wide, or 0 for the original size.</param>
    private static BitmapImage Decode(byte[] bytes, int width)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.DecodePixelWidth = width;
        image.StreamSource = new MemoryStream(bytes);
        image.EndInit();
        image.Freeze();
        return image;
    }

    /// <summary>Blurs once into a small picture. Blurring live at full size would keep the graphics card busy.</summary>
    private static ImageSource Blur(ImageSource source)
    {
        const int size = 400, edge = 40;
        var picture = new Image { Source = source, Stretch = Stretch.Fill, Effect = new BlurEffect { Radius = 45 } };
        picture.Measure(new Size(size, size));
        picture.Arrange(new Rect(0, 0, size, size));
        var target = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        target.Render(picture);
        var cropped = new CroppedBitmap(target, new Int32Rect(edge, edge, size - 2 * edge, size - 2 * edge));     // the blur fades at the edges
        cropped.Freeze();
        return cropped;
    }
}
