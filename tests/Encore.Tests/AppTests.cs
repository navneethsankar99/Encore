using System.IO;
using Encore.Media;
using Encore.Views;

namespace Encore.Tests;

public class BeatLevelTests
{
    [Fact]
    public void Jumps_on_a_beat_and_goes_dark_in_silence()
    {
        var beat = new BeatLevel();
        var steady = Repeat(beat, 0.2);

        Assert.True(beat.Update(0.5) > steady + 0.3);
        Assert.True(Repeat(beat, 0) < 0.01);
    }

    [Fact]
    public void Quiet_songs_move_as_much_as_loud_ones()
    {
        BeatLevel quiet = new(), loud = new();
        Repeat(quiet, 0.01);
        Repeat(loud, 0.5);

        Assert.Equal(loud.Update(0.6), quiet.Update(0.012), precision: 3);
    }

    private static double Repeat(BeatLevel beat, double loudness)
    {
        for (var i = 0; i < 299; i++) beat.Update(loudness);
        return beat.Update(loudness);
    }
}

public class CoverArtTests
{
    [Fact]
    public void Accent_follows_the_vivid_colour_not_the_grey()
    {
        var accent = CoverArt.AccentOf([0, 0, 200, 0, 128, 128, 128, 0]);

        Assert.Equal(255, accent.R);
        Assert.True(accent.G < 90);
    }
}

public class SettingsTests : IDisposable
{
    private readonly string _path = Path.GetTempFileName();

    public void Dispose() => File.Delete(_path);

    [Fact]
    public void Survive_a_restart()
    {
        new Settings { Island = false, Look = Look.Waves }.Save(_path);

        var loaded = Settings.Load(_path);

        Assert.False(loaded.Island);
        Assert.Equal(Look.Waves, loaded.Look);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{"Look":"NoSuchLook"}""")]
    [InlineData("""{"Look":99}""")]
    public void Fall_back_to_the_defaults_when_damaged(string content)
    {
        File.WriteAllText(_path, content);

        var loaded = Settings.Load(_path);

        Assert.True(loaded.Island);
        Assert.Equal(Look.Turntable, loaded.Look);
    }
}
