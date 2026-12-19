# M3 pickers 1c: Demo: Android and browser heads

Part of #85. Read `m3-pickers.md` (decisions, conventions, architecture, hosting, verification) first; plan this task in its own session.

- Install the `android` and `wasm-tools` workloads, plus `InstallAndroidDependencies`. Ask the owner first.
- Add `Avalonia.Android` and `Avalonia.Browser` to CPM, in lockstep with the other Avalonia packages. Each head overrides the TFM.
- Add the heads to `src/CCSWE.Avalonia.Material.slnx`.
- Set Android `WindowSoftInputMode` explicitly, so the keyboard isn't handled twice.
- Build the heads locally. Check that CodeQL (`build-mode: none`) still passes.
- Document running the heads: Android on an emulator, the browser in Chrome via Playwright.
- Verify that every page renders on all three heads.
- The DrawerPage top-bar pane button (`PART_PaneButton` in `Controls/DrawerPage.axaml`) draws as an outlined pill, as the shell's compact layout shows (below 600 wide). Make it an M3 icon button: phones use that layout.

CI already installs the `android` and `wasm-tools` workloads (`workloads` input, ccswe-apps/actions v1.8.0; about 43 s per run).
