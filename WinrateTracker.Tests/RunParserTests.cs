using WinrateTracker.WinrateTrackerCode;
using Xunit;

namespace WinrateTracker.Tests;

public class RunParserTests
{
    /// <summary>
    /// Shaped after a real v9 archive file: acts as an array per act, one room per map
    /// point, and the model ids the game writes.
    /// </summary>
    private const string LossJson = """
    {
      "schema_version": 9,
      "game_mode": "standard",
      "win": false,
      "start_time": 1785189461,
      "run_time": 4556.5,
      "ascension": 10,
      "build_id": "v0.109.1",
      "was_abandoned": false,
      "killed_by_encounter": "ENCOUNTER.INFESTED_PRISMS_ELITE",
      "players": [{ "character": "CHARACTER.NECROBINDER" }],
      "acts": ["ACT.OVERGROWTH", "ACT.HIVE"],
      "map_point_history": [
        [
          { "map_point_type": "ancient", "rooms": [{ "room_type": "event" }] },
          { "map_point_type": "monster", "rooms": [{ "room_type": "monster" }] },
          { "map_point_type": "elite", "rooms": [{ "room_type": "elite" }] },
          { "map_point_type": "rest_site", "rooms": [{ "room_type": "rest_site" }] },
          { "map_point_type": "shop", "rooms": [{ "room_type": "shop" }] },
          { "map_point_type": "boss", "rooms": [{ "room_type": "boss" }] }
        ],
        [
          { "map_point_type": "unknown", "rooms": [{ "room_type": "event" }, { "room_type": "monster" }] },
          { "map_point_type": "elite", "rooms": [{ "room_type": "elite" }] }
        ]
      ]
    }
    """;

    private static RunRecord Parse(string json, string fileName = "1785189461.run") =>
        RunParser.Parse(fileName, json) ?? throw new InvalidOperationException("expected the run to parse");

    [Fact]
    public void Reads_the_headline_fields()
    {
        var run = Parse(LossJson);

        Assert.Equal("1785189461.run", run.FileName);
        Assert.Equal(1785189461, run.StartTime);
        Assert.Equal(10, run.Ascension);
        Assert.False(run.Win);
        Assert.False(run.Abandoned);
        Assert.Equal("Necrobinder", run.Character);
        Assert.Equal(1, run.PlayerCount);
        Assert.Equal(4556.5f, run.RunTimeSeconds);
    }

    [Fact]
    public void Counts_map_points_not_rooms_for_run_length()
    {
        // Eight map points, one of which resolved into two rooms.
        Assert.Equal(8, Parse(LossJson).Nodes);
    }

    [Fact]
    public void Counts_every_room_a_map_point_resolved_into()
    {
        var run = Parse(LossJson);

        Assert.Equal(2, run.Elites);
        Assert.Equal(1, run.Bosses);
        // monster + elite + boss + the monster the Unknown turned into + its second elite.
        Assert.Equal(5, run.Combats);
        Assert.Equal(1, run.Shops);
        Assert.Equal(1, run.Rests);
        Assert.Equal(2, run.Events);
    }

    [Fact]
    public void Act_reached_counts_acts_entered_on_a_loss()
    {
        Assert.Equal(2, Parse(LossJson).ActReached);
    }

    [Fact]
    public void Act_reached_is_four_on_a_win_and_the_death_is_cleared()
    {
        var json = LossJson
            .Replace("\"win\": false", "\"win\": true")
            .Replace("\"killed_by_encounter\": \"ENCOUNTER.INFESTED_PRISMS_ELITE\"", "\"killed_by_encounter\": \"NONE.NONE\"");

        var run = Parse(json);

        Assert.Equal(4, run.ActReached);
        Assert.Equal("", run.KilledBy);
    }

    [Fact]
    public void Killer_keeps_the_elite_suffix_that_says_which_fight_it_was()
    {
        Assert.Equal("Infested Prisms Elite", Parse(LossJson).KilledBy);
    }

    [Fact]
    public void A_win_never_reports_a_killer_even_if_the_file_names_one()
    {
        var json = LossJson.Replace("\"win\": false", "\"win\": true");
        Assert.Equal("", Parse(json).KilledBy);
    }

    [Fact]
    public void A_loss_with_no_recorded_encounter_reports_no_killer()
    {
        var json = LossJson.Replace("\"killed_by_encounter\": \"ENCOUNTER.INFESTED_PRISMS_ELITE\"", "\"killed_by_encounter\": \"NONE.NONE\"");
        Assert.Equal("", Parse(json).KilledBy);
    }

