using Godot;
using MegaCrit.Sts2.Core.Helpers;

namespace WinrateTracker.WinrateTrackerCode;

/// <summary>
/// The game's own icons, by <see cref="ArtKey" />.
///
/// Nothing here ships with the mod. Every texture is loaded out of the installed game at
/// the path the game's own screens load it from, which is both the only lawful way to
/// show this art and the way it stays correct when a patch redraws it.
///
/// The whole thing is best-effort. A key with no texture behind it — a character this
/// build has never heard of, a rarity the game ships no art for — comes back null, and
/// every caller reserves the slot anyway so its rows stay aligned with the rows that have
/// art. A missing icon costs a column of whitespace, never a screen.
/// </summary>
internal static class GameArt
{
    /// <summary>
    /// Where each key's art lives. Paths are inner paths in the sense
    /// <see cref="ImageHelper.GetImagePath" /> means: the part after <c>res://images/</c>.
    ///
    /// The two rarity vocabularies are listed separately even where they agree, because
    /// they only mostly agree. A card's <c>Event</c> is the reward screen's special-card
    /// icon; a relic's <c>Event</c> is a different thing that happens to share the word, and
    /// takes the run-history screen's event marker instead.
    ///
    /// The rarities with no reward-screen icon of their own borrow from the two other
    /// families of icon the game draws at this size and weight: the run-history room
    /// markers, which is where <c>Shop</c>, <c>Event</c> and <c>Ancient</c> come from, and
    /// the statistics screen's, which is where the clock comes from. Nothing here is drawn
    /// by this mod.
    /// </summary>
    private static readonly Dictionary<string, string> Paths = new(StringComparer.Ordinal)
    {
        ["character/ironclad"] = "ui/top_panel/character_icon_ironclad.png",
        ["character/silent"] = "ui/top_panel/character_icon_silent.png",
        ["character/defect"] = "ui/top_panel/character_icon_defect.png",
        ["character/regent"] = "ui/top_panel/character_icon_regent.png",
        ["character/necrobinder"] = "ui/top_panel/character_icon_necrobinder.png",
        ["character/fool"] = "ui/top_panel/character_icon_fool.png",

        // Relic rows use the granting Ancient's portrait. The filter spans all of
        // them and has no single portrait, so it keeps just the category name.
        ["ancient/darv"] = "ui/run_history/darv.png",
        ["ancient/neow"] = "ui/run_history/neow.png",
        ["ancient/nonupeipe"] = "ui/run_history/nonupeipe.png",
        ["ancient/orobas"] = "ui/run_history/orobas.png",
        ["ancient/pael"] = "ui/run_history/pael.png",
        ["ancient/tanx"] = "ui/run_history/tanx.png",
        ["ancient/tezcatara"] = "ui/run_history/tezcatara.png",
        ["ancient/vakuu"] = "ui/run_history/vakuu.png",

        [ArtKey.Ascension] = "ui/game_over_screen/score_ascension.png",
        [ArtKey.Dread] = "ui/game_over_screen/score_dread.png",
        [ArtKey.Clock] = "packed/statistics_screen/stats_clock.png",

        ["rarity/cards/common"] = "ui/reward_screen/reward_icon_card.png",
        ["rarity/cards/uncommon"] = "ui/reward_screen/reward_icon_uncommon.png",
        ["rarity/cards/rare"] = "ui/reward_screen/reward_icon_rare.png",
        ["rarity/cards/event"] = "ui/reward_screen/reward_icon_special_card.png",
        ["rarity/cards/ancient"] = "ui/run_history/ancient.png",
        ["rarity/cards/curse"] = "packed/modifiers/cursed_run.png",
        ["rarity/cards/quest"] = "packed/statistics_screen/stats_questionmark.png",

        ["rarity/relics/common"] = "ui/reward_screen/reward_icon_card.png",
        ["rarity/relics/uncommon"] = "ui/reward_screen/reward_icon_uncommon.png",
        ["rarity/relics/rare"] = "ui/reward_screen/reward_icon_rare.png",
        ["rarity/relics/shop"] = "ui/run_history/shop.png",
        ["rarity/relics/event"] = "ui/run_history/event.png",
    };

    /// <summary>
    /// Art that only some of the game builds the manifest admits ship. The Fool arrived in
    /// 0.113, but 0.111 also loads this mod, and a profile that has played 0.113 has Fool
    /// runs in its history, so 0.111 can be asked for an icon it does not have. That is
    /// expected, not a moved path, so it costs the icon without a warning in the log.
    /// </summary>
    private static readonly HashSet<string> NotInEveryBuild = new(StringComparer.Ordinal)
    {
        "character/fool",
    };

    private static readonly Dictionary<string, Texture2D> Loaded = new(StringComparer.Ordinal);

    /// <summary>
    /// The texture for a key, or null if there is none.
    ///
    /// Cached, but re-checked rather than trusted: Godot's resource cache releases a
    /// texture once nothing in the tree references it, which happens every time the game
    /// tears a scene down. The managed wrapper survives that and its native object does
    /// not, so a plain dictionary would start handing out disposed textures a run or two
    /// into a session. This is the same trap <see cref="NativeStyle" /> documents for fonts.
    /// </summary>
    public static Texture2D? Of(string? key)
    {
        if (key is null || !Paths.TryGetValue(key, out var inner))
            return null;

        if (Loaded.TryGetValue(key, out var held) && GodotObject.IsInstanceValid(held))
            return held;

        var path = ImageHelper.GetImagePath(inner);
        try
        {
            // Asked rather than assumed: GD.Load on a path a patch has moved logs an engine
            // error and returns null, and a table redrawn every filter change would fill
            // the log with them.
            if (!ResourceLoader.Exists(path))
            {
                if (!NotInEveryBuild.Contains(key))
                    MainFile.Logger.Warn($"The game has no texture at {path}; '{key}' will show no icon.");
                Paths.Remove(key);
                return null;
            }

            var texture = GD.Load<Texture2D>(path);
            if (texture is null)
                return null;
            Loaded[key] = texture;
            return texture;
        }
        catch (Exception exception)
        {
            MainFile.Logger.Warn($"Could not load {path}: {exception.Message}");
            Paths.Remove(key);
            return null;
        }
    }

    /// <summary>
    /// An icon at a fixed size, laid out as a square whatever the art's own proportions
    /// are, so a column of them lines up.
    /// </summary>
    public static TextureRect? Icon(string? key, float size)
    {
        if (Of(key) is not { } texture)
            return null;

        return new TextureRect
        {
            Texture = texture,
            CustomMinimumSize = new Vector2(size, size),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
    }

    /// <summary>
    /// A slot of exactly <paramref name="size" />, holding the icon if there is one and
    /// nothing if there is not.
    ///
    /// Always the same width, which is the whole point: a rarity with no art would
    /// otherwise pull its label left and break the one column the eye reads down.
    /// </summary>
    public static Control IconSlot(string? key, float size)
    {
        var slot = new Control
        {
            CustomMinimumSize = new Vector2(size, size),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };

        if (Icon(key, size) is { } icon)
        {
            icon.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            slot.AddChild(icon);
        }
        return slot;
    }
}
