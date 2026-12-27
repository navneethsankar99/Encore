using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Encore.Lyrics;

namespace Encore.Views;

/// <summary>Shared animation helpers. All of them respect Windows' "Animation effects" setting.</summary>
public static class Motion
{
    public static bool IsOn => SystemParameters.ClientAreaAnimation;

    /// <summary>Eases a property to a value, starting from its current value unless <paramref name="from"/> is given.</summary>
    public static void Ease(this IAnimatable target, DependencyProperty property, double to, double seconds, double? from = null, double delay = 0) =>
        target.BeginAnimation(property, new DoubleAnimation
        {
            From = from,
            To = to,
            Duration = TimeSpan.FromSeconds(IsOn ? seconds : 0),
            BeginTime = TimeSpan.FromSeconds(Math.Max(0, delay)),
            EasingFunction = new CubicEase(),
        });

    /// <summary>Moves a property back and forth, or round and round, for ever.</summary>
    public static void Loop(this IAnimatable target, DependencyProperty property, double from, double to, double seconds, bool backAndForth)
    {
        if (!IsOn) return;
        target.BeginAnimation(property, new DoubleAnimation(from, to, TimeSpan.FromSeconds(seconds))
        {
            AutoReverse = backAndForth,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = backAndForth ? new SineEase { EasingMode = EasingMode.EaseInOut } : null,
        });
    }

    /// <summary>Runs an effect when its word is sung. While paused, words still to come stay as they are.</summary>
    public static void AtWord(this IAnimatable target, DependencyProperty property, double to, double seconds, double delay, bool isPlaying)
    {
        if (delay > 0 && !isPlaying) return;
        target.Ease(property, to, delay < -seconds ? 0 : seconds, delay: delay);
    }

    /// <summary>Fills a line with colour from left to right as it is sung.</summary>
    public static void Sweep(this TextBlock text, LyricMoment moment, Color colour)
    {
        if (moment.Line is not { } line) return;
        var points = LineTiming.Sweep(line, moment.End);
        var start = 0.0;
        var frames = new DoubleAnimationUsingKeyFrames();
        var previous = points[0];
        foreach (var point in points)
        {
            if (point.Time <= moment.Position) start = point.Fraction;
            else
            {
                if (previous.Time < moment.Position)
                    start = previous.Fraction + (point.Fraction - previous.Fraction) * (moment.Position - previous.Time) / (point.Time - previous.Time);
                frames.KeyFrames.Add(new LinearDoubleKeyFrame(point.Fraction, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(point.Time - moment.Position))));
            }
            previous = point;
        }

        var brush = new LinearGradientBrush(colour, Color.FromArgb(0xB0, 255, 255, 255), 0);
        text.Foreground = brush;
        foreach (var stop in brush.GradientStops)
        {
            stop.Offset = start;
            if (moment.IsPlaying && frames.KeyFrames.Count > 0) stop.BeginAnimation(GradientStop.OffsetProperty, frames);
        }
    }
}
