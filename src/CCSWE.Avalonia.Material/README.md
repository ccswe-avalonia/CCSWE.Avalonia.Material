# CCSWE.Avalonia.Material

A standalone **Material 3** theme for [Avalonia](https://avaloniaui.net) 12 — a
color system with Dark, Light and high-contrast variants, the M3 type scale, motion,
embedded fonts, and M3
control themes for the full control set. Depends only on **Avalonia core** — no
`FluentTheme`/`SimpleTheme` base required.

## Install

```sh
dotnet add package CCSWE.Avalonia.Material
```

> **Versioning:** the **major version tracks the supported Avalonia major** — `12.x`
> targets **Avalonia 12.x**. Pick the major matching your Avalonia version; minor/patch
> are this library's own features and fixes.

## Wire it up

Add one element to your `App.axaml`:

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:theme="using:CCSWE.Avalonia.Material"
             x:Class="YourApp.App"
             RequestedThemeVariant="Dark"> <!-- Dark is the default -->

  <Application.Styles>
    <theme:MaterialTheme />
  </Application.Styles>
</Application>
```

`MaterialTheme` is standalone — it supplies the whole control surface itself and
depends only on Avalonia core. **No `<FluentTheme/>` (or other base theme) is required.**

## Use it

```xml
<StackPanel Spacing="12">
  <TextBlock Classes="HeadlineSmall" Text="Devices" />
  <TextBox Classes="Outlined" PlaceholderText="IP address" />
  <Button Classes="Filled" Content="Connect" />
  <Button Classes="Outlined" Content="Pair new device" />
  <CheckBox Content="Connect automatically" />
  <ToggleSwitch Content="Wireless debugging" />
</StackPanel>
```

- **Buttons:** `Filled`, `FilledTonal`, `Elevated`, `Outlined`, `Text`, `Icon`, `Destructive`.
- **Floating action button:** the `<theme:MaterialFloatingActionButton>` control — `Size` (`Small` / `Regular` / `Large`) and `Color` (`Primary` / `Secondary` / `Tertiary` / `Surface`) M3 mappings, with `Command` / `Click` inherited from `Button`.
- **Text fields:** `Outlined`, `Filled`.
- **Cards:** the `<theme:MaterialCard>` control for interactive cards (`Elevated` / `Filled` / `Outlined`, M3 hover/press state layers, `Command` / `Click`; clickable when a `Command` is set or `IsClickable="True"`), or a plain `Border` with `Card` + `Elevated` / `Filled` / `Outlined` for static surfaces.
- **Calendar:** the `<theme:MaterialCalendar>` control — an inline M3 calendar with `DateOnly?` `SelectedDate`, `DisplayDate`, `MinDate` / `MaxDate`, `IsDateSelectable` / `IsYearSelectable` rules and `SelectedDateChanged`. `Layout="Modal"` (default) has a month-year button that opens a year grid; `Layout="Docked"` has month and year menus. Arrow keys, Home/End and PageUp/PageDown move through the days, and a swipe pages the month.
- **Date picker:** the `<theme:MaterialDatePicker>` control — an M3 date field with `DateOnly?` `SelectedDate`: type the date in the culture's numeric pattern (digits only, delimiters added), or open the date picker with the calendar button or Alt+Down: the modal dialog, with calendar and text-input modes (`InputMode`), or with `Mode="Docked"` the docked calendar (month and year menus) in a popup below the field. OK is enabled only for a selectable date. Invalid text shows an error and keeps the date. Outlined by default, `Classes="Filled"` for the filled field. From code, `MaterialDatePickerDialog.ShowAsync(owner, options)` returns the date, or null when cancelled.
- **Date range picker:** the `<theme:MaterialDateRangePicker>` control — M3 start and end date fields (`DateOnly?` `SelectedStartDate` / `SelectedEndDate`, `SelectedRangeChanged`), typed like the date picker, side by side or stacked when narrow. The calendar button or Alt+Down opens the modal range picker: a scrolling month list where a tap picks the start, then the end, with the days between banded, or with `InputMode="Input"` two typed fields. OK needs both dates; an end before the start shows an error. In a compact window the picker is full-screen, with Close and Save in a top bar, and the header beside the list when the window is wider than tall. Outlined by default, `Classes="Filled"` for filled fields. From code, `MaterialDateRangePickerDialog.ShowAsync(owner, options)` returns a `MaterialDateRange`, or null when cancelled.
- **Time picker:** the `<theme:MaterialTimePicker>` control — a read-only M3 time field with `TimeOnly?` `SelectedTime`, shown in the culture's short time pattern. A click, Enter, Space or Alt+Down opens the modal time picker: the clock dial, or with `InputMode="Text"` the typed hour and minute fields, switched by the toggle in the action row; it lays out in landscape when the window is too short for portrait. `Is24Hour` overrides the culture's 12/24-hour rule. Outlined by default, `Classes="Filled"` for the filled field. From code, `MaterialTimePickerDialog.ShowAsync(owner, options)` returns the time, or null when cancelled.
- **Stock pickers:** Avalonia's `Calendar`, `CalendarDatePicker`, `DatePicker` and `TimePicker` are themed as close to M3 as their templates allow; prefer the `Material*` calendar and pickers above for M3 behavior and layout.
- **Divider:** the `<theme:MaterialDivider>` control — a thin M3 rule, with an optional `Header` that turns it into a leading section header (label on the rule's axis, hairline filling to its right); omit it for a plain full-width rule.
- **Badge:** the `<theme:MaterialBadge>` control — an M3 badge for counts and status: a 6dp dot with no content, a 16dp pill with a label (e.g. `Content="3"`). Place it on an icon as the last child of `<theme:MaterialBadgedPanel>`, which pins it to the top-right corner. It uses `ErrorFill` / `OnErrorFill`; set `Background` / `Foreground` (a fill pair such as `PrimaryFill` / `OnPrimaryFill`) for another color.
- **Circular progress:** the `<theme:MaterialCircularProgressIndicator>` control — determinate (`Value` / `Minimum` / `Maximum`) or an `IsIndeterminate="True"` spinner; the ring counterpart to the linear `ProgressBar`.
- **Renamed controls:** the custom controls were renamed to `Material*` in 12.5. The old names (`Card`, `Divider`, `Badge`, `BadgedPanel`, `CircularProgressIndicator`, `FloatingActionButton`) still work, are obsolete (warning `CCSWEAM0001`), and will be removed when the library moves to Avalonia 13. They style as their replacements, so a `ControlTheme` or style that targets an old name (`{x:Type theme:Card}`, `theme|Card`) must switch to the new name; C# type checks are unaffected.
- **Default-themed (no class):** `ToggleButton`, `AutoCompleteBox`, `NumericUpDown`,
  `CheckBox`, `RadioButton`, `ToggleSwitch`, `ListBox`, `TreeView`, `ComboBox`,
  `Menu`, `Expander`, `Slider`, `ProgressBar`, `TabControl`, `TabStrip`.
- **Type scale:** `DisplayLarge … LabelSmall` as `TextBlock` classes.
- **Color roles:** `{DynamicResource Primary}` (brush) /
  `{DynamicResource PrimaryColor}` (color), including the fill pairs (`PrimaryFill` /
  `OnPrimaryFill`, `ErrorFill` / `OnErrorFill`), `Accent` / `AccentStrong` for links,
  and the `Success` / `Warning` / `Info` status roles. Use `DynamicResource` for role
  brushes so they re-resolve when the theme variant changes.
- **Fonts:** `BodyFontFamily`, `BrandFontFamily`, `MonoFontFamily` and
  `CodeFontFamily`, embedded in the package.
- **Icons:** Google Material Symbols (Outlined) ship as `StreamGeometry` resources
  keyed `Material_Icon*` (e.g. `Material_IconClose`). Reference any via
  `<PathIcon Theme="{DynamicResource Material_SymbolTheme}" Data="{DynamicResource Material_IconMenu}" />`
  (`Material_SymbolTheme` keeps Material's icon padding; size it to the slot, 24 by default),
  or override one for your app by redefining the same key downstream.

### Switch theme variant at runtime

The variants are `ThemeVariant.Dark`, `ThemeVariant.Light`,
`MaterialTheme.DarkHighContrast` and `MaterialTheme.LightHighContrast`:

```csharp
Application.Current!.RequestedThemeVariant = MaterialTheme.DarkHighContrast;
```

In XAML, use `{x:Static theme:MaterialTheme.DarkHighContrast}`. The theme doesn't
follow the operating system's high-contrast setting; the app chooses the variant.

### Density

`Normal` (the default) follows M3's touch sizes; `Compact` makes fields, buttons, list rows and navigation items shorter, for desktop. Set it in XAML with `<theme:MaterialTheme DensityStyle="Compact" />`, or switch it at runtime:

```csharp
MaterialTheme.SetDensityStyle(Application.Current!, DensityStyle.Compact);
```

## License

[MIT](https://github.com/ccswe-avalonia/CCSWE.Avalonia.Material/blob/master/LICENSE.md).
Bundles **DM Sans**, **Plus Jakarta Sans**, **DM Mono** and **JetBrains Mono** under
the [SIL Open Font License 1.1](https://openfontlicense.org), and Google Material
Symbols under the Apache License 2.0; their license files ship in the package under
`THIRD-PARTY-NOTICES/`.

Source, docs, and the control gallery:
<https://github.com/ccswe-avalonia/CCSWE.Avalonia.Material>
