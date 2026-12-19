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
