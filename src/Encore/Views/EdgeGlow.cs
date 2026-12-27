using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Encore.Views;

/// <summary>
/// Light round the edge of the screen that follows the beat. Made of four thin windows, which are far cheaper to
/// redraw than one see-through window over the whole screen.
/// </summary>
public sealed class EdgeGlow : ISongView
{
    private readonly Strip[] _strips = [new(Side.Top), new(Side.Bottom), new(Side.Left), new(Side.Right)];

    public void SetShown(bool isShown) { foreach (var strip in _strips) strip.SetShown(isShown); }

    public void ShowCover(CoverArt cover) { foreach (var strip in _strips) strip.SetColour(cover.Accent); }

    public void ShowBeat(double[] levels) { foreach (var strip in _strips) strip.Light.Opacity = levels[0]; }

    private enum Side { Top, Bottom, Left, Right }

    private sealed class Strip : OverlayWindow
    {
        private const double Depth = 46;
        private readonly Side _side;

        public Strip(Side side)
        {
            _side = side;
            Title = "Encore glow";
            Content = Light;
            SetColour(Colors.White);
        }

        public Rectangle Light { get; } = new() { Opacity = 0 };

        public void SetColour(Color colour)
        {
            var (from, to) = _side switch
            {
                Side.Top => (new Point(0, 0), new Point(0, 1)),
                Side.Bottom => (new Point(0, 1), new Point(0, 0)),
                Side.Left => (new Point(0, 0), new Point(1, 0)),
                _ => (new Point(1, 0), new Point(0, 0)),
            };
            Light.Fill = new LinearGradientBrush(colour, Color.FromArgb(0, colour.R, colour.G, colour.B), from, to);
        }

        protected override void Place(double screenWidth, double screenHeight, Rect workArea)
        {
            var isFlat = _side is Side.Top or Side.Bottom;
            (Width, Height) = isFlat ? (screenWidth, Depth) : (Depth, screenHeight);
            (Left, Top) = (_side == Side.Right ? screenWidth - Depth : 0, _side == Side.Bottom ? screenHeight - Depth : 0);
        }
    }
}
