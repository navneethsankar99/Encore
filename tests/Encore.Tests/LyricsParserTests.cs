using Encore.Lyrics;

namespace Encore.Tests;

public class LyricsParserTests
{
    [Fact]
    public void Lrc_sorts_lines_and_repeats_those_with_several_timestamps()
    {
        var lines = LyricsParser.FromLrc("[ar:X]\n[00:10.50]one\r\n[01:02.00][00:20.00]two\n[00:30.00]");

        Assert.Equal([10.5, 20, 30, 62], lines.Select(l => l.Time));
        Assert.Equal(["one", "two", "", "two"], lines.Select(l => l.Text));
    }

    [Fact]
    public void Lyrics_file_reads_word_times_and_quoted_text()
    {
        var lines = LyricsParser.FromLyricsFile("""
            version: '1.0'
            metadata:
              title: T
            lines:
            - text: it's on
              start_ms: 1000
              end_ms: 3000
              words:
              - text: 'it''s '
                start_ms: 1000
              - text: on
                start_ms: 2000
            - text: plain
              start_ms: 3000
            """);

        Assert.Equal(["it's on", "plain"], lines.Select(l => l.Text));
        Assert.Equal([new LyricWord(1, "it's "), new LyricWord(2, "on")], lines[0].Words);
        Assert.Empty(lines[1].Words);
    }
}
