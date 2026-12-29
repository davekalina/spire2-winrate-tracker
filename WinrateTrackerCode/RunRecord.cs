namespace WinrateTracker.WinrateTrackerCode;

/// <summary>
/// One finished run, reduced to the fields the win rate tables need.
///
/// A <c>.run</c> file is around 56 KB, most of it the deck, the relics, and the
/// per-floor player stats. None of that is needed to answer "how often do I win", so a
/// run is read once, reduced to this, and cached — see <c>RunArchive</c>. Keeping the
/// record small is what makes re-opening the screen instant across a 500-run archive.
/// </summary>
internal sealed record RunRecord
{
    /// <summary>The archive file this came from, e.g. <c>1785189461.run</c>. Cache key.</summary>
    public required string FileName { get; init; }

    /// <summary>Unix seconds. The game names the file after it, so it is also the sort key.</summary>
    public required long StartTime { get; init; }

    /// <summary>
    /// The ascension the file records. For a Dread run this is not where the run sits on
    /// the ladder — see <see cref="Level" />, which is what filtering and grouping use.
    /// </summary>
    public required int Ascension { get; init; }
    public required bool Win { get; init; }
    public required bool Abandoned { get; init; }

    /// <summary>Display name, e.g. <c>Necrobinder</c>. See <see cref="RunParser.CleanId" />.</summary>
    public required string Character { get; init; }

    /// <summary>1 for a solo run, more than 1 for co-op. Drives the player-mode filter.</summary>
    public required int PlayerCount { get; init; }

    public required float RunTimeSeconds { get; init; }

    /// <summary>
    /// A run of the Blitz mode added in game 0.113: a short map per act and an ascension
    /// ladder of its own. Not counted — see <see cref="RunFilter.Counts" />.
    /// </summary>
    public bool Blitz { get; init; }

    /// <summary>
    /// A run of the Dread mode added in game 0.113. Dread unlocks once every character has
    /// reached A10 (beaten it, from game 0.115) and is played at one fixed difficulty, so it
    /// is filed as the rung above A10 rather than under whatever ascension number the file
    /// carries.
    /// </summary>
    public bool Dread { get; init; }

    /// <summary>
    /// Where the run sits on the ascension ladder: its ascension, or
    /// <see cref="DreadLevel" /> for a Dread run. The ascension filter, the ascension list,
    /// and the screen's pick of the highest ascension played all read this.
    /// </summary>
    public int Level => Dread ? DreadLevel : Ascension;

    /// <summary>
    /// The ladder position of Dread: above any ascension, so it sorts to the top of the
    /// ascension list and is what the screen opens on for a player who has played it.
    /// </summary>
    public const int DreadLevel = int.MaxValue;

    /// <summary>Map points entered across every act. The run's length.</summary>
    public required int Nodes { get; init; }

    /// <summary>
    /// 1-3 for a loss, 4 for a win. A win is its own bucket because "reached Act 3" and
    /// "beat Act 3" are the two outcomes worth telling apart in a losses-by-act table.
    /// </summary>
    public required int ActReached { get; init; }

    public int Elites { get; init; }
    public int Bosses { get; init; }

    /// <summary>Monster, elite, and boss rooms together.</summary>
    public int Combats { get; init; }

    public int Shops { get; init; }
    public int Rests { get; init; }
    public int Events { get; init; }

    /// <summary>
    /// Raw ids of the cards this run picked up, without duplicates — <c>SHIV</c>, not
    /// <c>CARD.SHIV</c>. The starting deck is left out: it is the same every run of a
    /// character, so it says nothing about what picking a card is worth. Duplicates are
    /// dropped because the question is per run, not per copy — taking three Shivs is still
    /// one run that had Shiv in it.
    /// </summary>
    public IReadOnlyList<string> PickedCards { get; init; } = [];

    /// <summary>Distinct relic ids held at any point, including starters, Neow gifts and later removals.</summary>
    public IReadOnlyList<string> PickedRelics { get; init; } = [];

    /// <summary>The hour of the day the run began, 0-23, in local time.</summary>
    public int StartHour => LocalStart.Hour;

    /// <summary>Display name of the encounter that ended the run, or empty on a win.</summary>
    public string KilledBy { get; init; } = "";

    /// <summary>
    /// The game build the run was played on, e.g. <c>v0.109.1</c>, grouped to its minor
    /// version — <c>v0.109</c>. Hotfixes inside one patch are the same balance, so they
    /// belong on one row. See <see cref="RunParser.PatchOf" />.
    /// </summary>
    public string Patch { get; init; } = "";

    /// <summary>
    /// Sort key for <see cref="Patch" />. Version strings do not sort as text —
    /// <c>v0.98</c> would land after <c>v0.100</c> — so the numbers are kept.
    /// </summary>
    public (int Major, int Minor) PatchOrder { get; init; }

    /// <summary>
    /// An abandon on the first floor, which is a reroll rather than a run that was lost.
    /// The mod setting can drop these; see <see cref="RunFilter.IgnoreEarlyAbandons" />.
    /// </summary>
    public bool IsEarlyAbandon => Abandoned && Nodes < RunFilter.EarlyAbandonFloor;

    /// <summary>Local wall-clock start. Month and date grouping both come from this.</summary>
    public DateTime LocalStart => DateTimeOffset.FromUnixTimeSeconds(StartTime).ToLocalTime().DateTime;

    /// <summary><c>yyyy-MM</c>, the key the per-month table groups on.</summary>
    public string Month => LocalStart.ToString("yyyy-MM");

    public float RunTimeMinutes => RunTimeSeconds / 60f;
}
