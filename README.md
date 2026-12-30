# Wife's Bedroom — Partner Customizer Mod

An in-game tabbed overlay menu that lets you manually override random partner generation in **Wife's Bedroom** — including rare archetypes, sprites, body sizes, HSV colors, name, personality, voice pitch, and stats.

Every option defaults to **Auto / Random / Off**, so you can lock only the parameters you want and keep normal randomization for the rest.

> **No game files included.** This repository distributes only the `Install_PartnerCustomizer.csx` patch script for UndertaleModTool — no copyrighted assets or modified `data.win` files.

## Compatibility

| Item | Tested Version |
| :--- | :--- |
| **Game** | Wife's Bedroom `v1.5.0.10` (Steam Build ID: `26526707` / GM `2024.14`, updated Dec 30, 2026) |
| **Mod** | `v1.0` |
| **Installer Tool** | [UndertaleModTool](https://github.com/UnderminersTeam/UndertaleModTool/releases) Windows GUI `v0.9.2.0` (or compatible) |

## Features

The mod adds a lightweight overlay inside `oFutaMatingPress` (`Create_0` and `Draw_0`) with five tabs:

- **Look:** Rare mode (`Auto`, `Off`, `Any`, or force a specific type: `Devil`, `Slime`, `Android`, `Furry`, `Alien`, `Clown`, `Bunny`, `Priestess`), plus manual selection for `Body`, `Hair`, `Face`, `Mouth`, `Bangs`, and `Ears` using short sprite names. Detects optional `sFutaMatingPress7` / `sFutaPortrait7` sprites if present in `data.win`.
- **Body:** Adjust `Boobs` (`0.70–1.40`), `Alt Boobs` (`Auto`, `Default`, `Alt 0–2`), `Lactate` (`Auto`, `Off`, `On`), `Ass` (`0.70–1.40`), `Dick Len` (`0.70–1.50`), `Dick Wid` (`0.70–1.50`), and `Balls` (`0.70–1.50`). Includes an optional **Exceed limits** toggle that removes size clamps and prevents pill effects from clamping custom sizes back.
- **Skin:** Toggle custom HSV colors (`0–255`) for `Skin` and `Hair` with live color preview swatches.
- **Cum:** Toggle custom HSV colors (`0–255`) for `Cum` and `Condom` with live color preview swatches.
- **Stat:** Pick `Name` (from `names.json`), `Persona` (`NORMAL`, `TOMBOY`, `BRATTY`, `SUBMISSIVE`, `SLIME`, `ANDROID`, `CLOWN`, `BUNNY GIRL`, `PRIESTESS`, `ALIEN`), `Pitch` (`0.50–1.50`), `Max Loads` (`1–99`), `RPG Bonus` (`+0` to `+20`), `Intro` line mode (`Auto` / `Off` / `Always`), and startup custom character roll (`StartCust`).

Changes preview immediately in-game, and base stats (`base_*`) are kept in sync so pill effects scale from your values. Original debug hotkeys (`1–8` / `Numpad 0`) remain untouched.

## Controls

| Key | Action |
| :--- | :--- |
| `Tab` | Open / close menu |
| `Q` / `E` | Switch tab (`Look` / `Body` / `Skin` / `Cum` / `Stat`) |
| `Up` / `Down` | Move cursor between rows |
| `Left` / `Right` | Change selected value |
| `Shift + Left / Right` | Fast step while editing (`0.10` for sizes/pitch, `0.50` when **Exceed limits** is ON, `15` for HSV, `5` for integers) |
| `R` | Reset current row to `Auto` / `Random` / `Off` |
| `F3` | Re-roll partner keeping all locked overrides |

## Installation

1. Download the latest Windows GUI release of [UndertaleModTool](https://github.com/UnderminersTeam/UndertaleModTool/releases) (`v0.9.2.0` or compatible) and extract it.
2. Download `Install_PartnerCustomizer.csx` from the [Releases](https://github.com/TeaModer/wifes-bedroom-partner-customizer/releases) page (if downloading the `.zip` archive, extract it first).
3. Launch `UndertaleModTool.exe` and open **File → Open → `data.win`** from your game folder (`C:\Program Files (x86)\Steam\steamapps\common\Wife's Bedroom` by default, or right-click **Wife's Bedroom** in Steam → **Manage → Browse local files**).
4. Run **Scripts → Run other script...** and select `Install_PartnerCustomizer.csx`.
5. Confirm the prompt. The script creates a `data.win.bak` backup if one does not exist yet (existing backups are left untouched), patches `Create_0` and `Draw_0`, and compiles the changes.
6. Click **File → Save**, launch **Wife's Bedroom**, and press `Tab` in-game.

## How the Installer Handles Updates & Safety

- **Anchor-based patching:** Matches code snippets instead of line numbers, so it usually keeps working across minor updates.
- **Safe abort:** If a major patch changes target code and an anchor is missing or ambiguous, the script stops and leaves `data.win` unchanged.
- **Duplicate-install guard:** Detects an existing installation (`global.mod_menu_open` or the mod marker comment) to prevent patching the same file twice.
- **Reinstalling cleanly:** Restore `data.win.bak` (or verify integrity in Steam) before running a newer version of the script.

## Uninstall

Replace `data.win` in the game folder with `data.win.bak`, or run **Verify integrity of game files** in Steam.

## Notes & Warnings

- **Exceed limits:** Enabling this removes all size bounds, allowing values above normal caps, `0`, or negative multipliers. Zero or negative values can break orgasm pump calculations (`orgasm_pumps_max`), while very large multipliers can inflate `rpg_enemy_level` or push particle spawn positions off-screen.
- **Rare vs. Body priority:** Selecting a specific sprite under **Look → Body** disables random/forced rare rolls until you reset `Body` back to `Random` (`R`).
- **Game updates:** Steam updates typically overwrite `data.win` when that file changes, so you may need to re-run the script after a patch.
