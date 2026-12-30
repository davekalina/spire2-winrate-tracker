namespace WinrateTracker.WinrateTrackerCode;

/// <summary>
/// Names, rarities and the Ancient offering each relic come from game models and text
/// tables. GameText supplies the lookups so the report and its filters can also run in
/// tests without loading the game. Missing models fall back to a readable id and an
/// unknown rarity.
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

    /// <summary>Relic entry to the Ancient that offers it, e.g. LOST_COFFER to NEOW.</summary>
    public static Func<string, string?>? AncientLookup;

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

    /// <summary>
    /// The Relics tab groups Neow's gifts with initial starters and later gifts with
    /// their Ancient. Touch of Orobas offers one option but awards a different upgrade
    /// per character, so those six ids never appear in the Ancient's option list.
    /// </summary>
    public static (string Rarity, string? Ancient) CategoryOf(string table, string id)
    {
        if (table == Relics)
        {
            if (id is "BLACK_BLOOD" or "RING_OF_THE_DRAKE" or "DIVINE_DESTINY"
                or "PHYLACTERY_UNBOUND" or "INFUSED_CORE" or "STORYTELLER")
                return ("Ancient", "OROBAS");

            if (AncientLookup?.Invoke(id) is { } ancient)
                return (ancient == "NEOW" ? "Starter" : "Ancient", ancient);
        }

        var found = RarityLookup?.Invoke(table, id);
        return (string.IsNullOrWhiteSpace(found) ? UnknownRarity : found, null);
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
