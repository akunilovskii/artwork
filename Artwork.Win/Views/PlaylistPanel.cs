using System.Windows;
using System.Windows.Controls.Primitives;

namespace Artwork.Win.Views;

// Keep the collection and keyboard order chronological. Only the visual positions change.
public sealed class PlaylistPanel : UniformGrid
{
    private const double Gap = 12;

    protected override Size MeasureOverride(Size available)
    {
        if (Columns != 2 || InternalChildren.Count == 0) return base.MeasureOverride(available);
        // Measure titles against the same column width they get during arrangement.
        var result = base.MeasureOverride(new Size(Math.Max(0, available.Width - Gap), available.Height));
        return new Size(result.Width + Gap, result.Height);
    }

    protected override Size ArrangeOverride(Size size)
    {
        if (Columns != 2 || InternalChildren.Count == 0) return base.ArrangeOverride(size);
        var rows = (InternalChildren.Count + 1) / 2;
        var width = Math.Max(0, (size.Width - Gap) / 2);
        var height = size.Height / rows;
        for (int i = 0; i < InternalChildren.Count; i++)
            InternalChildren[i].Arrange(new Rect(i / rows * (width + Gap), i % rows * height, width, height));
        return size;
    }
}
