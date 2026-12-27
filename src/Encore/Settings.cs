using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Encore;

/// <summary>How the expanded lyrics screen looks. The first three show scrolling lyrics beside the artwork.</summary>
public enum Look { Turntable, Sleeve, Aura, Stars, Lens, Terminal, BigCover, Waves }

/// <summary>The user's choices, kept in settings.json next to the app.</summary>
public sealed class Settings
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };

    public bool Island { get; set; } = true;
    public bool LyricsBar { get; set; }
    public bool CornerRecord { get; set; }
    public bool EdgeGlow { get; set; }
    public Look Look { get; set; }

    public static string DefaultPath { get; } = Path.Combine(AppContext.BaseDirectory, "settings.json");

    /// <summary>Loads the file, or starts from the defaults when it is missing or damaged.</summary>
    public static Settings Load(string? path = null)
    {
        path ??= DefaultPath;
        try
        {
            var settings = File.Exists(path) ? JsonSerializer.Deserialize<Settings>(File.ReadAllText(path), Json) : null;
            if (settings is not null && Enum.IsDefined(settings.Look)) return settings;
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { Log.Error(e); }
        return new Settings();
    }

    public void Save(string? path = null)
    {
        try { File.WriteAllText(path ?? DefaultPath, JsonSerializer.Serialize(this, Json)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Error(e); }
    }
}
