using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;

namespace NidaConnect.App.Common;

/// <summary>
/// Turns an icon once around its own middle, like the Mac's refresh button: forward, eased, and ending upright.
/// A click during a turn is ignored, so the turns never stack or jump.
/// </summary>
internal sealed class IconSpin
{
    private static readonly TimeSpan Duration = TimeSpan.FromMilliseconds(800);
    private readonly RotateTransform _rotation = new();
    private readonly Storyboard _story = new();
    private bool _turning;

    public IconSpin(UIElement icon)
    {
        ArgumentNullException.ThrowIfNull(icon);
        icon.RenderTransformOrigin = new Windows.Foundation.Point(0.5, 0.5);
        icon.RenderTransform = _rotation;
        var turn = new DoubleAnimation
        {
            From = 0,
            To = 360,
            Duration = Duration,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
        };
        Storyboard.SetTarget(turn, _rotation);
        Storyboard.SetTargetProperty(turn, nameof(RotateTransform.Angle));
        _story.Children.Add(turn);
        _story.Completed += (_, _) =>
        {
            _rotation.Angle = 0;
            _turning = false;
        };
    }

    public void Turn()
    {
        if (_turning)
        {
            return;
        }
        _turning = true;
        _story.Begin();
    }
}
