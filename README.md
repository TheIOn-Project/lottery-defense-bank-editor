# Lottery Defense Bank Editor

A recovery and editing tool for the **StarCraft II** arcade map **"Lottery Defense"**,
for players who reinstalled Windows (or lost their save) and want their progress back.

It finds your save automatically, shows everything the map stores, and writes it
back in the game's exact format, so the map loads your edited save without ever
flagging it as tampered.

![The editor](docs/screenshots/main.png)

## What it can do

- **Profile** account XP (with a live rank preview), total score, and stars
- **Difficulty records** best score and tier for every difficulty, with grade previews
- **Stars** per-difficulty Chaos / Perfect / Co-op milestone stars
- **Jewels** the full gacha jewel inventory (shapes, colours, named and Myth jewels, stats)
- **Combat gems** ownership and the equipped gem slots
- **Master / Ultimate runes** the equipped rune loadout (only the slots you have unlocked)
- **Hidden combine recipes** a built-in reference of secret unit combines pulled
  straight from the map's own code, with separate tabs for the 3-player and 4-player maps
- **Full achievement wipe** a one-click recovery for saves another editor bricked
  with an impossible number of stars

Every value is capped to what the game itself allows, so you cannot create items or
numbers that do not exist in-game. Every save writes a **timestamped backup first**,
and the app reproduces the game's exact bank format and anti-tamper signature.

## Hidden combine recipes

A built-in reference of the map's secret unit combines, decoded straight from its
own code, with separate tabs for the 3-player and 4-player maps:

![Hidden combine recipes](docs/screenshots/recipes.png)

## Download and run

1. Grab the latest **`Lottery Defense Bank Editor.exe`** from the
   [Releases](../../releases) page.
2. **Close StarCraft II** (or drop to the main menu) before you save. The game
   rewrites its bank when you leave a match, so an open game will overwrite your edits.
3. Run the app. Windows SmartScreen may warn that it is from an unknown publisher
   (the tool is not code-signed). Click **More info -> Run anyway**. This is expected
   for a small unsigned tool.
4. Make your edits, click **Backup & Save**, then launch the game to confirm.

The release build is self-contained: .NET is bundled, so there is nothing else to
install. It needs the Microsoft Edge WebView2 runtime, which ships with Windows and
Edge on virtually all machines.

## Fixing a bricked or inflated save

If another editor corrupted your save or gave you an impossible number of stars,
open the **3-Player** tab, scroll to **Difficulty Records**, and use the red
**Wipe ALL achievements** button. It zeroes every achievement bit and resets your
Stars total to 0 (a timestamped backup is written first). It takes two clicks to
confirm so it cannot fire by accident.

## How it works

The interesting part is that Lottery Defense, like most SC2 maps, protects its save
banks two ways, and both were reverse-engineered from the map's own trigger code:

- **A SHA-1 signature** over the bank's author handle, player handle, name, and every
  key, which the map checks on load. Reproduce it wrong and the map wipes the save.
  The one subtlety that matters: text-key *values* are excluded from the signature.
- **The STARCODE cipher**, a Vigenere shift over an 89-character alphabet with a short
  checksum, keyed off digits of the player's account handle, used to obfuscate numeric
  stats like XP and score.

The test suite in this repo exercises both algorithms directly.

## Building from source

```
dotnet build StarBank/StarBank.csproj -c Release
dotnet test StarBank.Tests/StarBank.Tests.csproj
```

Self-contained single-file publish:

```
dotnet publish StarBank/StarBank.csproj -c Release -r win-x64 --self-contained true ^
  -p:PublishSingleFile=true -p:IncludeAllContentForSelfExtract=true ^
  -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true
```

> The public test suite here covers the cipher, the signature algorithm, key
> derivation, and the rank ladder with synthetic data. The maintainers keep an
> additional set of ground-truth tests that run against real game-written save
> files privately, since those contain personal save data.

## Disclaimer

This is a fan-made tool, not affiliated with or endorsed by Blizzard Entertainment
or the map's authors. StarCraft II and Lottery Defense are the property of their
respective owners. Edit your own saves responsibly.

## Credits

Built by **[The IOn Project](https://github.com/TheIOn-Project)**. The bank IO layer
and the Lottery Defense save-format decoding are original work; the STARCODE value
cipher is a reimplementation of the community STARCODE library's public algorithm.

Released under the [MIT License](LICENSE).
