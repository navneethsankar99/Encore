using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace Encore.Views;

/// <summary>A see-through window that floats above the others, stays out of Alt+Tab and never takes focus.</summary>
public abstract class OverlayWindow : Window
{
    private const int ExtendedStyle = -20, Transparent = 0x20, ToolWindow = 0x80, NoActivate = 0x08000000;

    /// <summary>Whether the mouse can use the window. Otherwise clicks go to whatever is behind it.</summary>
    protected bool IsClickable { get; init; }

    protected OverlayWindow()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        ResizeMode = ResizeMode.NoResize;
        SystemParameters.StaticPropertyChanged += OnScreenChanged;
    }

    /// <summary>Sets the position and size. Called again when the screen or taskbar changes.</summary>
    protected abstract void Place(double screenWidth, double screenHeight, Rect workArea);

    public void SetShown(bool isShown)
    {
        if (isShown == IsVisible) return;
        if (isShown) { Place(); Show(); } else Hide();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var handle = new WindowInteropHelper(this).Handle;
        _ = SetWindowLong(handle, ExtendedStyle, GetWindowLong(handle, ExtendedStyle) | ToolWindow | NoActivate | (IsClickable ? 0 : Transparent));
    }

    protected override void OnClosed(EventArgs e)
    {
        SystemParameters.StaticPropertyChanged -= OnScreenChanged;
        base.OnClosed(e);
    }

    private void OnScreenChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SystemParameters.WorkArea) or nameof(SystemParameters.PrimaryScreenWidth) or nameof(SystemParameters.PrimaryScreenHeight)) Place();
    }

    private void Place() => Place(SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight, SystemParameters.WorkArea);

    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr window, int index);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr window, int index, int value);
}
