using System.Windows;
using System.Windows.Media;

namespace Encore.Views;

/// <summary>The current and next line, floating near the bottom of the screen.</summary>
public partial class LyricsBarWindow : OverlayWindow, ISongView
{
    private Color _accent = Colors.White;

    public LyricsBarWindow() => InitializeComponent();

    protected override void Place(double screenWidth, double screenHeight, Rect workArea)
    {
        (Width, Height) = (1000, 240);
        (Left, Top) = (workArea.Left + (workArea.Width - Width) / 2, workArea.Bottom - Height - 24);
    }

    public void ShowCover(CoverArt cover) => Shine.Color = _accent = cover.Accent;

    public void ShowLine(LyricMoment moment)
    {
        SetText(moment.Text, moment.Index + 1 < moment.Lines.Count ? moment.Lines[moment.Index + 1].Text : "");
        Current.Sweep(moment, _accent);
    }

    public void ShowMessage(string title, string message) => SetText($"{LyricMoment.Note} {title}", message);

    private void SetText(string current, string next)
    {
        if (Current.Text == current && Next.Text == next) return;
        (Current.Text, Next.Text) = (current, next);
        Current.Foreground = Brushes.White;
        Next.Visibility = next.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        Lines.Ease(OpacityProperty, 1, 0.35, from: 0);
        Slide.Ease(TranslateTransform.YProperty, 0, 0.35, from: 20);
    }
}
