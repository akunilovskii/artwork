using System.Windows;
using System.Windows.Controls;

namespace Artwork.Win.Views;

// Cache only visited sections so returning preserves scroll position and form state.
public sealed class SectionHost : Grid
{
    public static readonly DependencyProperty ContentProperty = DependencyProperty.Register(
        nameof(Content), typeof(object), typeof(SectionHost),
        new PropertyMetadata(null, (sender, args) => ((SectionHost)sender).Show(args.NewValue)));

    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    private void Show(object? section)
    {
        bool found = false;
        foreach (ContentPresenter page in Children)
        {
            bool active = page.Content == section;
            page.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
            found |= active;
        }
        if (!found && section != null) Children.Add(new ContentPresenter { Content = section });
    }
}
