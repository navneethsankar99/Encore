using System.IO;

namespace Encore;

/// <summary>Writes unexpected errors to encore.log next to the app.</summary>
public static class Log
{
    private const long MaxBytes = 500_000;
    private static string? _last;

    public static string FilePath { get; } = Path.Combine(AppContext.BaseDirectory, "encore.log");

    public static void Error(Exception error)
    {
        var text = error.ToString();
        if (text == _last) return;      // the main loop can hit the same error many times a second
        _last = text;
        try
        {
            if (File.Exists(FilePath) && new FileInfo(FilePath).Length > MaxBytes) File.Delete(FilePath);
            File.AppendAllText(FilePath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {text}{Environment.NewLine}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }     // logging must never cause a failure
    }
}
