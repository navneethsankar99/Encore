using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Encore.Views;

/// <summary>Seventy small stars that twinkle behind the lyrics.</summary>
public sealed class Starfield : Canvas
{
    public Starfield() => IsHitTestVisible = false;

    protected override void OnRenderSizeChanged(SizeChangedInfo info)
    {
        base.OnRenderSizeChanged(info);
        Children.Clear();
        for (var i = 0; i < 70; i++)
        {
            var size = 1.5 + 2.5 * Random.Shared.NextDouble();
            var star = new Ellipse { Width = size, Height = size, Fill = Brushes.White, Opacity = 0.5 };
            SetLeft(star, Random.Shared.NextDouble() * ActualWidth);
            SetTop(star, Random.Shared.NextDouble() * ActualHeight);
            star.Loop(OpacityProperty, 0.1, 0.8, 1.5 + 3 * Random.Shared.NextDouble(), backAndForth: true);
            Children.Add(star);
        }
    }
}
