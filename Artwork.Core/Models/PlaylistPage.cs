namespace Artwork.Core.Models;

public sealed record PlaylistPage(int Number, bool Current)
{
    public bool Gap => Number == 0;
    public string Label => Current ? $"Текущая страница {Number}" : $"Страница {Number}";

    public static IEnumerable<PlaylistPage> Navigation(int page, int count)
    {
        // Reserve the ends and keep the number of slots stable as the window moves.
        IEnumerable<int> slots = count <= 7 ? Enumerable.Range(1, count)
            : page <= 4 ? [1, 2, 3, 4, 5, 0, count]
            : page >= count - 3 ? [1, 0, count - 4, count - 3, count - 2, count - 1, count]
            : [1, 0, page - 1, page, page + 1, 0, count];
        return slots.Select(number => new PlaylistPage(number, number == page));
    }
}
