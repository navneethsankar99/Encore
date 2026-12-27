namespace Encore.Media;

/// <summary>Turns loudness into a 0 to 1 level that jumps on a beat and then fades.</summary>
public sealed class BeatLevel
{
    private const double Silence = 0.0005;
    private double _average, _level;

    /// <summary>Call about 30 times a second.</summary>
    public double Update(double loudness)
    {
        _average = _average * 0.97 + loudness * 0.03;
        // Measured against the recent average, so quiet songs move as much as loud ones.
        var target = loudness > Silence ? 0.1 + 0.9 * Math.Clamp(loudness / _average - 0.6, 0, 1) : 0;
        _level = target > _level ? target : _level * 0.8 + target * 0.2;
        return _level;
    }
}
