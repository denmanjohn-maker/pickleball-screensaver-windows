# Pickleball Screensaver for Windows: porting plan

Source: `denmanjohn-maker/pickleball-screensaver-macos` (about 9,000 lines of Swift in
`PickleballScreensaver/`, plus a 530-line Photos helper app).
Target: `denmanjohn-maker/pickleball-screensaver-windows`.

## 1. What has to change, and what doesn't

| macOS piece | Size | Portability | Windows approach |
|---|---|---|---|
| `RallyEngine.swift`: physics, players, shots, score | 1,444 lines | Pure math (Foundation + `CGFloat`) | Line-by-line translation |
| `MatchProfile`, `AppearanceRotation`, `PickleballDrills`, `Atmosphere` mapping, WMO codes | ~400 lines | Pure logic | Direct translation |
| `PickleballScreensaverView.swift`: camera, court, net, ball, paddles, rail cards, clock, scoreboard | 3,487 lines | CoreGraphics + Core Animation | Rewrite drawing calls against a new 2D API; keep the math and layout |
| `HolidayEffects`, `HolidayCostumes`, `ArtEffects`, `ArtTextures`, `PictureReveal` | ~2,600 lines | CoreGraphics + Core Image | Same as above |
| `RenderCache`, `FrameGovernor`, layer splitting | ~425 lines + parts of the view | Works around CPU-bound CoreGraphics | **Mostly not needed** on a GPU renderer (see section 3) |
| Weather, geocoding, tournaments, Picsum | ~800 lines | `URLSession` | `HttpClient`, same endpoints, still no API keys |
| `ScreenSaverDefaults` settings | spread across 8 structs | macOS-only | JSON file in `%APPDATA%\PickleballScreensaver\` |
| `ConfigureSheet.swift`: Options panel | 589 lines | AppKit | WinForms dialog opened with `/c` |
| `ScreenSaverView` host | — | macOS-only | `.scr` executable handling `/s`, `/p`, `/c` |
| Photos helper app + `PhotosBridge` | ~690 lines | Exists only because of macOS sandbox and privacy rules | **Drop.** Windows has no sandbox here; Picture Reveal reads a chosen folder directly (Pictures, OneDrive, etc.) |
| `.pkg` installer, notarization, DMG | — | macOS-only | Inno Setup installer + code signing (section 6) |
| Assets: `paddle.png`, `background.png`, `drills.json`, Monoton font, icon SVGs | — | Portable | Copy them, noting the source commit |

## 2. Stack: C# / .NET 10 + SkiaSharp

- **SkiaSharp** (Google's Skia, the engine inside Chrome) has a 2D API close to CoreGraphics:
  paths, gradients, blur filters, blend modes, and text with custom fonts. It also takes **3x3
  perspective matrices directly**, which replaces both Core Image's warp and Core Animation's
  `quadTransform` for Picture Reveal.
- **GPU rendering** through `SKGLControl` (OpenGL/ANGLE), with a CPU fallback for the small
  preview in Screen Saver Settings.
- **Swift translates naturally to C#**: structs, enums, classes and closures map closely, so the
  engine port can follow the original line by line.
- **The renderer also runs on Linux.** SkiaSharp has Linux native builds, so the engine, the
  renderer and a PNG preview tool can be built and screenshot-tested in CI and in cloud sessions
  without Windows. Only the thin `.scr` shell needs Windows.
- **Distribution**: a self-contained single-file publish renamed to `.scr`, for x64 and ARM64.
  Trimming or NativeAOT can bring the size down later.
- .NET 10 is the current long-term-support release (supported to November 2028; .NET 8's
  support ended in November 2026).
- Fits a Microsoft toolchain (Visual Studio/Rider, Azure DevOps or GitHub Actions, Azure signing).

Alternatives considered:
- **C++ / Direct2D**: smallest and fastest binary, but roughly twice the effort and no Linux preview path.
- **Rust (tiny-skia/wgpu)**: good result, but a steeper port and fewer ready-made Windows UI pieces.
- **Electron / web canvas**: too heavy for a screensaver (memory, startup, battery).

## 3. Architecture

```
PickleballScreensaver.slnx
├─ src/Pickleball.Core/          net10.0      engine, settings model, drills, rotation, atmosphere
│                                             (no graphics, no Windows)
├─ src/Pickleball.Render/        net10.0      SkiaSharp renderer: camera, court, themes, effects,
│                                             rail cards, providers (HttpClient)
├─ src/Pickleball.Screensaver/   net10.0-windows  .scr host: /s /p /c, multi-monitor windows,
│                                                 input-to-exit, WinForms Options dialog
├─ tools/Pickleball.Preview/     net10.0      headless PNG renderer: the counterpart of
│                                             scripts/preview (--seed, --appearance, --frame, --bench)
├─ tests/Pickleball.Core.Tests/  xUnit        port of scripts/tests/main.swift's engine checks
├─ tests/Pickleball.Render.Tests/ xUnit       art and effects checks, frame snapshots
├─ assets/                       copied from the macOS repo
└─ installer/                    Inno Setup script
```

Simplifications a GPU allows:
- Draw the whole frame each tick on the GPU. Cache only what is truly static (background, court
  surface, paddle sprites, costumes) as `SKImage`/`SKPicture`, keyed by projection, as the
  macOS slots are.
- No Core Animation layer split, no background-queue preparation pipeline, and no
  `FrameGovernor` at first. Add a resolution governor only if 4K benchmarks show a need.
- Shadows and glows can use live blur filters on the GPU instead of pre-blurred sprites.

Keep from the macOS design:
- The fixed 120 Hz simulation substeps, `frameEvents`, and "drawing never advances gameplay".
- A separate SplitMix64 RNG per effects system (rally RNG vs. holiday RNG).
- A seeded, fixed-date, fixed-locale mode for reproducible frames.

## 4. Windows screensaver specifics

- **Command line**: `/s` full screen; `/p <HWND>` draws into the preview box in Screen Saver
  Settings as a child window; `/c[:HWND]` opens Options; no argument opens Options too.
- **Multiple monitors**: one borderless topmost window per monitor, each with its own rally, as
  macOS gives each display its own view.
- **Exit** on a key press, mouse click or mouse movement past a small threshold. Hide the cursor.
- **DPI**: per-monitor DPI awareness v2; render at native pixels.
- **Reduce motion**: map to Windows' "Animation effects" setting (`SPI_GETCLIENTAREAANIMATION`).
- **Settings**: `%APPDATA%\PickleballScreensaver\settings.json`, using the same keys and values
  as the macOS defaults (`Theme`, `GameFormat`, ...) so the documentation stays shared.
- **Install location**: put the `.scr` in `Program Files` and point
  `HKCU\Control Panel\Desktop\SCRNSAVE.EXE` at it (with "Set as screensaver" in the installer),
  or copy it to `System32` for the classic picker list. The installer should do both.

## 5. Phases

Each phase ends with a merged pull request and green CI.

**Phase 0: scaffold (1-2 sessions)** (done)
Solution layout, `.gitignore`, license, README, CI on `windows-latest` and `ubuntu-latest`.
A `.scr` that handles `/s`, `/p` and `/c`, opens a black window per monitor and exits on input.

**Phase 1: engine (2-3 sessions)**
Port `RallyEngine`, `MatchProfile`/`RallyTuning`, `SeededGenerator`, `AppearanceRotation`,
drills. Port the statistical checks from `scripts/tests/main.swift` (rally lengths, dink share,
profile differences, kitchen rules). A `--sim-only --stats` preview mode compares distributions
with the Swift harness's output for the same seeds.

**Phase 2: Classic look (3-4 sessions)**
Camera and projection, court, lines, net, ball, shadow, trail, paddle sprites, scoreboard, Monoton
clock, the minute spin and lob zoom. The preview tool renders 1920x1080 frames to compare
side by side with `scripts/preview/appearance-frames.sh` output from the macOS repo.

**Phase 3: rail and settings (2-3 sessions)**
Weather, tournaments and drill cards; the providers with their throttling; geocoding Look Up;
`settings.json`; the WinForms Options dialog. At the end of this phase it's usable day to day
with the Classic look.

**Phase 4: the other twelve appearances (4-6 sessions)**
Black Light, Sun-Faded Rec League, Saturday Broadcast; Living Court, Ink-and-Paper and Rally
Painting (`ArtEffects`, `ArtTextures`, the paint bake); Picture Reveal (mask, Picsum and
local-folder providers); the four holidays and Holiday Auto; atmosphere (time of day, rain,
snow, fog); ambient ghosts; appearance rotation.

**Phase 5: Windows polish (1-2 sessions)**
Multiple monitors with mixed DPI, the preview pane, 4K and ARM64 performance, sleep/resume,
lock-screen behavior, and the Reduce motion setting.

**Phase 6: ship it (1-2 sessions)**
Inno Setup installer (x64 + ARM64), code signing, a GitHub Release workflow driven by tags, and
a Windows button on the download page that reads the Windows repo's latest release.

Rough total: 15-25 working sessions. Phases 1, 2 and 4 are the bulk.

## 6. Risks

- **SmartScreen and antivirus**: unsigned `.scr` files are often flagged or blocked. Plan on
  signing from the first public release. **Azure Trusted Signing** (about $10/month) is the
  cheapest route Microsoft's SmartScreen trusts. An OV/EV certificate is the alternative.
- **Exact rally replay across languages**: the RNG ports bit for bit, but `sin`/`pow` results
  can differ in the last bit between macOS and .NET, so long seeded rallies may drift apart.
  Compare **distributions**, not frame-exact traces. Snapshot tests compare Windows to Windows.
- **Two codebases drifting**: every new feature or fix on macOS needs a Windows follow-up.
  Keep a `PARITY.md` checklist mapping Swift files to C# files, with the macOS commit last synced.
- **GPU edge cases**: remote desktop, VMs and old drivers may lack OpenGL. Detect this and fall back
  to Skia's CPU raster backend (slower, but it still works at 1080p).
- **Self-contained binary size** (~60-70 MB before trimming): acceptable for an installer;
  trimming or NativeAOT later.

## 7. Decisions (made 2026-12-15)

1. **Stack**: C# / .NET 10 + SkiaSharp.
2. **Windows versions**: Windows 10 22H2 and Windows 11, x64 and ARM64.
3. **v1 scope**: release Classic + the rail first (end of Phase 3), then add the other
   appearances in point releases.
4. **Signing**: Azure Trusted Signing, set up before the first public release. Builds stay
   unsigned until then.
5. **Download page**: one shared page with macOS and Windows buttons, hosted from the macOS repo.
6. **License**: MIT for this repo. Adding the same license to the macOS repo is a separate change.
