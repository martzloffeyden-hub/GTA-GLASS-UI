<p align="center"><img src="docs/media/banner.png" alt="Glass UI Kit - Reusable liquid-glass in-game UI kit for ScriptHookVDotNet mods" width="100%"></p>

<p align="center">
  <a href="https://github.com/martzloffeyden-hub/GTA-GLASS-UI/releases/latest"><img alt="download" src="https://img.shields.io/badge/download-v1.0.0-FFC24D?style=for-the-badge&labelColor=0B1220"></a>
  <a href="#status"><img alt="status" src="https://img.shields.io/badge/status-loaded%20in%20game-FFC24D?style=for-the-badge&labelColor=0B1220"></a>
  <img alt="tests" src="https://img.shields.io/badge/tests-16%20checks-7CFFB2?style=for-the-badge&labelColor=0B1220">
  <img alt="warnings" src="https://img.shields.io/badge/warnings-0-7CFFB2?style=for-the-badge&labelColor=0B1220">
  <img alt="GTA V" src="https://img.shields.io/badge/GTA%20V-Legacy-E8F1FF?style=for-the-badge&labelColor=0B1220">
  <a href="#compatibility"><img alt="Enhanced" src="https://img.shields.io/badge/Enhanced-compiles-00D2E6?style=for-the-badge&labelColor=0B1220"></a>
  <a href="LICENSE"><img alt="license" src="https://img.shields.io/badge/license-MIT-E8F1FF?style=for-the-badge&labelColor=0B1220"></a>
</p>

<p align="center">
  <a href="https://github.com/martzloffeyden-hub/GTA-GLASS-UI/releases/latest"><b>Download</b></a> &nbsp;·&nbsp; <a href="#install">Install</a> &nbsp;·&nbsp; <a href="#configuration">Configuration</a> &nbsp;·&nbsp; <a href="docs/ARCHITECTURE.md">Architecture</a> &nbsp;·&nbsp; <a href="https://github.com/martzloffeyden-hub/LOS-SANTOS-ATELIER">Workshop mods in Los Santos Atelier</a>
</p>

---

**Glass UI Kit** · A developer kit for drawing a polished glass interface in GTA V story mode: a widget painter and text layout engine built on textured sprites, an in-game backend for ScriptHookVDotNet, an asset generator that builds the textures on your machine, and an offline renderer to preview screens as PNG.

## Highlights

- Panels, cards, pills, chips, badges, progress bars and key hints as 9-slice and 3-slice textured sprites
- Exact text layout (measure, wrap, ellipsis) from generated glyph textures drawn above the game HUD
- Backend interface: the same widget code runs in game and in an offline GDI+ preview
- Stays inside ScriptHookV limits: 64 instances per texture per frame, no texture unloading
- Textures are generated locally from Windows fonts, never redistributed
- Reduced transparency and global fade for accessibility and animation

## Status

> [!NOTE]
> **Loaded in game, lightly played.** The kit runs inside Backup Dispatch, whose game log (BackupDispatch.log, 2026-11-10 to 2026-11-15) shows five dispatches with the glass interface and no errors; the kit itself has no log of its own. Bug reports from longer sessions are very welcome.

## Install

**1. Script-mod basics** (GTA V Legacy, story mode):

