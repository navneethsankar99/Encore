using System.Windows;
using Forms = System.Windows.Forms;

namespace Encore;

/// <summary>The icon near the clock and its menu.</summary>
public sealed class TrayIcon : IDisposable
{
    private readonly Forms.NotifyIcon _icon;

    /// <param name="adjustTiming">Receives seconds to move the lyrics earlier, or null to reset.</param>
    public TrayIcon(Settings settings, Action openPlayer, Action<double?> adjustTiming)
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open lyrics screen", null, (_, _) => openPlayer());
        menu.Items.Add(new Forms.ToolStripSeparator());
        AddChoice("Island", settings.Island, on => settings.Island = on);
        AddChoice("Lyrics bar", settings.LyricsBar, on => settings.LyricsBar = on);
        AddChoice("Corner turntable", settings.CornerRecord, on => settings.CornerRecord = on);
        AddChoice("Edge glow", settings.EdgeGlow, on => settings.EdgeGlow = on);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Lyrics are late: move 0.5 s earlier", null, (_, _) => adjustTiming(0.5));
        menu.Items.Add("Lyrics are early: move 0.5 s later", null, (_, _) => adjustTiming(-0.5));
        menu.Items.Add("Reset timing", null, (_, _) => adjustTiming(null));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => Application.Current.Shutdown());

        using var image = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/Encore.ico")).Stream;
        _icon = new Forms.NotifyIcon
        {
            Icon = new System.Drawing.Icon(image, Forms.SystemInformation.SmallIconSize),
            Text = "Encore (right-click for options)",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _icon.DoubleClick += (_, _) => openPlayer();

        void AddChoice(string text, bool isOn, Action<bool> set)
        {
            var item = new Forms.ToolStripMenuItem(text) { Checked = isOn, CheckOnClick = true };
            item.Click += (_, _) => { set(item.Checked); settings.Save(); };
            menu.Items.Add(item);
        }
    }

    public void Dispose() => _icon.Dispose();
}
