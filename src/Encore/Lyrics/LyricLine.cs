namespace Encore.Lyrics;

/// <summary>A word and the second at which it is sung.</summary>
public sealed record LyricWord(double Time, string Text);

/// <summary>A line of lyrics. <see cref="Words"/> is empty when only the line itself is timed.</summary>
public sealed record LyricLine(double Time, string Text, IReadOnlyList<LyricWord> Words)
{
    public LyricLine(double time, string text) : this(time, text, []) { }
}
