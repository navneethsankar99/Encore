using Encore.Lyrics;

namespace Encore.Tests;

public class LineTimingTests
{
    private static readonly LyricLine[] Lines = [new(10, "one"), new(20, "two"), new(30, "three")];

    [Theory]
    [InlineData(0, -1)]
    [InlineData(20, 1)]
    [InlineData(29.9, 1)]
    [InlineData(999, 2)]
    public void Finds_the_line_being_sung(double seconds, int expected) => Assert.Equal(expected, LineTiming.IndexAt(Lines, seconds));

    [Fact]
    public void Sweep_follows_real_word_times()
    {
        var line = new LyricLine(1, "it's on", [new(1, "it's "), new(2, "on")]);

        var points = LineTiming.Sweep(line, end: 3);

        Assert.Equal([1, 2, 3], points.Select(p => p.Time));
        Assert.Equal([0, 5 / 7.0, 1], points.Select(p => p.Fraction));
    }

    [Fact]
    public void Sweep_without_word_times_finishes_before_the_next_line()
    {
        var points = LineTiming.Sweep(new LyricLine(3, "plain"), end: 5);

        Assert.Equal(new SweepPoint(3, 0), points[0]);
        Assert.InRange(points[1].Time, 3.1, 5);
    }

    [Fact]
    public void Words_are_estimated_from_their_letters()
    {
        var words = LineTiming.Words(new LyricLine(10, "ab cd"), end: 11);

        Assert.Equal(["ab ", "cd"], words.Select(w => w.Text));
        Assert.Equal(10, words[0].Time);
        Assert.Equal(10.54, words[1].Time, precision: 3);
    }

    [Fact]
    public void The_last_line_gets_five_seconds() => Assert.Equal(35, LineTiming.EndOf(Lines, 2));
}