    [Fact]
    public void Accepts_a_flat_map_point_history()
    {
        var json = """
        {
          "win": false,
          "start_time": 1700000000,
          "ascension": 8,
          "players": [{ "character": "CHARACTER.SILENT" }],
          "map_point_history": [
            { "map_point_type": "monster", "rooms": [{ "room_type": "monster" }] },
            { "map_point_type": "elite", "rooms": [{ "room_type": "elite" }] }
          ]
        }
        """;

        var run = Parse(json, "1700000000.run");

        Assert.Equal(2, run.Nodes);
        Assert.Equal(1, run.Elites);
        Assert.Equal(1, run.ActReached);
    }

    [Fact]
    public void Empty_acts_do_not_count_as_acts_entered()
    {
        var json = """
        {
          "win": false,
          "start_time": 1700000000,
          "players": [{ "character": "CHARACTER.DEFECT" }],
          "map_point_history": [
            [{ "map_point_type": "monster", "rooms": [{ "room_type": "monster" }] }],
            [],
            []
          ]
        }
        """;

        Assert.Equal(1, Parse(json, "1700000000.run").ActReached);
    }

    [Fact]
    public void Falls_back_to_the_file_name_when_the_start_time_is_missing()
    {
        var json = """{ "win": true, "players": [{ "character": "CHARACTER.REGENT" }] }""";
        Assert.Equal(1780074232, Parse(json, "1780074232.run").StartTime);
    }

    [Fact]
    public void Missing_fields_take_defaults_rather_than_throwing()
    {
        var run = Parse("""{ "start_time": 1700000000 }""");

        Assert.Equal(0, run.Ascension);
        Assert.False(run.Win);
        Assert.Equal("", run.Character);
        Assert.Equal(0, run.PlayerCount);
        Assert.Equal(0, run.Nodes);
        Assert.Equal(1, run.ActReached);
        Assert.Equal("", run.KilledBy);
    }

    [Theory]
    [InlineData("not json at all")]
    [InlineData("[1, 2, 3]")]
    [InlineData("")]
    public void Unreadable_files_are_skipped_rather_than_throwing(string json)
    {
        Assert.Null(RunParser.Parse("bad.run", json));
    }

    [Fact]
    public void A_file_with_no_start_time_and_no_numeric_name_is_skipped()
    {
        Assert.Null(RunParser.Parse("keep-this.run", """{ "win": true }"""));
    }

    [Fact]
    public void A_co_op_run_without_player_identity_is_skipped()
    {
        var json = """
        {
          "start_time": 1700000000,
          "players": [{ "character": "CHARACTER.IRONCLAD" }, { "character": "CHARACTER.SILENT" }]
        }
        """;

        Assert.Null(RunParser.Parse("1700000000.run", json));
    }

