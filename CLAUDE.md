# CLAUDE.md

Guidance for Claude Code when working in this repository.

## What this is

The Windows port of the macOS screensaver in `denmanjohn-maker/pickleball-screensaver-macos`.
`docs/PLAN.md` is the porting plan: the stack, the architecture, the phases and the decisions
already made. Read it before starting a phase, and update its phase status when one lands.

Stack: C# / .NET 10, SkiaSharp for rendering (from Phase 2), Windows Forms for the host and
Options, xUnit v3 on Microsoft.Testing.Platform.

## Commands

```sh
dotnet build PickleballScreensaver.slnx -c Release
dotnet test --solution PickleballScreensaver.slnx -c Release
dotnet publish src/Pickleball.Screensaver -c Release -r win-x64 -o artifacts/win-x64   # or win-arm64
```

The whole solution builds on Linux: the Windows project sets `EnableWindowsTargeting`, so it
compiles there but only runs on Windows. Warnings are errors (`Directory.Build.props`).

## Layout and rules

- `src/Pickleball.Core` (`net10.0`): platform-neutral. No graphics, no Windows APIs, no
  `System.Windows.Forms`. Anything that can be tested without a window belongs here.
- `src/Pickleball.Render` (`net10.0`, Phase 2): the SkiaSharp renderer. No Windows APIs, so a
  headless preview tool can render frames on Linux.
- `src/Pickleball.Screensaver` (`net10.0-windows`): the `.scr` host only. Keep it thin.
- When porting a Swift file, keep its structure and names recognizable so the two codebases
  can be compared, and note the macOS commit it was ported from in `docs/PARITY.md`.
- Simulation randomness goes through the SplitMix64 generator ported from
  `RallyEngine.swift`; effects use their own generators, never the rally's.

## Screensaver command line

`/s` full screen, `/p HWND` or `/p:HWND` preview child window, `/c` or `/c:HWND` Options; no
argument or an unknown one opens Options. Parsed by `ScreensaverCommand`.
