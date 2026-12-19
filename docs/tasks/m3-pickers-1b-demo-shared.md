# M3 pickers 1b: Demo: shared library and desktop head

Part of #85. Read `m3-pickers.md` (decisions, conventions, architecture, hosting, verification) first; plan this task in its own session.

- Move the shell from `MainWindow` into a `MainView : UserControl`, with its resources and its theme, contrast, density and rail handlers.
- Replace the `$parent[Window].DataContext` bindings.
- `App`:
  - add an `ISingleViewApplicationLifetime` branch;
  - receive the options from the head, through `AppBuilder.Configure(() => new App(options))`.
- The tour exits through a callback the head supplies.
- Below a width breakpoint, the drawer collapses to the rail or a flyout.
- Project layout:
  - `CCSWE.Avalonia.Material.Demo` becomes the shared library.
  - `.Demo.Desktop` gets `Program.cs`, the argument and `DEMO_PAGE` parsing, `Avalonia.Desktop`, `app.manifest`, the icon, `WinExe` and the developer tools.
  - Drop `Avalonia.Themes.Fluent` if it's unused.
- Update every Demo path:
  - `CLAUDE.md`, `README.md` and `docs/wslg-gui-debugging.md`;
  - `eng/record-demo-gif.sh`, which needs the `.Demo.Desktop` build path and dll name; keep the window title;
  - `eng/optimize-demo-gif.sh`.
- Re-record the GIF to check the script.
1c. **`m3-pickers-1c-demo-heads.md`** (Android and browser heads):
- Install the `android` and `wasm-tools` workloads, plus `InstallAndroidDependencies`. Ask the owner first.
- Add `Avalonia.Android` and `Avalonia.Browser` to CPM, in lockstep with the other Avalonia packages. Each head overrides the TFM.
- Add the heads to `src/CCSWE.Avalonia.Material.slnx`.
- In `.github/workflows/dotnet-build-library.yml`, pass `workloads: android wasm-tools` to the shared workflow. `Depends on:` the `workloads` input in `ccswe-apps/actions`.
- Set Android `WindowSoftInputMode` explicitly, so the keyboard isn't handled twice.
- Build the heads locally. Check that CodeQL (`build-mode: none`) still passes.
- Document running the heads: the emulator for Android, Chrome via Playwright for the browser.
- Verify that every page renders on all three heads.
