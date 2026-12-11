# Winrate Tracker — repository instructions

This repository is one Slay the Spire 2 mod. These instructions apply throughout it.
A more specific `AGENTS.md` may add to or override them for its directory.

`docs/sts2-modding.md` describes how the game's mod loader, manifest, and Steam Workshop
pipeline work. Those are platform facts. This file is how I want the work done.

## This mod

| | |
| --- | --- |
| Mod id | `WinrateTracker` |
| Display name | Winrate Tracker |
| Installs to | `<game>/mods/WinrateTracker/` |
| Manifest | `WinrateTracker.json` |
| Version is also printed in | `WinrateTrackerCode/MainFile.cs` |
| Gameplay | Informational only; `affects_gameplay` is `false` |
| Dependencies | None yet |

### What it does

Adds a **Win Rates** tile to the Compendium bottom row, opening a three-tab screen —
Overview, Splits, Characters — over the player's own run history, narrowed by a filter
row (ascension, character, time window). One setting lives in Settings → Mod Settings.

### How it is built, and why

- **Run outcomes are read, not observed.** The game writes a `.run` file per finished run
  under the profile's `saves/history`. `RunArchive` reads that directory directly rather
  than hooking run-end, so runs from before the mod was installed count and there is no
  state of our own to keep in sync. It also means nothing is persisted: there is no mod
  save file, and none is wanted.
- **The files are parsed by hand, not through `SaveManager.LoadRunHistory`.** That path
  runs save migrations and deserializes the whole run — deck, relics, every per-floor
  stat block — to answer a question that needs a dozen scalars. `RunParser` reads the raw
  JSON instead. The archive already spans schema v8 through v12 and the fields it reads have
  been stable across all of them. What the parser skips with the migrations is the game's
  card renames, which never reach the file on disk; `RunParser.RenamedIds` applies them
  (0.114 renamed `CARD.RAPID_SHOT` to `CARD.TWIN_SHOT`). The mod API that 0.115 added,
  `ModHelper.GetRunHistoryNames`/`LoadRunHistory`, is that same `SaveManager` path and
  exists only on 0.115, so it changes none of this.
- **Blitz runs are not counted.** Game 0.113 added a Blitz mode: a handful of rooms per
  act and an ascension ladder of its own, so its runs would file a different game's
  results under the same ascension numbers. `RunFilter.Counts` drops them from the whole
  archive — reports, streaks, and the ascension and character lists — the way a rule about
  what counts as a run should be applied. Daily and custom runs are still counted, as they
  always have been. The game's own Statistics differ here: it has never counted daily or
  custom runs, and from 0.115 its per-character record, streaks and fastest win count only
  standard solo runs (no Blitz, Dread or co-op), on top of the mixed totals it carried over
  from before. This mod's figures were not changed to match; that is an open decision, not
  an oversight.
- **Dread runs are a rung of their own, above A10.** Dread is one fixed difficulty, so
  `RunRecord.Level` files it at `DreadLevel` whatever ascension number the file carries.
  The ascension filter, the ascension list, and the open-on-the-highest default all read
  `Level`. So Dread shows as its own entry, a numbered ascension never includes it, and a
  player who has played Dread opens on it.
- **One build serves every game version the manifest admits** — 0.111, 0.113, 0.114 and
  0.115. As of 2026-12-11 that is both branches: main is 0.111.1 and the beta is 0.115.0. Where
  builds differ, the call goes through `GameCompat` by name and takes whichever
  form the running game has; never call a member that differs between them directly. A
  direct call compiles against whichever `sts2.dll` is installed and then throws
  `MissingMethodException` on the other build, when the runtime compiles the *calling*
  method — so the whole method fails, and Godot logs it and carries on. The one known
  difference: `NHotkeyManager.Push/RemoveHotkeyReleasedBinding` (0.113 added a trailing
  `long sequence = 0` to Push and made Remove return it; 0.114 added a `Node owner` after
  the hotkey), which `ComboBox` and `ModalPanel` use to take Escape/B while open.
  `GameCompat` takes the owner and fills arguments by type; both pass their backdrop, the
  same node to Push and Remove, because on 0.114 a binding fires only while its owner is
  showing and Remove matches on owner and action. 0.115 changed nothing the mod uses: the
  build against it references exactly the `sts2` members the 0.114 build did. See
  `docs/development.md` for how to check the next game update.
