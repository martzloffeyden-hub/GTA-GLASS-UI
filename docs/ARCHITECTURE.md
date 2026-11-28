# Glass UI Kit - architecture

## The problem

GTA V draws its own text and HUD below everything a ScriptHookV script can draw, so a custom in-game interface cannot use
the game's text on top of its panels. The kit solves this with one idea: every element is a texture. Panels, chips, icons and
even the letters (glyph PNGs, with measured advances) are sprites drawn in call order with ScriptHookVDotNet's `CustomSprite`.
On top of that the kit gives a coordinate system, a set of "liquid glass" widgets and a text layout engine. It was extracted from
the mods of this ecosystem that draw a glass interface (Backup Dispatch, Crash Evolution V, the Mod Profiles tool uses the same
look with its own painter). This repository is a developer kit, not a mod: you copy the sources into your own SHVDN3 mod.

## Files

| File | Role |
| --- | --- |
| `src/GlassUI.cs` | Pure drawing logic, no game types: `ISpriteBackend`, `GRect`, `GlyphSet`, design tokens `Tok`, the `Glass` widget painter |
| `src/GlassGame.cs` | `GameBackend`: the in-game `ISpriteBackend` over ScriptHookVDotNet `CustomSprite` (the only file that references GTA) |
| `tools/make_assets.py` | Generates the texture kit (glass tiles, icons, three glyph sets and their metrics) |
| `tools/GlassDemo.cs` | Offline renderer: a GDI+ `ISpriteBackend` and a demo screen, writes a PNG |
| `scripts/make-kit.ps1` | Wrapper that builds the kit into a folder of your choice |
| `tests/GlassTests.cs` | Test bench of the layout engine |

## Design

**Virtual units.** The screen is 720 units high and `720 x aspect` wide, whatever the real resolution. `GameBackend.Width` is
`Screen.ScaledWidth`, `Height` is 720. The kit is generated at 2 pixels per unit.

**Backend interface.** `Glass` only calls `ISpriteBackend.Draw(path, x, y, w, h, tint)` and `Exists(path)`. That makes the same widget
code run in game (`GameBackend`) and offline (`BitmapBackend` in `tools/GlassDemo.cs`), which is how the interface is reviewed
without starting GTA V, and how the tests run without a game.

**9-slice and 3-slice.** Panels, cards, pills and fields are cut in nine pieces (corner size from `kit.txt`), chips and bars in three.
`Glass.Nine(style, ...)` draws the corners at their native size and stretches the middle.  Tint is a multiply, so the "solid" textures
carry their gradient inside the PNG (a multiply can only darken).

**Glyph text.** `GlyphSet.Load` reads `glyphs\<set>\metrics.txt` (advance, cell size, number of copies of each letter). `Glass.Text`
draws one sprite per character, `Measure`, `Ellipsize` and `Wrap` use the same advances so layout is exact. Three sets exist: `text`,
`semi` (Semibold) and `display`. The character set covers Latin accents and common punctuation; no-break spaces are drawn as spaces.

**ScriptHookV limits.** A texture cannot be drawn more than 64 times in one frame, so each glyph PNG exists in several copies
(`copies`) and `Glass` counts instances per file; characters beyond the budget are skipped and counted in `SkippedGlyphs` instead of
crashing. ScriptHookV cannot unload a texture either, so `GameBackend` caps images outside the kit (`maxImages`, for thumbnails).

**Pixel snapping.** `GameBackend.BeginFrame()` computes pixels per unit from the real resolution and snaps every sprite, which avoids
seams between 9-slice pieces.

**Accessibility.** `Glass.ReducedTransparency` selects the opaque variants of panels; `Glass.Opacity` is a global fade for open/close
animations; `Glass.Approach` is a frame-rate independent easing helper for animations.

## Widgets

