# Set the app's density without finding the theme

To switch density at runtime, an app finds the `MaterialTheme` in `Application.Current.Styles` and sets its `DensityStyle`. Remote.Adb and DeviceOwner each have a `DensityApplier` that does this, and the Demo's `MainView.axaml.cs` does it inline.

1. Add a public static method on `MaterialTheme`, e.g. `SetDensityStyle(Application application, DensityStyle density)`, that sets it on every `MaterialTheme` in `application.Styles` and does nothing when there is none. Add a matching getter if the apps need to read it.
2. Test: it changes the density resources of a running app, and is a no-op without a theme.
3. Use it in the Demo.
4. Ships with the next Material release; no release of its own. After it, write a task in Remote.Adb and DeviceOwner to replace the lookup in their `Theming/DensityApplier.cs` with the call.
