# Winrate Tracker

A Slay the Spire 2 mod that reads your own run history and reports how often you actually
win — over time, and split by month, by patch, by run block, and by character.

It adds a **Win Rates** tile to the Compendium, beside Statistics and Run History.

![Home](images/01-HomeScreen.png)

## What it does

Five tabs — a **Home** with your record, streaks and a rolling win rate; **Splits**,
which cuts the same archive up several ways and will graph any of them; **Characters**,
per character and over recent runs; and **Cards** and **Relics**, ranking everything you
have picked up by how often the runs that took it went on to win. A filter row narrows the
whole screen by ascension, character, and time window, and the pick tabs add a minimum and
a rarity of their own.

On **Relics**, **Starter** includes Neow's gifts and each character's initial relic.
**Ancient** includes rewards from Acts 2 and 3, including Orobas's starter upgrades.
The portrait beside a gift's category shows who offered it. Each relic counts once per
run, even if you traded it away or used it up. **Cards** still excludes the starting deck.

The numbers come from the `.run` files the game already writes for every finished run, so
nothing needs enabling first and runs from before you installed the mod are included.
Blitz runs are left out: Blitz is a shorter game with its own ascension ladder, and its
results would muddy the win rate at every ascension they share a number with.
Dread runs are counted as their own entry in the ascension list, above A10, and the screen
opens on Dread once you have played it.
Reading them happens off the main thread and is cached, so the screen opens without a
stutter.

Everything works with mouse and keyboard or with a gamepad.

## Installing

Subscribe on the [Steam Workshop][workshop]. Requires Slay the Spire 2 v0.111 or newer,
which covers both the main branch (v0.111.1) and the beta branch (v0.115.0).

## Building

See [docs/development.md](docs/development.md).

## Licence

MIT — see [LICENSE](LICENSE).

That covers this mod's own source. It does not cover Slay the Spire 2, which is the
property of Mega Crit. The mod compiles against the game's assemblies and loads the game's
own scenes and textures at runtime from the player's installed copy; none of that is
redistributed here.

[workshop]: https://steamcommunity.com/sharedfiles/filedetails/?id=3775014144
