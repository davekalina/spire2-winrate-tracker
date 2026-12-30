using WinrateTracker.WinrateTrackerCode;
using Xunit;

namespace WinrateTracker.Tests;

public class LayoutFitTests
{
    /// <summary>The content column at 16:9, and at 4:3, where the game draws in a frame 1680 wide.</summary>
    private const float Wide = 1420f;
    private const float Narrow = 1180f;

    [Theory]
    [InlineData(1080, 250)]
    [InlineData(1200, 310)]
    [InlineData(1260, 340)]
    public void Scroll_content_clears_the_filter_on_every_frame_height(int height, int expectedMargin)
    {
        var (margin, fadeEnd) = LayoutFit.BelowFilters(height, -388 + 76, 22);
        Assert.Equal(expectedMargin, margin);
        Assert.Equal(margin - 22, fadeEnd * height, 3);
    }

    private const float Chip = 200f;
    private const float Gap = 16f;

    [Fact]
    public void The_games_own_six_characters_stay_on_one_row()
    {
        Assert.Equal([6], LayoutFit.TileRows(6, Wide, Chip, Gap));
    }

    /// <summary>The reported profile: six of the game's characters and three modded ones.</summary>
    [Fact]
    public void Nine_characters_wrap_into_two_even_rows_instead_of_running_off_the_screen()
    {
        Assert.Equal([5, 4], LayoutFit.TileRows(9, Wide, Chip, Gap));
        Assert.Equal([5, 4], LayoutFit.TileRows(9, Narrow, Chip, Gap));
    }

    [Fact]
    public void Rows_never_differ_by_more_than_one()
    {
        // Room for four: 4-4-2 would leave a straggler, 4-3-3 does not.
        var room = (4 * Chip) + (3 * Gap);
        Assert.Equal([4, 3, 3], LayoutFit.TileRows(10, room, Chip, Gap));
    }

    [Theory]
    [InlineData(1, Wide)]
    [InlineData(6, Narrow)]
    [InlineData(9, Wide)]
    [InlineData(9, Narrow)]
    [InlineData(14, Narrow)]
    [InlineData(25, 700f)]
    public void No_row_is_wider_than_the_column_and_every_tile_is_placed(int count, float available)
    {
        var rows = LayoutFit.TileRows(count, available, Chip, Gap);

        Assert.Equal(count, rows.Sum());
        // Shorter rows are padded to the first row's length, so it sets the width of all of them.
        Assert.True((rows[0] * Chip) + ((rows[0] - 1) * Gap) <= available);
        Assert.True(rows.Max() - rows.Min() <= 1);
        Assert.Equal(rows.OrderByDescending(length => length), rows);
    }

    [Fact]
    public void A_tile_wider_than_the_column_still_gets_a_row_of_its_own()
    {
        Assert.Equal([1, 1, 1], LayoutFit.TileRows(3, 150f, Chip, Gap));
    }

    [Fact]
    public void An_unknown_width_puts_everything_on_one_row()
    {
        Assert.Equal([9], LayoutFit.TileRows(9, 0f, Chip, Gap));
        Assert.Empty(LayoutFit.TileRows(0, Wide, Chip, Gap));
    }

    // ── tables ───────────────────────────────────────────────────────────────

    private const float ColumnGap = 34f;
    private const float Frame = 48f;

    [Fact]
    public void A_table_that_fits_is_left_whole()
    {
        float[] widths = [100f, 150f, 150f, 150f];

        var groups = LayoutFit.ColumnGroups(widths, ColumnGap, Frame, Wide);

        Assert.Equal([[0, 1, 2, 3]], groups);
    }

    /// <summary>
    /// The month-by-character matrix with nine characters: a month column, then one column per
    /// character, too wide for the screen in one piece.
    /// </summary>
    [Fact]
    public void A_matrix_too_wide_for_the_column_splits_into_even_parts_that_each_repeat_the_label()
    {
        float[] widths = [110f, 150f, 150f, 160f, 190f, 150f, 140f, 150f, 160f, 200f];
        Assert.True(LayoutFit.Width(widths, Enumerable.Range(0, widths.Length).ToList(), ColumnGap, Frame) > Wide);

        var groups = LayoutFit.ColumnGroups(widths, ColumnGap, Frame, Wide);

        Assert.Equal([[0, 1, 2, 3, 4, 5], [0, 6, 7, 8, 9]], groups);
        Assert.All(groups, group => Assert.True(LayoutFit.Width(widths, group, ColumnGap, Frame) <= Wide));
    }

    [Fact]
    public void A_narrower_column_takes_more_parts()
    {
        float[] widths = [110f, 150f, 150f, 160f, 190f, 150f, 140f, 150f, 160f, 200f];

        var groups = LayoutFit.ColumnGroups(widths, ColumnGap, Frame, 700f);

        Assert.All(groups, group => Assert.Equal(0, group[0]));
        Assert.All(groups, group => Assert.True(LayoutFit.Width(widths, group, ColumnGap, Frame) <= 700f));
        Assert.Equal(Enumerable.Range(1, 9), groups.SelectMany(group => group.Skip(1)));
        Assert.True(groups.Max(group => group.Count) - groups.Min(group => group.Count) <= 1);
    }

    [Fact]
    public void A_table_with_nothing_to_split_or_no_known_width_is_left_whole()
    {
        Assert.Single(LayoutFit.ColumnGroups([900f, 900f], ColumnGap, Frame, Narrow));
        Assert.Single(LayoutFit.ColumnGroups([900f, 900f, 900f], ColumnGap, Frame, 0f));
    }

    [Fact]
    public void Two_tables_stack_when_they_do_not_fit_side_by_side()
    {
        Assert.True(LayoutFit.FitSideBySide(600f, 600f, 20f, Wide));
        Assert.False(LayoutFit.FitSideBySide(600f, 600f, 20f, Narrow));
        Assert.True(LayoutFit.FitSideBySide(900f, 900f, 20f, 0f));
    }
}
