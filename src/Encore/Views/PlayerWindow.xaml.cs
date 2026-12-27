using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Encore.Views;

/// <summary>The full-screen lyrics screen, in one of eight looks.</summary>
public partial class PlayerWindow : Window, ISongView
{
    private readonly Settings _settings;
    private Color _accent = Colors.White;

    public PlayerWindow(Settings settings)
    {
        InitializeComponent();
        _settings = settings;
        List.Resized += () => RedrawNeeded?.Invoke();
        Stage.SizeChanged += (_, _) => RedrawNeeded?.Invoke();
        Drift.Loop(ScaleTransform.ScaleXProperty, 1.1, 1.35, 30, backAndForth: true);
        Drift.Loop(ScaleTransform.ScaleYProperty, 1.1, 1.35, 30, backAndForth: true);
        ApplyLook();
    }

    /// <summary>Raised when the lyrics have to be drawn again: on opening, resizing or changing look.</summary>
    public event Action? RedrawNeeded;

    public MediaButtons Controls => Buttons;

    private bool IsList => _settings.Look is Look.Turntable or Look.Sleeve or Look.Aura;

    public void Open()
    {
        WindowState = WindowState.Maximized;
        Show();
        Activate();
        ApplyLook();
    }

    public void Toggle() { if (IsVisible) Hide(); else Open(); }

    public void StepLook(int by)
    {
        var count = Enum.GetValues<Look>().Length;
        _settings.Look = (Look)(((int)_settings.Look + by + count) % count);
        _settings.Save();
        ApplyLook();
    }

    public void ShowSong(string title, string artist) => (Song.Text, Artist.Text) = (title, artist);

    public void ShowCover(CoverArt cover)
    {
        _accent = cover.Accent;
        Backdrop.Source = cover.Backdrop;
        BigCover.Source = cover.Full;
        SleeveCover.ImageSource = AuraCover.ImageSource = cover.Small;
        Table.ShowCover(cover);
        SleeveRecord.ShowCover(cover);
        Sea.SetColour(_accent);
        Progress.Fill = new SolidColorBrush(_accent);
        Halo.Fill = new RadialGradientBrush([new(_accent, 0.45), new(Color.FromArgb(0, _accent.R, _accent.G, _accent.B), 1)]);
    }

    public void ShowPlaying(bool isPlaying)
    {
        Buttons.ShowPlaying(isPlaying);
        Table.ShowPlaying(isPlaying);
        SleeveRecord.ShowPlaying(isPlaying);
        SleeveSlide.Ease(TranslateTransform.XProperty, isPlaying ? 150 : 10, 0.9);
    }

    public void ShowProgress(double fraction) => Progress.Width = ProgressTrack.Width * Math.Clamp(fraction, 0, 1);

    public void ShowBeat(double[] levels)
    {
        if (!IsVisible) return;
        Halo.Opacity = 0.35 + 0.6 * levels[0];
        HaloSize.ScaleX = HaloSize.ScaleY = 0.9 + 0.1 * levels[0];
        Sea.SetLevel(levels[0]);
    }

    public void ShowMessage(string message)
    {
        if (!IsVisible) return;
        if (IsList) List.ShowMessage(message); else Stage.ShowMessage(message, _settings.Look);
    }

    public void ShowLine(LyricMoment moment)
    {
        if (!IsVisible) return;
        if (IsList) List.ShowLine(moment, _accent); else Stage.ShowLine(moment, _settings.Look, _accent);
    }

    /// <summary>Closing the window, for example with Alt+F4, only leaves the lyrics screen.</summary>
    protected override void OnClosing(CancelEventArgs e)
    {
        if (!Application.Current.Dispatcher.HasShutdownStarted) { e.Cancel = true; Hide(); }
        base.OnClosing(e);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        e.Handled = true;
        switch (e.Key)
        {
            case Key.Escape: Hide(); break;
            case Key.Space: Buttons.Press(MediaControl.Play); break;
            case Key.Left: Buttons.Press(MediaControl.Previous); break;
            case Key.Right: Buttons.Press(MediaControl.Next); break;
            case Key.Down: StepLook(1); break;
            case Key.Up: StepLook(-1); break;
            default: e.Handled = false; break;
        }
    }

    private void ApplyLook()
    {
        var look = _settings.Look;
        Show(Table, look == Look.Turntable);
        Show(Sleeve, look == Look.Sleeve);
        Show(Aura, look == Look.Aura);
        Show(Art, IsList);
        Show(List, IsList);
        Show(Stage, !IsList);
        Show(BigCover, look == Look.BigCover);
        Show(Sea, look == Look.Waves);
        Show(Sky, look is not (Look.Terminal or Look.BigCover));
        Shade.Opacity = look == Look.Terminal ? 0.96 : 0.63;
        // Beside the lyrics, or centred below them.
        Side.VerticalAlignment = IsList ? VerticalAlignment.Center : VerticalAlignment.Bottom;
        Grid.SetColumnSpan(Side, IsList ? 1 : 3);

        LookName.Text = look == Look.BigCover ? "Big cover" : look.ToString();
        LookName.Ease(OpacityProperty, 0, 2.5, from: 1);
        RedrawNeeded?.Invoke();

        static void Show(UIElement element, bool isShown) => element.Visibility = isShown ? Visibility.Visible : Visibility.Collapsed;
    }
}
