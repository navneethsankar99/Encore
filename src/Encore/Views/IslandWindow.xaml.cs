using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Encore.Views;

/// <summary>The small player at the top of the screen. It opens up under the mouse, and a click opens the lyrics screen.</summary>
public partial class IslandWindow : OverlayWindow, ISongView
{
    private const double OpenHeight = 80;

    public event Action? OpenRequested;

    public IslandWindow()
    {
        InitializeComponent();
        IsClickable = true;
        Shell.MouseEnter += (_, _) => SetOpen(true);
        Shell.MouseLeave += (_, _) => SetOpen(false);
        Shell.MouseLeftButtonUp += (_, _) => OpenRequested?.Invoke();
    }

    public MediaButtons Controls => Buttons;

    protected override void Place(double screenWidth, double screenHeight, Rect workArea)
    {
        (Width, Height) = (380, 150);
        (Left, Top) = ((screenWidth - Width) / 2, 0);
    }

    public void ShowSong(string title, string artist) => (Song.Text, Artist.Text) = (title, artist);

    public void ShowCover(CoverArt cover)
    {
        Cover.ImageSource = cover.Small;
        var brush = new SolidColorBrush(cover.Accent);
        Progress.Fill = brush;
        foreach (Rectangle bar in Bars.Children) bar.Fill = brush;
    }

    public void ShowPlaying(bool isPlaying) => Buttons.ShowPlaying(isPlaying);

    public void ShowProgress(double fraction) => Progress.Width = More.Width * Math.Clamp(fraction, 0, 1);

    public void ShowBeat(double[] levels)
    {
        for (var i = 0; i < levels.Length; i++) ((Rectangle)Bars.Children[i]).Height = 3 + 11 * levels[i];
    }

    private void SetOpen(bool isOpen)
    {
        More.Ease(HeightProperty, isOpen ? OpenHeight : 0, 0.25);
        More.Ease(OpacityProperty, isOpen ? 1 : 0, 0.25);
    }
}
