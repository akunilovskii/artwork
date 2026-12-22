using System.Windows;
using System.Windows.Controls.Primitives;

namespace Artwork.Win.Views;

// Keep the collection and keyboard order chronological. Only the visual positions change.
public sealed class PlaylistPanel : UniformGrid
{
    protected override Size ArrangeOverride(Size size)
    {
        if (Columns != 2 || InternalChildren.Count == 0) return base.ArrangeOverride(size);
        var rows = (InternalChildren.Count + 1) / 2;
        const double gap = 12;
        var width = Math.Max(0, (size.Width - gap) / 2);
        var height = size.Height / rows;
        for (int i = 0; i < InternalChildren.Count; i++)
            InternalChildren[i].Arrange(new Rect(i / rows * (width + gap), i % rows * height, width, height));
        return size;
    }
}
