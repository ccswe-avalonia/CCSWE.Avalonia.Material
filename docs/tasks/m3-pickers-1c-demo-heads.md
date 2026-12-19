# M3 pickers 1c: Demo: Android and browser heads

Part of #85. Read `m3-pickers.md` (decisions, conventions, architecture, hosting, verification) first; plan this task in its own session.

- Install the `android` and `wasm-tools` workloads, plus `InstallAndroidDependencies`. Ask the owner first.
- Add `Avalonia.Android` and `Avalonia.Browser` to CPM, in lockstep with the other Avalonia packages. Each head overrides the TFM.
- Add the heads to `src/CCSWE.Avalonia.Material.slnx`.
- In `.github/workflows/dotnet-build-library.yml`, pass `workloads: android wasm-tools` to the shared workflow.
- Set Android `WindowSoftInputMode` explicitly, so the keyboard isn't handled twice.
- Build the heads locally. Check that CodeQL (`build-mode: none`) still passes.
- Document running the heads: Android on an emulator, the browser in Chrome via Playwright.
- Verify that every page renders on all three heads.

Depends on: the `workloads` input in `ccswe-apps/actions`