- **The screen is a second instance of the native Statistics screen**, contents replaced.
  It has to be a real `NSubmenu` to go on the submenu stack, and a mod assembly cannot
  declare one — a subclass of a Godot script type needs a registered script, which only
  the game's own scenes have. Borrowing the scene also inherits its back button, Escape
  and controller dismissal, scroll gradient, scrollbar, and scroll-follows-focus.
- **Anything game-independent lives in its own file** and is linked into
  `WinrateTracker.Tests`: `RunRecord`, `RunParser`, `RunFilter`, `WinrateReport`,
  `Format`, `ReportTables`. `ReportTables` decides the exact text of every cell, so the
  whole screen's contents are assertable without launching the game. Keep it that way —
  when adding a table, add it there, not in the renderer.

- **Nothing may be wider than the content column.** The column sits in a container that
  grows rather than clips, so one row too wide takes the whole tab off the right edge
  (seen with nine characters, three of them modded). The column is 1420 at 16:9 but 1180
  on a 4:3 display, where the game draws in a 1680-wide frame. Anything with one entry per
  character wraps or splits to fit: Home's chips and stat boxes wrap into even rows, a table
  too wide splits into stacked parts that repeat its first column, and a side-by-side pair
  stacks. The arithmetic is `LayoutFit`, tested; the renderers measure with the real fonts
  and are handed the width by `WinrateScreen`, which refits on a window resize.
- **Modded characters are named by their mod.** A modded id carries the mod's prefix
  (`CHARACTER.CHEFB-CHEF_B`). `GameData.CharacterName` asks the game's `characters` text
  table for the title when the mod is loaded and falls back to the id without the prefix
  (`Chef B`). The game's own characters keep their short names (`Ironclad`), which the filter
  and `ArtKey` rely on. A modded character has no icon; every icon slot is reserved anyway.

- **Every stretch of runs is a `PeriodRow`** — a month, a patch, a 10-run block, a 50-run
  block. One shape means one table builder, one graph, and no chance of the four
  disagreeing about what a cumulative rate is. Add a new way of cutting the archive by
  producing `PeriodRow`s, not by writing another table.

Settled decisions worth not relitigating:

- **Player mode is a compact SP/MP/All filter, defaulting to SP.** It applies to the
  entire report, including streaks. Multiplayer character and pick data must come from
  the local player's saved ID, never an arbitrary teammate. Each run counts once.
- **An abandoned run counts as a loss.** Quitting a run you were losing is not a different
  outcome from losing it. The one exception is a floor-1 abandon, which is a reroll; the
  mod setting drops those and is on by default. It is a setting rather than a filter-row
  control because what counts as a run should not change between two glances at a table.
- **Blocks are anchored at the oldest run**, not the newest, so a block always covers the
  same ten runs and the cumulative column means something.
- **The time window is measured back from the newest run**, not from the clock, so it does
  not empty itself while the game sits open and the same archive always reads the same.
- **Patches group by minor version.** A patch and its hotfixes are the same balance, and
  splitting them makes two small samples out of one useful one. Sort by the parsed
  numbers — `v0.98` sorts after `v0.100` as text.

### Surfaces to audit

Any directional change must be applied across all of these.

- The Compendium tile (`CompendiumTilePatch`) — label, icon, tint, focus neighbours.
- The filter row (`FilterBar`) — player mode, ascension, character, time window, and summary.
- All three tabs (`ReportTables`) — a wording, rounding, or column change belongs in every
  table it applies to, not just the one that was reported. Records read `13-37 (26%)`
  wherever a record appears.
- The graph popup (`GraphPopup`) — it must stay closable by both its button and a click
  outside.
- The mod setting (`ModSettingsPatch`, `WinrateSettings`).
- The empty and loading states (`WinrateScreen.EmptyMessage`, `SummaryText`).

### Verifying before it reaches the game

Three failures in this mod's history were invisible to the compiler and to `PatchAll`,
and only showed up as a screen that silently did nothing. Check all three offline:

1. **Harmony targets and reflected field names** — a `MetadataLoadContext` pass over
   `sts2.dll`. `PatchAll` throws on a missing method but nothing catches a bad field name.
2. **Scene casts** — a scene's *root* must carry the script you are casting to.
   `screens/paginator` does not, and `SceneHelper.Instantiate<NPaginator>` on it throws.
   Check the scripted *children* too: `Node.GetParent<T>()` is a hard cast, and
   the paginator's arrow script does exactly that on its parent.
3. **The log** — `%APPDATA%\SlayTheSpire2\logs\godot.log`. Godot catches exceptions thrown
   inside signal handlers and `_Ready`, logs them, and carries on, so a broken screen
   reports nothing on screen and everything in there.

