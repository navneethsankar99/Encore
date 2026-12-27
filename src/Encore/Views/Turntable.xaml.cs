using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Encore.Views;

/// <summary>A record with the cover as its label. It turns, and the arm rests on it, while music plays.</summary>
public partial class Turntable : UserControl
{
    private const double ArmLifted = -12;
    private readonly AnimationClock _turning;

    public Turntable()
    {
        InitializeComponent();
        var turn = new DoubleAnimation(0, 360, TimeSpan.FromSeconds(6)) { RepeatBehavior = RepeatBehavior.Forever };
        Timeline.SetDesiredFrameRate(turn, 30);
        _turning = turn.CreateClock();
        Spin.ApplyAnimationClock(RotateTransform.AngleProperty, _turning);
        _turning.Controller.Pause();
    }

    public bool HasArm { set => Arm.Visibility = value ? Visibility.Visible : Visibility.Collapsed; }

    public void ShowCover(CoverArt cover) => Cover.ImageSource = cover.Small;

    public void ShowPlaying(bool isPlaying)
    {
        if (isPlaying && Motion.IsOn) _turning.Controller.Resume(); else _turning.Controller.Pause();
        ArmAngle.Ease(RotateTransform.AngleProperty, isPlaying ? 0 : ArmLifted, 0.8);
    }
}
