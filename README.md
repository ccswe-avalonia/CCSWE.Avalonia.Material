# CCSWE.Avalonia.Material

[![Build](https://img.shields.io/github/actions/workflow/status/ccswe-avalonia/CCSWE.Avalonia.Material/dotnet-build-library.yml?branch=master&label=build)](https://github.com/ccswe-avalonia/CCSWE.Avalonia.Material/actions/workflows/dotnet-build-library.yml)
[![NuGet](https://img.shields.io/nuget/v/CCSWE.Avalonia.Material.svg)](https://www.nuget.org/packages/CCSWE.Avalonia.Material)
[![Downloads](https://img.shields.io/nuget/dt/CCSWE.Avalonia.Material.svg)](https://www.nuget.org/packages/CCSWE.Avalonia.Material)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE.md)

A standalone **Material 3** theme for [Avalonia](https://avaloniaui.net) 12 — a
color system with Dark, Light and high-contrast variants, the M3 type scale, motion,
embedded fonts, and M3
control themes across the full surface: buttons (toggle/split/dropdown/hyperlink +
command bar + floating action button), text fields, autocomplete, numeric steppers, selection controls,
lists, tree views, dropdowns, menus, expander, cards, badges, group boxes, dividers, sliders,
progress (linear + circular), tabs (tab control + tab strip), pips pager, tooltips, notifications, the
date family (calendar, date/time pickers), page shells, and a navigation drawer +
rail (`DrawerPage`). It depends only on **Avalonia core** — no
`FluentTheme`/`SimpleTheme` base required; it supplies the whole control surface itself.

It is the desktop sibling of the CCSWE **web** and **Android** libraries — all three
consume the same shared cross-platform design tokens, which the CCSWE design system
generates into this library's Avalonia `ResourceDictionary` + `Styles` token files.
The library ships them, with its control themes, as a NuGet package.

![CCSWE.Avalonia.Material demo gallery — Material 3 controls with a Dark/Light toggle](docs/images/demo.gif)

## Install & wire up

```sh
dotnet add package CCSWE.Avalonia.Material
```

> **Versioning:** the **major version tracks the supported Avalonia major** — `12.x`
> targets **Avalonia 12.x**. Pick the major that matches your Avalonia version; minor/patch
> are this library's own features and fixes.

Then add one element to your `App.axaml` (full sample in
[`docs/samples/App.sample.axaml`](docs/samples/App.sample.axaml)):

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:theme="using:CCSWE.Avalonia.Material"
             x:Class="YourApp.App"
             RequestedThemeVariant="Dark"> <!-- Dark is the CCSWE default -->

  <Application.Styles>
    <theme:MaterialTheme />
  </Application.Styles>
</Application>
```

`MaterialTheme` is standalone — it supplies the whole control surface itself and
depends only on Avalonia core. **No `<FluentTheme/>` or other base theme is required.**

## Use it

```xml
<StackPanel Spacing="12">
  <TextBlock Classes="HeadlineSmall" Text="Devices" />
  <TextBox Classes="Outlined" PlaceholderText="IP address" />
  <Button Classes="Filled" Content="Connect" />
  <Button Classes="Outlined" Content="Pair new device" />
  <CheckBox Content="Connect automatically" />
  <ToggleSwitch Content="Wireless debugging" />
  <Button Classes="Text" Content="Cancel" />
</StackPanel>
```

- **Buttons:** `Filled`, `FilledTonal`, `Elevated`, `Outlined`, `Text`, `Icon`, `Destructive`.
- **Floating action button:** the `<theme:MaterialFloatingActionButton>` control — `Size` (`Small` / `Regular` / `Large`) and `Color` (`Primary` / `Secondary` / `Tertiary` / `Surface`) M3 mappings, with `Command` / `Click` inherited from `Button`.
- **Text fields:** `Outlined`, `Filled`.
- **Cards:** the `<theme:MaterialCard>` control for interactive cards — `Elevated` / `Filled` / `Outlined` classes, M3 hover/press state layers, and `Command` / `Click` (clickable when a `Command` is set, or `IsClickable="True"`). For a static surface, a plain `Border` with `Card` + `Elevated` / `Filled` / `Outlined` still works.
- **Calendar:** the `<theme:MaterialCalendar>` control — an inline M3 calendar with `DateOnly?` `SelectedDate`, `DisplayDate`, `MinDate` / `MaxDate`, `IsDateSelectable` / `IsYearSelectable` rules and `SelectedDateChanged`. `Layout="Modal"` (default) has a month-year button that opens a year grid; `Layout="Docked"` has month and year menus. Arrow keys, Home/End and PageUp/PageDown move through the days, and a swipe pages the month.
- **Date picker:** the `<theme:MaterialDatePicker>` control — an M3 date field with `DateOnly?` `SelectedDate`: type the date in the culture's numeric pattern (digits only, delimiters added), or open the date picker with the calendar button or Alt+Down: the modal dialog, with calendar and text-input modes (`InputMode`), or with `Mode="Docked"` the docked calendar (month and year menus) in a popup below the field. OK is enabled only for a selectable date. Invalid text shows an error and keeps the date. Outlined by default, `Classes="Filled"` for the filled field. From code, `MaterialDatePickerDialog.ShowAsync(owner, options)` returns the date, or null when cancelled.
- **Date range picker:** the `<theme:MaterialDateRangePicker>` control — M3 start and end date fields (`DateOnly?` `SelectedStartDate` / `SelectedEndDate`, `SelectedRangeChanged`), typed like the date picker, side by side or stacked when narrow. The calendar button or Alt+Down opens the modal range picker: a scrolling month list where a tap picks the start, then the end, with the days between banded, or with `InputMode="Input"` two typed fields. OK needs both dates; an end before the start shows an error. In a compact window the picker is full-screen, with Close and Save in a top bar, and the header beside the list when the window is wider than tall. Outlined by default, `Classes="Filled"` for filled fields. From code, `MaterialDateRangePickerDialog.ShowAsync(owner, options)` returns a `MaterialDateRange`, or null when cancelled.
- **Time picker:** the `<theme:MaterialTimePicker>` control — a read-only M3 time field with `TimeOnly?` `SelectedTime`, shown in the culture's short time pattern. A click, Enter, Space or Alt+Down opens the modal time picker: the clock dial, or with `InputMode="Text"` the typed hour and minute fields, switched by the toggle in the action row; it lays out in landscape when the window is too short for portrait. `Is24Hour` overrides the culture's 12/24-hour rule. Outlined by default, `Classes="Filled"` for the filled field. From code, `MaterialTimePickerDialog.ShowAsync(owner, options)` returns the time, or null when cancelled.
- **Stock pickers:** Avalonia's `Calendar`, `CalendarDatePicker`, `DatePicker` and `TimePicker` are themed as close to M3 as their templates allow; prefer the `Material*` calendar and pickers above for M3 behavior and layout.
- **Divider:** the `<theme:MaterialDivider>` control — a thin M3 rule that separates content. An optional `Header` turns it into a leading section header (the label sits on the rule's axis with the hairline filling the width to its right); omit it for a plain full-width rule.
- **Badge:** the `<theme:MaterialBadge>` control — an M3 badge for counts and status: a 6dp dot with no content, a 16dp pill with a label (e.g. `Content="3"`). Place it on an icon as the last child of `<theme:MaterialBadgedPanel>`, which pins it to the top-right corner. It uses `ErrorFill` / `OnErrorFill`; set `Background` / `Foreground` (a fill pair such as `PrimaryFill` / `OnPrimaryFill`) for another color.
- **Navigation:** a `DrawerPage` shell with a `ListBox Classes="NavigationDrawer"` of destinations, or `Classes="NavigationRail"` for the compact 80dp rail (the active destination gets the M3 indicator pill).
- **Circular progress:** the `<theme:MaterialCircularProgressIndicator>` control — determinate (`Value` / `Minimum` / `Maximum`) or an `IsIndeterminate="True"` spinner; the ring counterpart to the linear `ProgressBar`.
- **Renamed controls:** the custom controls were renamed to `Material*` in 12.5. The old names (`Card`, `Divider`, `Badge`, `BadgedPanel`, `CircularProgressIndicator`, `FloatingActionButton`) still work, are obsolete (warning `CCSWEAM0001`), and will be removed when the library moves to Avalonia 13. They style as their replacements, so a `ControlTheme` or style that targets an old name (`{x:Type theme:Card}`, `theme|Card`) must switch to the new name; C# type checks are unaffected.
- **Default-themed (no class needed):** `ToggleButton`, `AutoCompleteBox`,
  `NumericUpDown`, `CheckBox`, `RadioButton`, `ToggleSwitch`, `ListBox`, `TreeView`,
  `ComboBox`, `Menu`, `Expander`, `Slider`, `ProgressBar`, `TabControl`, `TabStrip`.
- **Type scale:** `DisplayLarge … LabelSmall` as `TextBlock` classes.
- **Color roles:** `{DynamicResource Primary}` (brush) / `{DynamicResource PrimaryColor}`
  (color), including the fill pairs (`PrimaryFill` / `OnPrimaryFill`, `ErrorFill` /
  `OnErrorFill`) for filled controls, `Accent` / `AccentStrong` for links, and the
  `Success` / `Warning` / `Info` status roles. Use `DynamicResource` for role brushes so
  they re-resolve when the theme variant changes; `StaticResource` is fine for the
  theme-invariant metrics (`CornerRadius*`, `Spacing*`, `Motion*`).
- **Fonts:** `BodyFontFamily`, `BrandFontFamily`, `MonoFontFamily` and `CodeFontFamily`
  (`{DynamicResource CodeFontFamily}`), embedded in the package.
- **Icons:** the theme's glyphs are [Google Material Symbols](https://fonts.google.com/icons)
  (Outlined), shipped as `StreamGeometry` resources keyed `Material_Icon*`
  (e.g. `Material_IconClose`, `Material_IconChevronRight`). Use any in your own UI via
  `<PathIcon Theme="{DynamicResource Material_SymbolTheme}" Data="{DynamicResource Material_IconMenu}" />`
  (`Material_SymbolTheme` keeps Material's icon padding; size it to the slot, 24 by default),
  or override one for your app by redefining the same key downstream.

### Switching theme variant

Dark is the CCSWE default. The variants are `ThemeVariant.Dark`, `ThemeVariant.Light`,
`MaterialTheme.DarkHighContrast` and `MaterialTheme.LightHighContrast`. Switch at
runtime — the `ThemeDictionaries` do the rest:

```csharp
Application.Current!.RequestedThemeVariant = MaterialTheme.DarkHighContrast;
```

In XAML, a high-contrast variant is an `x:Static` reference:

```xml
<Application ... RequestedThemeVariant="{x:Static theme:MaterialTheme.DarkHighContrast}">
```

The theme doesn't follow the operating system's high-contrast setting; the app chooses
the variant.

### Density

`Normal` (the default) follows M3's touch sizes; `Compact` makes fields, buttons, list rows and navigation items shorter, for desktop. Set it in XAML with `<theme:MaterialTheme DensityStyle="Compact" />`, or switch it at runtime:

```csharp
MaterialTheme.SetDensityStyle(Application.Current!, DensityStyle.Compact);
```

## Repository layout

```
src/
  CCSWE.Avalonia.Material/        the theme library (NuGet package)
    MaterialTheme.axaml(.cs)   the <theme:MaterialTheme/> entry (add this to App.axaml)
    Tokens.axaml               color roles per theme variant + metrics + M3 font sizes
    Fonts.axaml                embedded FontFamily resources
    Motion.axaml               durations + easings
    Typography.axaml           M3 type-scale TextBlock classes
    Controls/*.axaml           M3 control themes (hand-authored)
    Strings.axaml              user-facing text (String* keys)
    Badges/, Cards/, ...       custom Material* control types, by feature (most controls theme stock Avalonia)
    Obsolete/                  obsolete pre-12.5 control names
    Base/*.axaml               interim control base (forked from Simple 12.0.4)
    Assets/Fonts/              embedded OFL TTFs (fetch-fonts.sh / .ps1)
  CCSWE.Avalonia.Material.Demo/   gallery (shell + pages) shared by the heads — visual verification harness
  CCSWE.Avalonia.Material.Demo.Desktop/  desktop head
  CCSWE.Avalonia.Material.Demo.Android/  Android head
  CCSWE.Avalonia.Material.Demo.Browser/  browser (WebAssembly) head
  CCSWE.Avalonia.Material.UnitTests/  headless NUnit tests
docs/                          M3 conformance audit, GUI debugging, tasks
docs/samples/                  App.axaml wiring sample
```

The token files (`Tokens.axaml` / `Typography.axaml` / `Motion.axaml` / `Fonts.axaml`)
are **generated by the CCSWE design system** from the shared cross-platform tokens —
never hand-edit them. The library **owns** everything else: the `MaterialTheme` entry,
all `Controls/*` M3 themes, the `Base/*` infrastructure, the font bytes, the custom
control types (e.g. `MaterialCard`), and packaging. See [`CLAUDE.md`](CLAUDE.md) for the full
contract.

## Build & run

```bash
# Build everything (the Android and browser heads need `dotnet workload install android wasm-tools`)
dotnet build src/CCSWE.Avalonia.Material.slnx -c Release

# Run the gallery (theme, contrast and density toggles + every themed control)
dotnet run --project src/CCSWE.Avalonia.Material.Demo.Desktop

# ...in a browser (URL in its Properties/launchSettings.json), or install the Android head's APK from its bin/Release/
dotnet run --project src/CCSWE.Avalonia.Material.Demo.Browser -c Release

# Pack the library
dotnet pack src/CCSWE.Avalonia.Material/CCSWE.Avalonia.Material.csproj -c Release
```

Requires the .NET SDK pinned in `global.json`.

## Contributing

Issues and pull requests are welcome: see [CONTRIBUTING.md](CONTRIBUTING.md).

## License

The library is under [`LICENSE.md`](LICENSE.md). The embedded fonts and icons are
listed in [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md); their license files ship
alongside them in `src/CCSWE.Avalonia.Material/Assets/`.
