using Encore.Lyrics;

namespace Encore.Views;

/// <summary>A window that reacts to the music. Each one implements only what it shows.</summary>
public interface ISongView
{
    void ShowSong(string title, string artist) { }
    void ShowCover(CoverArt cover) { }
    void ShowPlaying(bool isPlaying) { }
    /// <param name="fraction">How far through the song, 0 to 1.</param>
    void ShowProgress(double fraction) { }
    /// <param name="levels">Bass, middle and high, 0 to 1.</param>
    void ShowBeat(double[] levels) { }
}

/// <summary>Where the song is in its lyrics. <see cref="Index"/> is -1 before the first line.</summary>
public sealed record LyricMoment(IReadOnlyList<LyricLine> Lines, int Index, double Position, bool IsPlaying, string Title)
{
    public const string Note = "\u266A";

    /// <summary>The line being sung, or null when there is nothing to sing right now.</summary>
    public LyricLine? Line => Index >= 0 && Lines[Index].Text.Length > 0 ? Lines[Index] : null;

    /// <summary>What to show for the current line, including in the gaps between lines.</summary>
    public string Text => Line?.Text ?? (Index < 0 ? $"{Note} {Title}" : Note);

    public double End => LineTiming.EndOf(Lines, Index);
}
