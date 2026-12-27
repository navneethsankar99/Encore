using System.Windows;

namespace Encore.Views;

/// <summary>A turntable in the bottom right corner of the screen.</summary>
public sealed class RecordWindow : OverlayWindow, ISongView
{
    private readonly Turntable _table = new();

    public RecordWindow()
    {
        Title = "Encore turntable";
        Content = _table;
    }

    protected override void Place(double screenWidth, double screenHeight, Rect workArea)
    {
        (Width, Height) = (200, 190);
        (Left, Top) = (workArea.Right - Width - 14, workArea.Bottom - Height - 14);
    }

    public void ShowCover(CoverArt cover) => _table.ShowCover(cover);

    public void ShowPlaying(bool isPlaying) => _table.ShowPlaying(isPlaying);
}
