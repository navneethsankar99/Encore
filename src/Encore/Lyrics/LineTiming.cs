using System.Text.RegularExpressions;

namespace Encore.Lyrics;

/// <summary>At <see cref="Time"/>, this <see cref="Fraction"/> (0 to 1) of the line has been sung.</summary>
public sealed record SweepPoint(double Time, double Fraction);

/// <summary>Works out which line, and how much of it, is being sung at a moment in the song.</summary>
public static class LineTiming
{
    /// <summary>The line being sung, or -1 before the first one.</summary>
    public static int IndexAt(IReadOnlyList<LyricLine> lines, double seconds)
    {
        var index = -1;
        while (index + 1 < lines.Count && lines[index + 1].Time <= seconds) index++;
        return index;
    }

    /// <summary>When a line ends: at the next line, or five seconds on for the last.</summary>
    public static double EndOf(IReadOnlyList<LyricLine> lines, int index) =>
        index + 1 < lines.Count ? lines[index + 1].Time : lines[index].Time + 5;

    /// <summary>How the line fills up. Without word times, the letters are spread evenly.</summary>
    public static IReadOnlyList<SweepPoint> Sweep(LyricLine line, double end)
    {
        if (line.Words.Count == 0)
        {
            var estimate = Math.Min(line.Time + (end - line.Time) * 0.9, line.Time + 1 + line.Text.Length * 0.09);
            return [new(line.Time, 0), new(Math.Max(line.Time + 0.1, estimate), 1)];
        }
        var total = Math.Max(1, line.Words.Sum(w => w.Text.Length));
        var done = 0;
        var points = new List<SweepPoint>();
        foreach (var word in line.Words)
        {
            points.Add(new(word.Time, (double)done / total));
            done += word.Text.Length;
        }
        points.Add(new(Math.Max(line.Words[^1].Time, Math.Min(end, line.Words[^1].Time + 1)), 1));
        return points;
    }

    /// <summary>When each word starts, estimated from the letters when the line has no word times.</summary>
    public static IReadOnlyList<LyricWord> Words(LyricLine line, double end)
    {
        if (line.Words.Count > 0) return line.Words;
        var length = Sweep(line, end)[1].Time - line.Time;
        return [.. from Match m in Regex.Matches(line.Text, @"\S+\s*")
                   select new LyricWord(line.Time + length * m.Index / line.Text.Length, m.Value)];
    }
}
