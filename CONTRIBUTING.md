# Contributing

Issues and pull requests are welcome. For a new control or anything else bigger than a fix, please open an issue first to agree on the approach.

## Build and test

You need the .NET SDK version in `global.json`. The whole solution also needs the workloads for the Android and browser demos:

```bash
dotnet workload install android wasm-tools
dotnet build src/CCSWE.Avalonia.Material.slnx -c Release
dotnet test src/CCSWE.Avalonia.Material.slnx
```

If the build reports `NETSDK1147` although `dotnet workload list` shows the workload, run `dotnet workload repair`.

To work without the workloads, build only the desktop demo and the tests:

```bash
dotnet run --project src/CCSWE.Avalonia.Material.Demo.Desktop
dotnet test src/CCSWE.Avalonia.Material.UnitTests
dotnet test src/CCSWE.Avalonia.Material.UnitTests --filter "FullyQualifiedName~ClassName"   # one test class
```

- **Browser demo:** `dotnet run --project src/CCSWE.Avalonia.Material.Demo.Browser -c Release` serves it at the URL in its `launchSettings.json`.
- **Android demo:** install the APK from the Android project's `bin/Release/` on an emulator or device.
- **Demo options:** `--page <n>` and `--theme dark|light|dark-hc|light-hc`; in the browser, query parameters: `?arg=--theme&arg=light`.
- **Screenshots without a desktop session:** [docs/wslg-gui-debugging.md](docs/wslg-gui-debugging.md).

## Conventions

- [docs/dotnet-conventions.md](docs/dotnet-conventions.md): C# style and test layout. UI tests use `[AvaloniaTest]` from `Avalonia.Headless.NUnit`.
- [CLAUDE.md](CLAUDE.md): the theme's design rules: matching Material 3, resource naming, borders and state layers, icons and custom controls. They apply to everyone, not only to AI tools.

The main ones:

- **Material 3 first.** Match the M3 component's anatomy, sizes and roles, and use the M3 role brushes directly.
- **Don't edit the generated files:** `Tokens.axaml`, `Typography.axaml`, `Motion.axaml` and `Fonts.axaml` come from the CCSWE design system. Open an issue for a change to them.
- **`DynamicResource` in control themes**, so a control repaints when the theme changes.
- **No layout shift on a state change:** change a border's brush, not its thickness.

## Pull requests

- One change per pull request, with a title and description that say what changes.
- Add or update tests for changed behavior.
- For a visual change, check the demo in all four themes and in compact density, and include screenshots. A new control gets a demo section, a README entry and the rest of the list in `CLAUDE.md` "Custom controls".
- Merging a change to the library publishes a new version to NuGet.org, so keep the public API and resource keys compatible. Breaking changes wait for the next Avalonia major version.
- Leave `version.json` alone; it sets the package version.
- On a first pull request, CI starts once the maintainer approves the run.