    [Theory]
    [InlineData("CHARACTER.NECROBINDER", "Necrobinder")]
    [InlineData("ENCOUNTER.INFESTED_PRISMS_ELITE", "Infested Prisms Elite")]
    [InlineData("ACT.OVERGROWTH", "Overgrowth")]
    [InlineData("NO_PREFIX_HERE", "No Prefix Here")]
    // A mod's id carries the mod's prefix, which is not part of the name.
    [InlineData("CHARACTER.CHEFB-CHEF_B", "Chef B")]
    [InlineData("CHARACTER.ABYSS-THE_ABYSS", "The Abyss")]
    [InlineData("CHARACTER.MILESSUMMONER-MILES_SUMMONER", "Miles Summoner")]
    [InlineData("CARD.CHEFB-CANNED_BEANS", "Canned Beans")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Model_ids_read_as_words(string? raw, string expected)
    {
        Assert.Equal(expected, RunParser.CleanId(raw));
    }

    [Theory]
    [InlineData("CHARACTER.CHEFB-CHEF_B", true)]
    [InlineData("CHEFB-CHEF_B", true)]
    [InlineData("CHARACTER.IRONCLAD", false)]
    // A hyphen at either end is not a prefix with a name after it.
    [InlineData("CHARACTER.-ODD", false)]
    [InlineData("CHARACTER.ODD-", false)]
    [InlineData(null, false)]
    public void Only_a_mod_prefix_makes_an_id_modded(string? raw, bool modded)
    {
        Assert.Equal(modded, RunParser.IsModded(raw));
    }

    /// <summary>The text table a loaded mod ships, as the game would answer for it.</summary>
    private static string? LoadedMods(string table, string entry) => (table, entry) switch
    {
        ("characters", "CHEFB-CHEF_B") => "Chef B",
        ("characters", "ABYSS-THE_ABYSS") => "The Abyss",
        ("characters", "IRONCLAD") => "The Ironclad",
        _ => null,
    };

    [Theory]
    // Loaded: the mod's own title.
    [InlineData("CHARACTER.CHEFB-CHEF_B", "Chef B")]
    [InlineData("CHARACTER.ABYSS-THE_ABYSS", "The Abyss")]
    // Not loaded: the id without the mod's prefix.
    [InlineData("CHARACTER.MILESSUMMONER-MILES_SUMMONER", "Miles Summoner")]
    // The game's own keep the names the filter and the icons know them by.
    [InlineData("CHARACTER.IRONCLAD", "Ironclad")]
    [InlineData("", "")]
    public void A_modded_character_is_called_what_its_mod_calls_it(string raw, string expected)
    {
        Assert.Equal(expected, GameData.CharacterName(raw, LoadedMods));
    }

    [Fact]
    public void A_mod_title_that_is_blank_falls_back_to_the_id()
    {
        Assert.Equal("Chef B", GameData.CharacterName("CHARACTER.CHEFB-CHEF_B", (_, _) => "  "));
        Assert.Equal("Chef B", GameData.CharacterName("CHARACTER.CHEFB-CHEF_B", null));
    }

    [Fact]
    public void A_modded_characters_run_reads_under_its_name_without_the_mod_loaded()
    {
        var json = """
        {
          "start_time": 1700000000,
          "win": true,
          "players": [{ "character": "CHARACTER.MILESSUMMONER-MILES_SUMMONER" }]
        }
        """;

        var run = RunParser.Parse("1700000000.run", json);

        Assert.NotNull(run);
        Assert.Equal("Miles Summoner", run.Character);
        // No icon ships for it; the key simply finds no art, and the slot stays reserved.
        Assert.Equal("character/miles summoner", ArtKey.Character(run.Character));
    }

    [Theory]
    // v10 and earlier: custom runs were their own game mode.
    [InlineData("\"game_mode\": \"standard\",", false, false)]
    [InlineData("\"game_mode\": \"daily\",", false, false)]
    [InlineData("\"game_mode\": \"custom\",", false, false)]
    // v11 (game 0.113): custom is a flag beside the mode, and Blitz and Dread are new.
    [InlineData("\"game_mode\": \"standard\", \"is_custom_game\": true,", false, false)]
    [InlineData("\"game_mode\": \"dread\",", false, true)]
    [InlineData("\"game_mode\": \"Dread\",", false, true)]
    [InlineData("\"game_mode\": \"blitz\",", true, false)]
    [InlineData("\"game_mode\": \"Blitz\",", true, false)]
    // No mode at all: older than the field, and so neither.
    [InlineData("", false, false)]
    public void Reads_whether_a_run_was_blitz_or_dread(string modeFields, bool blitz, bool dread)
    {
        var json = $$"""
        {
          "schema_version": 11,
          {{modeFields}}
          "win": true,
          "start_time": 1785189461,
          "ascension": 3,
          "build_id": "v0.113.0",
          "players": [{ "character": "CHARACTER.SILENT" }],
          "map_point_history": []
        }
        """;

        var run = Parse(json);
        Assert.Equal(blitz, run.Blitz);
        Assert.Equal(dread, run.Dread);
    }

    /// <summary>
    /// A Dread run is filed above A10 whatever ascension its file carries, so filtering and
    /// the ascension list never mix it in with a numbered ascension.
    /// </summary>
    [Fact]
    public void A_dread_run_sits_above_every_ascension()
    {
        var json = """
        {
          "schema_version": 11,
          "game_mode": "dread",
          "win": false,
          "start_time": 1785189461,
          "ascension": 10,
          "players": [{ "character": "CHARACTER.SILENT" }],
          "map_point_history": []
        }
        """;

        var run = Parse(json);
        Assert.Equal(10, run.Ascension);
        Assert.Equal(RunRecord.DreadLevel, run.Level);
        Assert.True(RunFilter.Counts(run));
    }

    /// <summary>
    /// Game 0.115 still writes schema v12 and adds only <c>dread_streak</c>: the player's
    /// Dread win streak before the run, or -1 for any other mode.
    /// </summary>
    [Theory]
    [InlineData("standard", -1, false, 10)]
    [InlineData("dread", 3, true, RunRecord.DreadLevel)]
    public void A_0_115_file_with_a_dread_streak_reads_as_before(string mode, int streak, bool dread, int level)
    {
        var json = $$"""
        {
          "acts": ["ACT.OVERGROWTH"],
          "ascension": 10,
          "build_id": "v0.115.0",
          "dread_streak": {{streak}},
          "game_mode": "{{mode}}",
          "is_custom_game": false,
          "killed_by_encounter": "ENCOUNTER.INFESTED_PRISMS_ELITE",
          "killed_by_event": "NONE.NONE",
          "map_point_history": [[{ "map_point_type": "monster", "rooms": [{ "room_type": "monster" }] }]],
          "modifiers": [],
          "platform_type": "steam",
          "players": [{ "character": "CHARACTER.FOOL", "id": 1 }],
          "run_time": 1346,
          "schema_version": 12,
          "seed": "QE6QBDL57P4P",
          "start_time": 1797005457,
          "was_abandoned": false,
          "win": false
        }
        """;

        var run = Parse(json);
        Assert.Equal(dread, run.Dread);
        Assert.Equal(level, run.Level);
        Assert.Equal("Fool", run.Character);
        Assert.Equal("v0.115", run.Patch);
        Assert.Equal("Infested Prisms Elite", run.KilledBy);
        Assert.True(RunFilter.Counts(run));
    }

    [Theory]
    [InlineData("CHARACTER.IRONCLAD", "character/ironclad")]
    [InlineData("CHARACTER.NECROBINDER", "character/necrobinder")]
    // 0.113's new character. GameArt keys its icon, character_icon_fool.png, on this.
    [InlineData("CHARACTER.FOOL", "character/fool")]
    public void A_run_files_character_names_its_icon(string raw, string key)
    {
        Assert.Equal(key, ArtKey.Character(RunParser.CleanId(raw)));
    }

    [Fact]
    public void Floor_one_counts_the_starter_and_Neow_relic_but_keeps_the_starting_deck_out()
    {
        var run = Parse("""
        {
          "players": [{
            "character": "CHARACTER.DEFECT",
            "deck": [
              { "id": "CARD.STRIKE_DEFECT", "floor_added_to_deck": 1 },
              { "id": "CARD.ZAP" },
              { "id": "CARD.BALL_LIGHTNING", "floor_added_to_deck": 2 }
            ],
            "relics": [
              { "id": "RELIC.CRACKED_CORE", "floor_added_to_deck": 1 },
              { "id": "RELIC.DOWSING_ROD", "floor_added_to_deck": 1 },
              { "id": "RELIC.KUNAI" },
              { "id": "RELIC.KUNAI", "floor_added_to_deck": 7 }
            ]
          }]
        }
        """);

        Assert.Equal(["CRACKED_CORE", "DOWSING_ROD", "KUNAI"], run.PickedRelics);
        Assert.Equal(["BALL_LIGHTNING"], run.PickedCards);
    }

    [Fact]
    public void Old_solo_history_recovers_removals_without_ids_only_from_unambiguous_floors()
    {
        var run = Parse("""
        {
          "players": [{ "character": "CHARACTER.DEFECT" }],
          "map_point_history": [[
            { "player_stats": [{ "relics_removed": [null, {}, "RELIC.CRACKED_CORE"] }] },
            { "player_stats": [{ "relics_removed": ["RELIC.KUNAI"] }, {}] }
          ]]
        }
        """);

        Assert.Equal(["CRACKED_CORE"], run.PickedRelics);
    }

    [Fact]
    public void A_swapped_starter_counts_in_the_record_alongside_runs_that_kept_it()
    {
        var win = Parse("""
        {
          "win": true,
          "players": [{ "id": 1, "relics": [{ "id": "RELIC.CURSED_PEARL", "floor_added_to_deck": 1 }] }],
          "map_point_history": [[{ "player_stats": [{
            "player_id": 1,
            "relics_removed": ["RELIC.BURNING_BLOOD", "RELIC.CURSED_PEARL"],
            "relic_choices": [{ "choice": "RELIC.NEW_LEAF", "was_picked": false }]
          }] }]]
        }
        """);
        var loss = Parse("""
        { "players": [{ "relics": [{ "id": "RELIC.BURNING_BLOOD", "floor_added_to_deck": 1 }] }] }
        """, "1785189462.run");

        var relics = WinrateReport.Build([win, loss]).Relics;
        Assert.Equal(2, relics.Count);
        Assert.Equal(new Tally(2, 1), relics.Single(row => row.Id == "BURNING_BLOOD").Tally);
        Assert.Equal(new Tally(1, 1), relics.Single(row => row.Id == "CURSED_PEARL").Tally);
    }

    [Fact]
    public void A_card_the_game_renamed_is_read_under_its_new_id()
    {
        // 0.114 renamed Rapid Shot to Twin Shot and migrates the id only in memory, so a
        // file written on 0.113 still says RAPID_SHOT.
        const string json = """
        {
          "start_time": 1785189461,
          "win": true,
          "players": [{
            "character": "CHARACTER.FOOL",
            "deck": [
              { "id": "CARD.RAPID_SHOT", "floor_added_to_deck": 3 },
              { "id": "CARD.TWIN_SHOT", "floor_added_to_deck": 7 },
              { "id": "CARD.SCARE", "floor_added_to_deck": 4 }
            ]
          }],
          "map_point_history": []
        }
        """;

        Assert.Equal(["TWIN_SHOT", "SIDESTEP"], Parse(json).PickedCards);
    }
}
