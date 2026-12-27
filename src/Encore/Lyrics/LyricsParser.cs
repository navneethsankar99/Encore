using System.Globalization;
using System.Text.RegularExpressions;

namespace Encore.Lyrics;

/// <summary>Reads the two timed formats LRCLIB returns.</summary>
public static partial class LyricsParser
{
    [GeneratedRegex(@"\[(\d+):(\d+(?:\.\d+)?)\]")]
    private static partial Regex Timestamp();

    [GeneratedRegex(@"^\s*- text:\s?(.*)$")]
    private static partial Regex TextRow();

    [GeneratedRegex(@"^\s+start_ms:\s*(\d+)")]
    private static partial Regex StartRow();

    /// <summary>LRC: "[mm:ss.xx] text". A row carries several timestamps when a line repeats.</summary>
    public static IReadOnlyList<LyricLine> FromLrc(string lrc) =>
        [.. from row in lrc.Split('\n')
            let text = Timestamp().Replace(row, "").Trim()
            from Match m in Timestamp().Matches(row)
            let time = 60 * Number(m.Groups[1].Value) + Number(m.Groups[2].Value)
            orderby time
            select new LyricLine(time, text)];

    /// <summary>LRCLIB's "lyricsfile" (a small, fixed YAML layout), which can time every word.</summary>
    public static IReadOnlyList<LyricLine> FromLyricsFile(string yaml)
    {
        var lines = new List<(double Time, string Text, List<LyricWord> Words)>();
        string? pending = null;
        var isWord = false;
        foreach (var row in yaml.Split('\n').Select(r => r.TrimEnd('\r')))
        {
            if (TextRow().Match(row) is { Success: true } text)
            {
                pending = Unquote(text.Groups[1].Value);
                isWord = row[0] != '-';
            }
            else if (pending is not null && StartRow().Match(row) is { Success: true } start)
            {
                var time = Number(start.Groups[1].Value) / 1000;
                if (!isWord) lines.Add((time, pending, []));
                else if (lines.Count > 0) lines[^1].Words.Add(new LyricWord(time, pending));
                pending = null;
            }
        }
        return [.. lines.OrderBy(l => l.Time).Select(l => new LyricLine(l.Time, l.Text, l.Words))];
    }

    private static string Unquote(string value) => value switch
    {
        ['\'', .. var inner, '\''] => inner.Replace("''", "'"),
        ['"', .. var inner, '"'] => Regex.Replace(inner, @"\\([""\\])", "$1"),
        _ => value,
    };

    private static double Number(string digits) => double.Parse(digits, CultureInfo.InvariantCulture);
}
