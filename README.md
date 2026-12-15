# pickleball-screensaver-windows

A Windows screensaver that renders a stylized pickleball court with animated singles or doubles
rallies, a scoreboard and a rail of weather, tournament and drill cards.

This is the Windows port of
[pickleball-screensaver-macos](https://github.com/denmanjohn-maker/pickleball-screensaver-macos).
It is in early development: see [docs/PLAN.md](docs/PLAN.md) for the porting plan and phases.
Right now the screensaver shows a placeholder title on a black screen; the court arrives in Phase 2.

## Build

Needs the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Everything except
running the screensaver works on Linux and macOS too.

```sh
dotnet build PickleballScreensaver.slnx -c Release
dotnet test --solution PickleballScreensaver.slnx -c Release
```

To make the screensaver file (`-r win-arm64` for ARM PCs):

```sh
dotnet publish src/Pickleball.Screensaver -c Release -r win-x64 -o artifacts/win-x64
```

That writes a self-contained `artifacts/win-x64/PickleballScreensaver.scr`. Each CI run also
uploads it as a build artifact for x64 and ARM64.

## Try it on Windows

- **Run it once:** right-click `PickleballScreensaver.scr` and choose **Test**, or run it with `/s`.
- **Install it:** right-click it and choose **Install**. That opens Screen Saver Settings with it
  selected.

Builds aren't code-signed yet, so Windows SmartScreen may warn before it runs.

## Layout

| Path | What it is |
|---|---|
| `src/Pickleball.Core` | Platform-neutral logic (command line, input handling; the rally engine from Phase 1) |
| `src/Pickleball.Screensaver` | The Windows `.scr` host: full screen on every monitor, the Settings preview, Options |
| `tests/Pickleball.Core.Tests` | xUnit tests for `Pickleball.Core` |
| `docs/PLAN.md` | Porting plan |

## License

[MIT](LICENSE)