|  | Version |  |
|---|---|---|
| ScriptHookV | matching your game build | [link](http://www.dev-c.com/gtav/scripthookv/) |
| ScriptHookVDotNet 3 | 3.7.0 nightly (built against nightly.188) | [link](https://github.com/scripthookvdotnet/scripthookvdotnet-nightly/releases) |
| Python 3 with Pillow and numpy, and the Windows fonts Segoe UI Variable and Segoe Fluent Icons | to generate the texture kit |  |

**2. [Download Glass UI Kit](https://github.com/martzloffeyden-hub/GTA-GLASS-UI/releases/latest)** (`GTA-GLASS-UI-v1.0.0.zip`), right-click the zip → *Properties* → *Unblock*, then copy its `scripts` folder into your GTA V folder. It adds:

```
GlassUIKit/GlassUI.cs
GlassUIKit/GlassGame.cs
GlassUIKit/make_assets.py
```

**3. Play.** Load story mode: the mod starts on its own.

Uninstall: delete those files (or run `scripts\uninstall.ps1 -GameDir "<GTA V>"` from a clone, which moves them aside). Your existing `.ini` is never overwritten by `scripts\install.ps1`.

> [!WARNING]
> Single-player only. Never load script mods in GTA Online.

## How it works

Glass calls ISpriteBackend.Draw(path, x, y, w, h, tint) in virtual units (720 high). GameBackend draws each sprite with ScriptHookVDotNet CustomSprite, snapped to the real pixel grid; the BitmapBackend in tools/GlassDemo.cs draws the same sprites on a GDI+ bitmap. tools/make_assets.py renders the kit (glass tiles from signed-distance fields, icons and glyph sets from Segoe fonts, and the metrics files that the layout engine reads).

The full design (main loop, engine facts it relies on, decisions and their reasons) is in **[docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)**.

## Configuration

No configuration needed.

## Compatibility

|  |  |
|---|---|
| GTA V Legacy | supported (built and checked against game build 1.0.3889) |
| ScriptHookVDotNet | 3.7.0 nightly (built against nightly.188) |
| GTA V Enhanced | compiles against ScriptHookVDotNet Enhanced 3.9.0; not run in game yet |

Every PC owner of GTA V Enhanced also owns GTA V Legacy (Steam, Epic and Rockstar Launcher list both), which is where the script-mod ecosystem lives.

## Build from source

```powershell
.\scripts\build.ps1 -GameDir "C:\Path\To\Grand Theft Auto V"
.\scripts\install.ps1 -GameDir "C:\Path\To\Grand Theft Auto V"
```

The build uses the .NET Framework 4 compiler that ships with Windows, treats every warning as an error, runs the test benches, checks the script entry points by reflection and writes `build\BUILD_REPORT.txt` with SHA-256 hashes. The game folder is only read, for compile-time references. Add `-ShvdnEnhancedDir <folder>` to probe the API against ScriptHookVDotNet Enhanced.

**Test bench:** 16 automated checks in `tests/GlassTests.cs` - Layout engine: measure, linear scaling, no-break spaces, ellipsis, wrapping, per-frame instance budget, widget widths, icons present (2 pure checks run without the generated kit).

## Limitations

- No pre-built texture kit: it must be generated on Windows with the Segoe fonts
- Draw order is call order; no layering or hit-testing API
- Fixed glyph set (Latin with accents and common symbols)
- Texture-based text costs draw calls; the 64-per-texture budget skips long runs of identical letters

## Roadmap

- A pre-generated icon-only kit that does not depend on Windows fonts
- Optional hit-testing helpers

## Credits

Concept, game design, rules and in-game testing by **[martzloffeyden-hub](https://github.com/martzloffeyden-hub)**. Code, test benches and documentation written with **[Claude](https://www.anthropic.com/claude)** (Anthropic) in Claude Code, as an AI pair-programmer. Decisions that shaped this mod:

- The project owner asked for a polished 'liquid glass' look for the in-game interfaces of several mods and for it to be shared by all of them
- The project owner required that no Microsoft-font glyph PNG is committed, hence the generator run on each user's machine
- The project owner asked for an accessibility option (reduced transparency) and a reduced-motion path in the mods that use it

Part of **[Los Santos Atelier](https://github.com/martzloffeyden-hub/LOS-SANTOS-ATELIER)**, an ecosystem of GTA V mods built by one player and Claude.

## Legal

Glass UI Kit is an independent, non-commercial fan project. It is not affiliated with or endorsed by Rockstar Games or Take-Two Interactive. *Grand Theft Auto* and *GTA V* are trademarks of Take-Two Interactive. This repository contains no game files; the mod uses the game you own at runtime. Code is released under the [MIT License](LICENSE).
