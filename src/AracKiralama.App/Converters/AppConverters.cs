using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace AracKiralama.App.Converters;

public class ImagePathConverter : IValueConverter
{
    private static readonly Dictionary<string, Bitmap?> Cache = new(StringComparer.OrdinalIgnoreCase);

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string path || string.IsNullOrWhiteSpace(path))
            return LoadFallback();

        try
        {
            if (path.StartsWith("avares://", StringComparison.OrdinalIgnoreCase))
            {
                if (Cache.TryGetValue(path, out var cached))
                    return cached;

                var uri = new Uri(path);
                if (AssetLoader.Exists(uri))
                {
                    using var stream = AssetLoader.Open(uri);
                    var bmp = new Bitmap(stream);
                    Cache[path] = bmp;
                    return bmp;
                }
            }
            else if (File.Exists(path))
            {
                return new Bitmap(path);
            }
        }
        catch
        {
            return LoadFallback();
        }

        return LoadFallback();
    }

    private static Bitmap? LoadFallback()
    {
        const string fallback = "avares://AracKiralama.App/Assets/Cars/sedan.png";
        if (Cache.TryGetValue(fallback, out var cached))
            return cached;

        try
        {
            var uri = new Uri(fallback);
            if (!AssetLoader.Exists(uri)) return null;
            using var stream = AssetLoader.Open(uri);
            var bmp = new Bitmap(stream);
            Cache[fallback] = bmp;
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public class HexColorToBrushConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string hex && Color.TryParse(hex, out var color))
            return new SolidColorBrush(color);

        return new SolidColorBrush(Colors.SlateGray);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public class BoolToStepBrushConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var done = value is bool b && b;
        return done
            ? new SolidColorBrush(Color.Parse("#2563EB"))
            : new SolidColorBrush(Color.Parse("#CBD5E1"));
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
