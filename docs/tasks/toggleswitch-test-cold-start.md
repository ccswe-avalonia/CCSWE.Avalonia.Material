# ToggleSwitchTests fail on a cold start

`ToggleSwitchTests.Inspect` adds `:pressed`/`:pointerover` through `IPseudoClasses` before `Show()`. When a test is the first `Show` in the test process, the values are right before `Dispatcher.UIThread.RunJobs()`, but during it the control is restyled. The pseudo-class values are then lost, or the transitions replay from the template's values, so the test reads a value mid-transition.

Observed:
- `dotnet test --filter FullyQualifiedName~It_grows_the_unchecked_thumb_to_28` fails on its own every time: the thumb is 20.16 wide just after `RunJobs`, and 17 once the render timer is ticked (`AvaloniaHeadlessPlatform.ForceRenderTimerTick`) until it settles. The whole class passes.
- CI run 50450429784 (PR #86): `It_shows_the_state_layer_at_10_percent` read 0.0995857 instead of 0.10.
- Setting `Transitions = null` on the template's descendants after `Show()` makes five tests fail.

Steps:
1. Find what restyles the control on the first `Show` (theme or resource load, template re-apply, or `ToggleButton` resetting `:pressed`).
2. Drive the pressed and pointer-over states so they survive it (real pointer input through the headless window, or an explicit style class on a test-only theme), then wait out the transitions with `ForceRenderTimerTick`.
3. Check each test passes when run on its own.
