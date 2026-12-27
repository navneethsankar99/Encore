using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Encore.Lyrics;

namespace Encore.Views;

/// <summary>All the lines of a song, scrolling so that the one being sung stays in the middle.</summary>
public partial class LyricList : UserControl
{
    private const double Dimmed = 0.35;
    private IReadOnlyList<LyricLine>? _lines;
    private TextBlock? _active;

    public LyricList()
    {
        InitializeComponent();
        View.SizeChanged += (_, _) =>
        {
            Stack.Width = View.ActualWidth;
            Fade.EndPoint = new Point(0, View.ActualHeight);
            Resized?.Invoke();
        };
    }

    public event Action? Resized;

    public void ShowMessage(string message)
    {
        _lines = null;
        Fill([message]);
        Focus(0);
    }

    public void ShowLine(LyricMoment moment, Color accent)
    {
        if (!ReferenceEquals(_lines, moment.Lines))
        {
            _lines = moment.Lines;
            Fill(moment.Lines.Select(l => l.Text.Length > 0 ? l.Text : LyricMoment.Note));
        }
        Focus(moment.Index);
        _active?.Sweep(moment, accent);
    }

    private void Fill(IEnumerable<string> texts)
    {
        _active = null;
        Stack.Children.Clear();
        foreach (var text in texts)
        {
            Stack.Children.Add(new Viewbox
            {
                StretchDirection = StretchDirection.DownOnly,
                HorizontalAlignment = HorizontalAlignment.Left,
                Child = new TextBlock
                {
                    Text = text, FontFamily = new FontFamily("Segoe UI"), FontSize = 36, FontWeight = FontWeights.SemiBold,
                    Foreground = Brushes.White, Margin = new Thickness(0, 9, 0, 9), Opacity = Dimmed,
                },
            });
        }
    }

    /// <param name="index">-1 scrolls to the first line without lighting it up.</param>
    private void Focus(int index)
    {
        var box = (Viewbox)Stack.Children[Math.Max(0, index)];
        var next = index < 0 ? null : (TextBlock)box.Child;
        if (_active != next)
        {
            if (_active is not null)
            {
                _active.Foreground = Brushes.White;
                _active.Ease(OpacityProperty, Dimmed, 0.3);
            }
            next?.Ease(OpacityProperty, 1, 0.3);
            _active = next;
        }
        UpdateLayout();
        var middle = box.TranslatePoint(new Point(0, box.ActualHeight / 2), Stack).Y;
        Scroll.Ease(TranslateTransform.YProperty, View.ActualHeight / 2 - middle, 0.5);
    }
}
