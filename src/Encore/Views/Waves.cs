using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Encore.Views;

/// <summary>Three rolling waves that rise with the beat.</summary>
public sealed class Waves : Canvas
{
    private readonly List<ScaleTransform> _swells = [];
    private Brush _brush = Brushes.White;

    public Waves()
    {
        IsHitTestVisible = false;
        ClipToBounds = true;
    }

    public void SetColour(Color colour)
    {
        _brush = new SolidColorBrush(colour);
        foreach (Path wave in Children) wave.Fill = _brush;
    }

    public void SetLevel(double level)
    {
        foreach (var swell in _swells) swell.ScaleY = 0.5 + 0.5 * level;
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo info)
    {
        base.OnRenderSizeChanged(info);
        Children.Clear();
        _swells.Clear();
        for (var i = 0; i < 3; i++) AddWave(i);
    }

    /// <summary>Each wave is one wavelength wider than the screen and slides by exactly that, so the loop has no seam.</summary>
    private void AddWave(int i)
    {
        double length = ActualWidth / (1.5 + i * 0.5), crest = ActualHeight * 0.18, bottom = ActualHeight * 0.7;
        var steps = (int)Math.Ceiling((ActualWidth + length) / length * 24);
        var surface = Enumerable.Range(0, steps + 1).Select(s => new Point(s * length / 24, crest * (1 - Math.Sin(2 * Math.PI * s / 24)) / 2));
        var figure = new PathFigure(new Point(0, bottom), [new PolyLineSegment([.. surface, new Point(steps * length / 24, bottom)], false)], closed: true);

        var swell = new ScaleTransform(1, 0.5, 0, bottom);
        var slide = new TranslateTransform();
        slide.Loop(TranslateTransform.XProperty, 0, -length, 14 - 3 * i, backAndForth: false);
        var wave = new Path
        {
            Data = new PathGeometry([figure]),
            Fill = _brush,
            Opacity = 0.14 + 0.05 * i,
            RenderTransform = new TransformGroup { Children = { swell, slide } },
        };
        SetTop(wave, ActualHeight * (0.32 + 0.08 * i));
        _swells.Add(swell);
        Children.Add(wave);
    }
}