## Mod UI: match the game

Treat the game's existing UI as the design system for this mod.

- Prefer duplicating or instantiating native game scenes, controls, textures,
  frames, hover tips, labels, buttons, selection outlines, and animations.
- Use the game's `MegaLabel`/`MegaRichTextLabel` fonts and theme values. Do not
  introduce generic Godot controls, arbitrary fonts, improvised colors, or
  custom panel styling when an equivalent game element exists.
- Before creating a UI element, inspect the installed game/decompiled source
  and find the closest native screen or widget to use as the reference.
- Preserve native interaction behavior: hover animation, click handling,
  focus behavior, tooltips, dismissal, input capture, and selection feedback.
- If a native element is duplicated outside its original container, reset all
  inherited anchors, offsets, scale, rotation, minimum size, and mouse filters,
  then explicitly center its label after it has a real layout size.
- Selection state must be visually unmistakable and should reuse the relevant
  native selection outline or reticle. Do not layer multiple independent
  selection indicators.
- Prefer native hover tips for contextual details instead of persistent tiny
  overlays. Persistent information belongs in the screen's native information
  strip or another established game surface.

UI work is not complete until it has been inspected in-game at the target
resolution and checked for overlap, centering, clipping, input leakage, hover
behavior, and consistency with adjacent native UI.

## Dense information: use structure and alignment

When presenting several related values, optimize for scanning.

- Prefer tables or explicit columns over prose-like runs of labels and values.
- Keep row labels left-aligned and numeric values right-aligned.
- Give numeric columns enough fixed or proportional width that values line up
  against the right side of their containing panel.
- Center controls within their rows and center text within button bounds.
- Use concise visible labels when space is limited and put the longer
  explanation in a native tooltip.
- Avoid placing important text over detailed card art. Use native dark
  backgrounds, information strips, or tooltip frames for legibility.

## Directional changes apply across the whole mod

A product or visual direction is a mod-wide rule unless the request explicitly
limits it to one screen.

Do not fix only the screenshot or screen where the inconsistency was reported.
Search for every implementation of the old wording, style, calculation, or
interaction and update or intentionally exempt each one. Keep shared behavior
in shared helpers where practical so screens cannot silently diverge.

For every directional change, audit all equivalent surfaces of this mod — see
**Surfaces to audit** above — including buttons, labels, selection state, hover
tips, persistent overlays, bottom information text, empty states, and
keyboard/controller dismissal.

## Version, verification, and GitHub

Every new mod version must be committed and pushed to this repository during the
same task.

1. Keep the manifest version and any displayed/logged version in sync.
2. Update user-facing documentation when behavior or controls change.
3. Build the mod and run its test suite before committing.
4. Check `git diff --check` and review the complete scoped diff.
5. Commit only the intended project files; preserve unrelated and untracked
   user files.
6. Push the active branch to GitHub and report the commit hash.

Do not describe a version as complete if it exists only in the working tree.
A local game deployment is separate from a GitHub release. Always deploy a
verified mod build when the game is not running, even if the user did not
separately request deployment. Verify the installed manifest and DLL after
copying. If the game is running, do not terminate it to replace a locked DLL;
report that deployment is pending instead.

## Steam Workshop

The `workshop/` directory is this mod's uploader workspace. See
`docs/sts2-modding.md` for what each file means.

- Never change the manifest `id` once the mod has been published. It is the
  Workshop item's identity, the install folder name, and the DLL filename.
- `workshop/mod_id.txt` is created by the uploader on the first publish and must
  be committed. Losing it orphans the published item and the next upload creates
  a duplicate.
- Stage uploads with `scripts/package-workshop.ps1`. It rebuilds Release and
  populates `workshop/content/`. Do not hand-copy files, and do not ship the
  `.pdb`.
- Fill in `changeNote` in `workshop/workshop.json` before every update; it is
  the changelog subscribers see.
- Bump the manifest version and push to GitHub before uploading, so the
  published version always corresponds to a commit.
- Keep the item open to every branch the manifest can load on. Since main reached 0.111.1
  (2026-11-18) that is main and the beta alike, so the item's supported branch range has
  no minimum and no maximum, which is what a new upload gets by default. Steam attaches
  the range to each item version on its change notes page; if main ever falls below
  `min_game_version` again, set the minimum to `public-beta` there after every upload.
  Never set `minBranch`/`maxBranch` in `workshop.json` (see `docs/sts2-modding.md`). The
  Workshop description says the same: "works on both the main branch ... and the beta branch".
