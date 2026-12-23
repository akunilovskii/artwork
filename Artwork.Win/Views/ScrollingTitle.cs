using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Artwork.Win.Views;

public sealed class ScrollingTitle : Decorator
{
    private readonly TranslateTransform _offset = new();
    private double _overflow;
    private string? _title;

    public ScrollingTitle()
    {
        ClipToBounds = true;
        IsVisibleChanged += (_, _) => Animate();
        Unloaded += (_, _) => _offset.BeginAnimation(TranslateTransform.XProperty, null);
        Loaded += (_, _) => Animate();
    }

    protected override Size MeasureOverride(Size constraint)
    {
        if (Child == null) return default;
        Child.Measure(new Size(double.PositiveInfinity, constraint.Height));
        return new Size(Math.Min(constraint.Width, Child.DesiredSize.Width), Child.DesiredSize.Height);
    }

    protected override Size ArrangeOverride(Size size)
    {
        if (Child is not TextBlock text) return base.ArrangeOverride(size);
        var width = text.DesiredSize.Width;
        text.RenderTransform = _offset;
        text.Arrange(new Rect(0, 0, width, size.Height));
        double overflow = Math.Max(0, width - size.Width);
        if (overflow != _overflow || _title != text.Text)
        {
            _overflow = overflow;
            _title = text.Text;
            Animate();
        }
        return size;
    }

    private void Animate()
    {
        _offset.BeginAnimation(TranslateTransform.XProperty, null);
        if (_overflow < 1 || !IsVisible || !IsLoaded || !SystemParameters.ClientAreaAnimation) return;

        const double speed = 24;
        var start = TimeSpan.FromSeconds(1.6);
        var end = start + TimeSpan.FromSeconds(Math.Max(1, _overflow / speed));
        var motion = new DoubleAnimationUsingKeyFrames
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            Duration = end + TimeSpan.FromSeconds(0.8)
        };
        motion.KeyFrames.Add(new LinearDoubleKeyFrame(0, start));
        motion.KeyFrames.Add(new LinearDoubleKeyFrame(-_overflow, end));
        _offset.BeginAnimation(TranslateTransform.XProperty, motion);
    }
}
