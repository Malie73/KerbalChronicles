# Kerbal Chronicles

*Every flight is a chapter. Every Kerbal has a story.*

You remember your first Mun landing. Do you remember who was on board? What the ship was called? Which day it was?

**Kerbal Chronicles remembers.** It turns your save into the history of your space program: every flight on one timeline, a plaque for every mission, and a Hall of Fame for the Kerbals who got there first. All of it right inside the Space Center, one key press away.

![Kerbal Chronicles with Final Frontier, Historian Expanded and KerbalTalk](docs/full-setup.png)

*An example career with all three optional mods. On its own, the mod looks like the next picture.*

## Your whole program at a glance

Every flight is an arc on the timeline. Small hops stay small, distant worlds rise high, and stars mark the big moments. Scroll to zoom in on those chaotic first days, drag to travel through time, click an arc to open its plaque.

![Timeline and plaque without any other mods](docs/timeline.png)

## A plaque for every mission

Crew, duration, landings, experiments, and every first achieved on that flight. Name the flight, give it a subtitle, make it yours.

**Your screenshots find their own way.** Just press the normal KSP screenshot key while you fly. The chronicle notices each picture and hangs it on the plaque of that flight. The latest one is shown first, and you can flip through the others and pick your favourite at any time.

**No screenshot? The plaque paints its own scene.** An evening sky over Kerbin, the mint green hills of Minmus, a landing under the hazy sky of Duna, or Jool looming above one of its moons. It looks at the real world you visited, so it works with planet packs too.

![Painted scenes](docs/scenes.png)

## The Hall of Fame

Who was first in space? Who planted the first flag on Minmus? Who has the most flight hours? It is all on the wall, and new firsts glow gold on your next visit.

![Hall of Fame](docs/hall-of-fame.png)

## It wears your colours

The chronicle looks at your agency flag and takes on its strongest colour, from the banner down to the smallest icon. Fly a blue flag and you get a blue chronicle. Your program, your look.

![Colours taken from the agency flag](docs/colours.png)

## And also

- **It writes itself.** New flights are recorded automatically. You just fly.
- **It understands reverts.** Reverted launches do not clutter your history.
- **It works with running careers.** The firsts KSP has already tracked are there from the start.
- **It leaves your save alone.** The chronicle is stored separately, your save file is never changed.
- **It speaks English and German,** switchable in the window. Another language only needs a text file.
- **It fits your screen.** Resize the window with one click.

## Optional mods

Kerbal Chronicles works on its own. These mods add more to it, and without them their sections simply do not appear.

- **Final Frontier (highly recommended):** real ribbons on the plaques and in the Hall of Fame, past crewed flights filled in, and a ranking of completed contracts.
- **Historian Expanded (recommended):** puts captions and your logo on your screenshots. The chronicle picks them up like any other screenshot, so your plaques get captioned photos.
- **KerbalTalk (not released yet):** quotes from the radio chatter of each flight.

![Hall of Fame with all optional mods](docs/full-setup-hall.png)

## Installation

Copy `GameData/KerbalChronicles` into your KSP `GameData` folder.

Open it in the Space Center with the toolbar button or **Alt + M**.

## Tested on

| System | KSP version | Status |
|---|---|---|
| Linux, native | 1.12.5 | works |
| Linux, Windows version via Proton | 1.12.5 | works |
| Linux, Windows version via Proton | KSP Retooled 1.13 | works |
| Windows | any | **not tested**, no Windows machine around here |
| macOS | any | **not tested** |

It should run on Windows, since the Windows version works via Proton. If you try it there, please let me know how it goes.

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
