namespace WinrateTracker.WinrateTrackerCode;

/// <summary>
/// How things that grow with the archive are fitted into the content column.
///
/// The character chips on Home and the character columns of the month matrix both have one
/// entry per character the archive has seen, and that is not a number this mod controls: a
/// profile that has played modded characters can hold nine or more. Laid out in one row
/// they made the page wider than its frame, and the content sits in a container that grows
/// rather than clips, so the whole tab ran off the right of the screen.
///
/// The answer to both is the same: wrap onto another row, balanced so the rows share the
/// entries evenly rather than leaving one straggler below a full row. Home's four stat boxes
/// and the Splits tab's side-by-side pair take the same way out on a narrow screen. The
/// arithmetic lives here, without Godot, so it can be tested; the renderers only measure
/// and place.
/// </summary>
internal static class LayoutFit
{
    /// <summary>Translate the centre-anchored filter edge into the scroll body's top margin and fade.</summary>
    public static (int Margin, float FadeEnd) BelowFilters(float height, float bottomOffset, int gap)
    {
        var bottom = height / 2f + bottomOffset;
        return ((int)MathF.Round(bottom) + gap, bottom / height);
    }

    /// <summary>
    /// How many tiles go on each row, top row first: as few rows as fit them, sharing the
    /// tiles out so no two rows differ by more than one. Nine tiles with room for seven are
    /// five and four, not seven and two; ten with room for four are four, three and three.
    ///
    /// The first row is the longest, and its length is the number of columns: shorter rows
    /// are padded out to it, so every tile is the same width and they stand in columns.
    ///
    /// Never fewer than one tile a row, even when one does not fit: a tile wider than the
    /// column is the tile's problem, and dropping it would hide a character.
    /// </summary>
    /// <param name="count">How many tiles there are.</param>
    /// <param name="available">The width of the column. Unknown (0 or less) means one row.</param>
    /// <param name="tileWidth">The narrowest a tile can be drawn.</param>
    /// <param name="gap">The gap between two tiles in a row.</param>
    public static IReadOnlyList<int> TileRows(int count, float available, float tileWidth, float gap)
    {
        if (count <= 0)
            return [];

        var fit = available <= 0f || tileWidth <= 0f
            ? count
            : Math.Clamp((int)Math.Floor((available + gap) / (tileWidth + gap)), 1, count);
        var rows = (count + fit - 1) / fit;
        return Even(Enumerable.Range(0, count).ToList(), rows).Select(row => row.Count).ToList();
    }

    /// <summary>
    /// Split a table that is too wide into stacked tables that are not.
    ///
    /// The first column names the row — a month, a character — so every part repeats it,
    /// and the rest are shared out in order. The parts are as few as will fit and as even
    /// as they can be made: a matrix of nine characters at a width for six is five and four,
    /// not six and three.
    ///
    /// Returns the column indices of each part, the first column included in every one. A
    /// table that already fits comes back as a single part holding every column.
    /// </summary>
    /// <param name="widths">Each column's measured width, the label column first.</param>
    /// <param name="gap">The gap between two columns.</param>
    /// <param name="frame">What a part spends besides its columns — its panel's padding.</param>
    /// <param name="available">The width of the content column. Unknown (0 or less) means one part.</param>
    public static IReadOnlyList<IReadOnlyList<int>> ColumnGroups(
        IReadOnlyList<float> widths, float gap, float frame, float available)
    {
        var all = Enumerable.Range(0, widths.Count).ToList();
        if (widths.Count <= 2 || available <= 0f || Width(widths, all, gap, frame) <= available)
            return [all];

        var rest = Enumerable.Range(1, widths.Count - 1).ToList();
        for (var parts = 2; parts <= rest.Count; parts++)
        {
            var groups = Even(rest, parts);
            if (groups.All(group => Width(widths, group.Prepend(0).ToList(), gap, frame) <= available))
                return groups.Select(group => (IReadOnlyList<int>)group.Prepend(0).ToList()).ToList();
        }

        // Not even one column fits beside the label. Nothing narrower is possible, so each
        // goes on its own and the column runs as far past the edge as it has to.
        return rest.Select(index => (IReadOnlyList<int>)new List<int> { 0, index }).ToList();
    }

    /// <summary>
    /// Whether two tables fit beside each other. When they do not, they are stacked, each
    /// with the whole column to itself.
    /// </summary>
    public static bool FitSideBySide(float first, float second, float gap, float available) =>
        available <= 0f || first + gap + second <= available;

    /// <summary>The width of a table drawn with just these columns.</summary>
    public static float Width(IReadOnlyList<float> widths, IReadOnlyList<int> columns, float gap, float frame) =>
        columns.Sum(index => widths[index]) + (gap * Math.Max(0, columns.Count - 1)) + frame;

    /// <summary>
    /// <paramref name="items" /> in order, in <paramref name="parts" /> runs whose lengths
    /// differ by at most one, longest first.
    /// </summary>
    private static List<List<int>> Even(List<int> items, int parts)
    {
        var groups = new List<List<int>>(parts);
        var start = 0;
        for (var part = 0; part < parts; part++)
        {
            var length = (items.Count / parts) + (part < items.Count % parts ? 1 : 0);
            groups.Add(items.GetRange(start, length));
            start += length;
        }
        return groups;
    }
}
