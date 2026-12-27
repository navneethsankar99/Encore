using System.Windows;
using System.Windows.Controls;

namespace Encore.Views;

/// <summary>The names match the buttons in MediaButtons.xaml.</summary>
public enum MediaControl { Previous, Play, Next, FullScreen, Look }

public partial class MediaButtons : UserControl
{
    public event Action<MediaControl>? Pressed;

    public MediaButtons() => InitializeComponent();

    /// <summary>Switches to the full-screen set: leave instead of open, plus the look button.</summary>
    public bool IsFullScreen
    {
        set
        {
            FullScreen.Content = value ? "\uE73F" : "\uE740";
            FullScreen.ToolTip = value ? "Leave lyrics screen (Esc)" : "Open lyrics screen";
            Look.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    public void ShowPlaying(bool isPlaying) => Play.Content = isPlaying ? "\uE769" : "\uE768";

    public void Press(MediaControl control) => Pressed?.Invoke(control);

    private void OnClick(object sender, RoutedEventArgs e) => Press(Enum.Parse<MediaControl>(((Button)sender).Name));
}
