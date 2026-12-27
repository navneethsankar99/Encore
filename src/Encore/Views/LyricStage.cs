using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Encore.Lyrics;

namespace Encore.Views;

/// <summary>The looks that show one line at a time: Stars, Lens, Terminal, and a plain line for Big cover and Waves.</summary>
public sealed class LyricStage : Grid
{
    public void ShowMessage(string message, Look look) => ShowPlain(message, look);

    public void ShowLine(LyricMoment moment, Look look, Color accent)
    {
        if (moment.Line is not { } line || look is Look.BigCover or Look.Waves)
        {
            ShowPlain(moment.Text, look).Sweep(moment, accent);
            return;
        }
        var words = LineTiming.Words(line, moment.End);
        Children.Clear();
        Children.Add(look switch
        {
            Look.Stars => Stars(words, moment, accent),
            Look.Terminal => Terminal(words, moment, accent),
            _ => Lens(words, moment),
        });
    }

    private TextBlock ShowPlain(string text, Look look)
    {
        var block = Words(text, 54);
        var box = new Viewbox
        {
            StretchDirection = StretchDirection.DownOnly,
            Child = block,
            VerticalAlignment = look == Look.BigCover ? VerticalAlignment.Bottom : VerticalAlignment.Center,
        };
        Children.Clear();
        Children.Add(box);
        box.Ease(OpacityProperty, 1, 0.4, from: 0);
        return block;
    }

    /// <summary>Blurred words come into focus as they are sung.</summary>
    private static WrapPanel Lens(IReadOnlyList<LyricWord> words, LyricMoment moment)
    {
        var panel = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        foreach (var word in words)
        {
            var blur = new BlurEffect { Radius = 18 };
            var block = Words(word.Text.Trim(), 68);
            (block.Margin, block.Opacity, block.Effect) = (new Thickness(14, 4, 14, 4), 0.25, blur);
            block.AtWord(OpacityProperty, 1, 0.35, word.Time - moment.Position, moment.IsPlaying);
            blur.AtWord(BlurEffect.RadiusProperty, 0, 0.35, word.Time - moment.Position, moment.IsPlaying);
            panel.Children.Add(block);
        }
        return panel;
    }

    /// <summary>One star per word, joined up as the line is sung.</summary>
    private Canvas Stars(IReadOnlyList<LyricWord> words, LyricMoment moment, Color accent)
    {
        var canvas = new Canvas();
        var colour = new SolidColorBrush(accent);
        var random = new Random(moment.Index);      // the same line always gives the same constellation
        var step = ActualWidth / words.Count;
        Point? last = null;
        for (var i = 0; i < words.Count; i++)
        {
            var delay = words[i].Time - moment.Position;
            // Neighbours sit in different halves so long words cannot collide.
            var isLow = i % 2 == 1;
            var at = new Point((i + 0.5) * step, ActualHeight * ((isLow ? 0.58 : 0.15) + 0.22 * random.NextDouble()));
            if (last is { } from)
            {
                var join = new Line { X1 = from.X, Y1 = from.Y, X2 = at.X, Y2 = at.Y, Stroke = colour, StrokeThickness = 1.5, Opacity = 0 };
                join.AtWord(OpacityProperty, 0.6, 0.4, delay, moment.IsPlaying);
                canvas.Children.Add(join);
            }
            var star = new Ellipse { Width = 14, Height = 14, Fill = colour, Opacity = 0.35 };
            star.AtWord(OpacityProperty, 1, 0.3, delay, moment.IsPlaying);
            Put(star, at.X - 7, at.Y - 7);

            var block = Words(words[i].Text.Trim(), 38);
            block.Opacity = 0.3;
            block.AtWord(OpacityProperty, 1, 0.3, delay, moment.IsPlaying);
            block.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var width = block.DesiredSize.Width;
            Put(block, Math.Max(0, Math.Min(ActualWidth - width, at.X - width / 2)), isLow ? at.Y + 12 : at.Y - 62);
            last = at;
        }
        return canvas;

        void Put(UIElement element, double left, double top)
        {
            Canvas.SetLeft(element, left);
            Canvas.SetTop(element, top);
            canvas.Children.Add(element);
        }
    }

    /// <summary>The line is typed letter by letter, under the ones before it.</summary>
    private static StackPanel Terminal(IReadOnlyList<LyricWord> words, LyricMoment moment, Color accent)
    {
        const string prompt = "> ", cursor = "\u2588";
        const double secondsPerLetter = 0.05;
        var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom };
        var colour = new SolidColorBrush(accent);
        for (var i = Math.Max(0, moment.Index - 8); i < moment.Index; i++) Add(prompt + moment.Lines[i].Text, 0.5);
        var typing = Add(prompt + cursor, 1);

        var typed = prompt;
        var frames = new StringAnimationUsingKeyFrames();
        for (var i = 0; i < words.Count; i++)
        {
            var until = i + 1 < words.Count ? words[i + 1].Time : moment.End;
            var pace = Math.Min(secondsPerLetter, Math.Max(0, until - words[i].Time) / Math.Max(1, words[i].Text.Length));
            for (var c = 0; c < words[i].Text.Length; c++)
            {
                typed += words[i].Text[c];
                var delay = words[i].Time + c * pace - moment.Position;
                if (delay <= 0) typing.Text = typed + cursor;
                else if (moment.IsPlaying) frames.KeyFrames.Add(new DiscreteStringKeyFrame(typed + cursor, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(delay))));
            }
        }
        if (frames.KeyFrames.Count > 0) typing.BeginAnimation(TextBlock.TextProperty, frames);
        return panel;

        TextBlock Add(string text, double opacity)
        {
            var block = Words(text, 30);
            (block.FontFamily, block.FontWeight, block.Foreground) = (new FontFamily("Consolas"), FontWeights.Normal, colour);
            (block.Margin, block.Opacity, block.TextTrimming) = (new Thickness(0, 5, 0, 5), opacity, TextTrimming.CharacterEllipsis);
            panel.Children.Add(block);
            return block;
        }
    }

    private static TextBlock Words(string text, double size) =>
        new() { Text = text, FontFamily = new FontFamily("Segoe UI"), FontSize = size, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White };
}
