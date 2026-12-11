namespace WinrateTracker.WinrateTrackerCode;

/// <summary>
/// What the game knows about a card or a relic that a run file does not record: its name
/// and its rarity.
///
/// A run file stores ids — <c>SHIV</c>, <c>RING_OF_THE_SNAKE</c> — and nothing else. The
/// names live in the game's text tables and the rarities on its card and relic models, so
/// both have to be asked for.
///
/// Both are hooks rather than direct calls. Everything downstream of this file is covered
/// by tests that run without the game assembly loaded, and a static reference to
/// <c>ModelDb</c> or <c>LocString</c> would drag it in. <c>GameText</c> fills them in at
/// start-up; left unset, names fall back to the tidied-up id and rarity is simply unknown,
/// which is degraded but not broken.
/// </summary>
internal static class GameData
{
    public const string Cards = "cards";
    public const string Relics = "relics";

    /// <summary>Shown when the game cannot say what rarity something is.</summary>
    public const string UnknownRarity = "—";

    /// <summary>(table, id) to display name.</summary>
    public static Func<string, string, string?>? NameLookup;

    /// <summary>(table, id) to rarity name, e.g. <c>Uncommon</c>.</summary>
    public static Func<string, string, string?>? RarityLookup;

    /// <summary>The game's text table for characters, keyed <c>&lt;ENTRY&gt;.title</c> like the others.</summary>
    public const string Characters = "characters";

    /// <summary>
    /// What a run file's character id is called on screen.
    ///
    /// The game's own characters keep the names they have always had here — <c>Ironclad</c>,
    /// not the text table's <c>The Ironclad</c> — because the name is also what the filter
    /// remembers and what <see cref="ArtKey.Character" /> finds the icon by.
    ///
    /// A modded character's name is the mod's own title for it when that mod is loaded —
    /// <c>CHARACTER.CHEFB-CHEF_B</c> is <c>Chef B</c> — and the id without the mod's prefix
    /// when it is not, which for every mod seen so far is the same words.
    ///
    /// Called while the archive is read, which is off the main thread. The lookup only reads
    /// the game's text tables, which are filled at start-up and swapped whole on a language
    /// change, never edited in place.
    /// </summary>
    public static string CharacterName(string? raw) => CharacterName(raw, NameLookup);

    /// <summary>The same, given the lookup. Tests pass their own rather than set the shared hook.</summary>
    public static string CharacterName(string? raw, Func<string, string, string?>? lookup)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return "";
        if (RunParser.IsModded(raw) && lookup?.Invoke(Characters, RunParser.Entry(raw))?.Trim() is { Length: > 0 } title)
            return title;
        return RunParser.CleanId(raw);
    }

    public static string CardName(string id) => Name(Cards, id);

    public static string RelicName(string id) => Name(Relics, id);

    private static string Name(string table, string id)
    {
        var found = NameLookup?.Invoke(table, id);
        return string.IsNullOrWhiteSpace(found) ? RunParser.CleanId(id) : found;
    }

    public static string RarityOf(string table, string id)
    {
        var found = RarityLookup?.Invoke(table, id);
        return string.IsNullOrWhiteSpace(found) ? UnknownRarity : found;
    }

    /// <summary>
    /// Rarity order for display, weakest first, covering both cards and relics — the two
    /// vocabularies overlap and the ones that do not are simply listed in the place they
    /// belong. Sorting on this rather than alphabetically is the difference between
    /// "Common, Uncommon, Rare" and "Common, Rare, Uncommon".
    /// </summary>
    private static readonly string[] RarityOrder =
    [
        "Basic", "Starter", "Common", "Uncommon", "Rare", "Ancient",
        "Shop", "Event", "Token", "Status", "Curse", "Quest",
    ];

    /// <summary>Where a rarity sorts. Anything unrecognised goes last, in name order.</summary>
    public static int RarityRank(string rarity)
    {
        var index = Array.IndexOf(RarityOrder, rarity);
        return index < 0 ? RarityOrder.Length : index;
    }
}