`Panel`, `Card`, `Pill` (tinted highlight), `Field`, `Chip`, `StatusChip` (with a dot), `Progress`, `KeyHint` (`[key] label`), `Badge`
(icon in a tinted glass disc), `Icon`, `CircleGlass`, `CircleSolid`, `Dot`, `Glow`, `Line`, `Text` (alignment and optional max
width), `Wrap`, `Ellipsize`, `Measure`, `LineHeight`. Chips and key hints return their width so rows can be laid out left to right.
Icons available in the generated kit: add, back, bolt, bug, car, carfront, check, chevron, chip, city, clock, close, cube, filter,
flame, folder, globe, grid, headset, heartpulse, info, leaf, library, location, more, moto, open, package, pencil, people, person,
plane, play, power, refresh, robot, search, shield, sparkle, star, starline, warning.

## The texture kit and the fonts

The kit is not in this repository. `tools/make_assets.py` renders it on the user's machine with Python 3, Pillow and numpy: shapes
come from signed-distance fields supersampled 4x, the icons are glyphs of Segoe Fluent Icons, and the letters are rendered from
Segoe UI Variable. Because those PNGs are rasterised from Microsoft fonts they are never committed or redistributed: every user
generates their own copy (`scripts/make-kit.ps1 -Out <folder>`). If you ship a mod that uses the kit, ship a script that runs the
generator, as Backup Dispatch does with `scripts/install-ui.ps1`.

## Use the kit in your own SHVDN mod

1. Copy `src/GlassUI.cs` and `src/GlassGame.cs` into your mod and compile them with it (they need System.Drawing and
   ScriptHookVDotNet3). The namespace is `GlassUI`.
2. Generate the kit and install it next to your script, for example `<GTA V>\scripts\MyModUI`:
   `powershell scripts\make-kit.ps1 -Out "<GTA V>\scripts\MyModUI"`.
3. Create the painter once and draw every frame:

```csharp
using GlassUI;

public class MyHud : GTA.Script
{
    private GameBackend backend;
    private Glass glass;

    public MyHud()
    {
        string kit = System.IO.Path.GetFullPath(@"scripts\MyModUI");
        if (System.IO.File.Exists(System.IO.Path.Combine(kit, "kit.txt")))   // fall back to notifications if the kit is missing
        {
            backend = new GameBackend(kit, 0);   // 0 = no images outside the kit
            glass = new Glass(backend, kit);
        }
        Tick += (s, e) =>
        {
            if (glass == null) return;
            backend.BeginFrame();
            glass.BeginFrame();
            glass.Panel(40f, 40f, 300f, 120f);
            glass.Text("Hello", 60f, 60f, Tok.SizeTitle, Tok.TextPrimary, GFont.Semi);
            glass.Chip("Ready", 60f, 100f, Tok.Green, false);
        };
    }
}
```

   Draw only in `Tick` (textures must be drawn every frame); keep game logic throttled separately.
4. To iterate without GTA, build `tools/GlassDemo.cs` with `src/GlassUI.cs`, point it at the kit folder and look at the PNG, or write
   your own page against `BitmapBackend`.

## About dispatch/

The Glass UI project used the dispatch mod as its test case, and its `dispatch/` folder holds that mod's sources. I did not copy
it here: Backup Dispatch is published on its own (GTA-BACKUP-DISPATCH) with the kit sources in its `src/`, and it is the reference
example of a complete mod built on this kit (dock, label bubble, status capsule, toasts, hotkeys). Duplicating it would only create
two copies that drift apart. `nexus/` (GTA Asset Nexus) is not published.

## Test bench

`tests/GlassTests.cs` runs without GTA. The pure helpers (`Approach`, `GRect`) always run. With the generated kit (set `GLASS_KIT_DIR`, which the
post-build step does when Python and Pillow are present) it also checks text measurement, linear scaling of widths, no-break space
handling, ellipsis fitting, wrapping limited with an ellipsis, the 64-instances-per-texture budget with skipped glyphs counted, the
widget widths and the presence of the icons.

## Limitations

- Needs the texture kit generated on a Windows machine with the Segoe fonts; there is no pre-built kit.
- Draw order is call order: there is no layering API beyond the order of your calls.
- Interactive widgets (hit testing, focus) are not part of the kit: only `GRect.Contains`; input stays in your mod.
- Text is a fixed set of glyphs (Latin with accents and common symbols).
