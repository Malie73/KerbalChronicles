# Kerbal Chronicles

*Every flight is a chapter. Every Kerbal has a story.*

A chronicle of your space program, right inside the Space Center: a timeline of every flight, a plaque for each mission, and a Hall of Fame for your firsts and records.

![Timeline and plaque](docs/timeline.png)

![Hall of Fame](docs/hall-of-fame.png)

## Features

- **Timeline:** every flight is an arc. Click it to open its plaque, scroll to zoom, drag to move.
- **Plaques:** photo, crew, duration, landings, experiments. Name the flight, give it a subtitle, pick your favourite screenshot.
- **Hall of Fame:** who was first in space, on the Mun, or to plant a flag, plus flight counts and hours. New firsts glow gold on your next visit.
- **Your program, your words:** edit the chapter title and slogan in the window.
- **Your colours:** the window takes its colour from your agency flag.
- **English and German**, switchable in the window. More languages only need a text file.

New flights are recorded automatically, including the screenshots you take while flying them.
Existing careers start with the firsts KSP already tracks. Older crewed flights are filled in if Final Frontier is installed.

## Optional mods

Kerbal Chronicles works on its own. These mods add more to it, and without them their sections simply do not appear.

- **Final Frontier (highly recommended):** real ribbons on the plaques and in the Hall of Fame, past crewed flights filled in, and a ranking of completed contracts.
- **KerbalTalk (not released yet):** quotes from the radio chatter of each flight.

## Installation

Copy `GameData/KerbalChronicles` into your KSP `GameData` folder. Tested on KSP 1.12.5 and KSP Retooled 1.13.

Open it in the Space Center with the toolbar button or **Alt + M**.

## Your data

Your save file is never changed. The chronicle is stored in `GameData/KerbalChronicles/PluginData/<your save>/`.
**Keep the `PluginData` folder when you update.**

## Translating

Copy `Localization/en-us.cfg`, rename the inner node to your language code (for example `fr-fr`) and translate the texts. Keep placeholders such as `<<1>>`.

## Building

Set `KSP_DIR` to a KSP 1.12.5 installation and run `bash build.sh` (needs Mono's `mcs`). `bash package.sh` creates the release ZIP. The icons are drawn by `art/icons.py`.
Comments in the source code are in German.

## Credits

- Inspired by *Agency Heritage* for KSP2 Redux. No code or assets were taken from it.
- Made by Missinger, with AI assistance.
- Text set in Noto Sans, SIL Open Font License 1.1 (see `PluginData/LICENSE-Noto-OFL.txt`).

## License

MIT, see `LICENSE`. The bundled font keeps its own license, see Credits.
