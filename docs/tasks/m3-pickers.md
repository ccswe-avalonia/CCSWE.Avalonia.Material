# M3 date and time picker controls (#85): overview

## Context

12.4.8 themed Avalonia's `CalendarDatePicker`, `DatePicker` and `TimePicker` as close to M3 as a theme can (#84, closing #83). The rest of M3 needs new controls (#85):
- the modal date picker with calendar and typed-input modes;
- the docked date picker with month and year menus and Cancel/OK;
- the time picker's clock dial and typed-input mode;
- the date range picker.

Avalonia's controls can't be patched into these:
- XAML always creates Avalonia's own types.
- `CalendarItem` is sealed.
- The behavior that differs from M3 lives in `internal` or private methods.

So the library adds new `Material*` controls. The Avalonia pickers stay themed, and the docs point to the new controls; Avalonia's types can't be marked obsolete.

A merge to master publishes to NuGet, and CI runs only on PRs that target master.

## Decisions (owner)

- **One release, built task by task.** Everything ships together; the work is split into ordered tasks.
- **API shape:** a field control with a `Mode` property, plus a dialog API callable from code, plus the inline calendar. All three share the same parts.
- **Modal host:** an overlay drawn inside the app's TopLevel, with a scrim behind it.
- **Naming:** every custom control gets the `Material*` prefix. Existing ones are renamed, with the old names kept as obsolete subclasses.
- **Value types:** `DateOnly?` / `TimeOnly?`. The range is a start and an end `DateOnly?`.
- **Range picker:** ships, built last. It's the one part that can slip to a follow-up.
- **Demo heads:** the Demo is split into shared code (pages, scaffolding, layouts) with thin desktop, Android and browser hosts. All heads are in the main solution, and CI builds them: CI passes `workloads: android wasm-tools` (ccswe-apps/actions v1.8.0). Pickers are verified on all three. No iOS, since it needs a Mac.
- **Dialog host:** internal for now, built so a later public `MaterialDialog` can sit on it. Avalonia has no dialog host of its own (see "Hosting").
- **Conventions:** set the custom-control conventions now, as the first task.

## Custom-control conventions (task 1a writes these into `CLAUDE.md`)

**Updates to existing `CLAUDE.md` rules**
- "Custom type only where Avalonia ships no stock control" appears three times (intro, Architecture, Conventions). Change each to "…or where the stock control can't reach M3".
- Add an exception to "namespaces follow folders": feature folders use the root namespace. Disable IDE0130 and set ReSharper `NamespaceFoldersToSkip` for the library.
- Update the Architecture text that says custom `*.cs` files sit at the root and that `Card.cs` is the first custom control.

**Naming**
- **Every public custom type is named `Material*`**: controls, and also new enums and value types (`MaterialDatePickerMode`, `MaterialDateInputMode`, `MaterialTimeInputMode`, `MaterialCalendarLayout`, `MaterialDateRange`). Avalonia already has types like `CalendarMode` and `CalendarDateRange`, so unprefixed names would collide.
- Existing supporting types keep their names, so C# callers don't break: `FloatingActionButtonSize`/`Color`, `DensityStyle`, `NarrowDayNameConverter`.

**Renaming the existing controls** (task 1a)
- New names: `MaterialCard`, `MaterialDivider`, `MaterialBadge`, `MaterialBadgedPanel`, `MaterialCircularProgressIndicator`, `MaterialFloatingActionButton`.
- Each old name stays as an empty subclass marked `[Obsolete("Use Material<Name>. Removed when the library moves to Avalonia 13.", DiagnosticId = "CCSWEAM0001")]`. The shared ID lets consumers suppress every rename warning at once.
- All old-name classes go in one `Obsolete/` folder, so removing them is a single delete.
- `Badge` and `BadgedPanel` are sealed today, so `MaterialBadge` and `MaterialBadgedPanel` ship unsealed with a minimal protected surface. Sealing them again later would be a breaking change.

**Keeping the old names working**
- **Themes for old names:** each obsolete subclass sets `StyleKeyOverride` to its replacement, so the replacement's themes and styles apply (app overrides of the old name must move to the new one).
- **Callers:** the Demo moves to the new names. The old names appear only in C# tests, under the same pragma.

**Files**
- Feature folders (`Pickers/`, `Cards/`, …), all in the root namespace `CCSWE.Avalonia.Material`, so consumers need one xmlns.
- Each control's theme is `Controls/<Type>.axaml`.

**Base class and template contract**
- `TemplatedControl` for composite controls, `Control` with `Render` for custom drawing (the dial), and `ContentControl` for containers.
- Interactivity is hand-rolled and ported from the matching Avalonia control (existing rule).
- Declare template parts with `[TemplatePart("PART_*", typeof(...))]` and pseudo-classes with `[PseudoClasses(...)]`.
- Code tolerates a missing optional part.
- State lives in properties and pseudo-classes, never in the template.

**Properties**
- `StyledProperty` for anything a theme or style sets. `DirectProperty` for state the control owns, such as the selected value; these bind two-way by default.
- **Never coerce a bound value:** a coerced value would be written back to the view model. Report an invalid value through `DataValidationErrors` and the `:error` pseudo-class.
- A setting with a culture default is nullable, with null meaning "use the culture": `bool? Is24Hour`, the same pattern as `Card.IsClickable`.

**Public API and docs**
- Public types are `[PublicAPI]`, with XML docs on public members.
- Turn on `GenerateDocumentationFile` so the package ships those docs. CS1591 (missing XML doc) stays suppressed for existing members; new public members get docs.
- Template-part types stay internal until there is a reason to make them public: `MonthGrid`, `DateInputField`, `ClockDial`, `TimeInputFields`, `PickerDialogSurface`, `PickerFieldController`, `DialogHost`. Making one public later doesn't break anyone. The docs say the public controls can't be re-templated with those parts yet.

**Shared logic (DRY)**
- Each rule has one implementation, in an internal non-visual type that the field, dialog and inline forms all reuse.
- Models return error codes; the controls map those codes to `String*` keys.
- Shared visuals are their own internal control types, used as parts inside each template, never copied between templates.
- Shared field behavior is an internal helper object that each field owns (a public class can't derive from an internal base). It handles open/close, the docked popup, Back/Esc and focus return.

**Text, icons and sizes**
- User-facing text: `String*` keys in a new library-owned root `Strings.axaml`. `Base/Strings.axaml` is the shrinking Simple fork.
- Move `StringPickerOkText` and `StringPickerCancelText` there, keeping the same keys.
- Icons: the existing `Material_Icon*` rule.
- Sizes: `Dimensions.axaml` keys with `*Compact` twins, shadowed in `DensityStyles/Compact.axaml`, added by the task that builds the part using them.

**Accessibility**
- An `AutomationPeer` for each interactive custom control.
- M3 keyboard behavior: arrows, Tab order, Enter/Space, Esc/Back.

**Tests, Demo and docs**
- Model unit tests, and headless behavior tests (selection, keyboard, validation, OK/Cancel).
- Each control is added to the `MaterialThemeTests` smoke list.
- A Demo page section, a README feature entry, and audit-doc rows.

## Architecture (shared parts)

**Non-visual models** (internal, in `Pickers/`)
- `CalendarModel`:
  - Gregorian dates whatever the culture's default calendar (th-TH shows 2026, not 2569), with the culture's names and patterns;
  - first day of the week from the culture;
  - month grid layout: always 6 rows;
  - year range, defaulting to 1900–2100 as Compose does;
  - selectable-date and selectable-year checks;
  - formats: the `yMMMd` headline, the `yMMMM` month title, and the input pattern from `ShortDatePattern` (digits only, placeholder like `MM/DD/YYYY`);
  - validation in M3's order (pattern, then year range, then not allowed), returning error codes; `RangeSelection` checks range order;
  - the weekday row reuses `NarrowDayNameConverter`.
- `TimeModel`:
  - 12/24-hour mapping and AM/PM;
  - dial angle ↔ value: minutes snap to 5 on tap and to 1 on drag;
  - typed-input rules: at most 2 digits, valid ranges, and moving to minutes automatically.
- `RangeSelection`: M3's tap logic (new start, end, or reset).

**Internal visual parts**
- `MonthGrid`: 6 rows; 48 cells with 40 circles; today outlined; days from other months blank or at 38%. Used by `MaterialCalendar` and by the range picker's month list.
- `DateInputField`: an outlined `TextBox` (reuses the TextBox theme) with the locale pattern placeholder, digit-only input, display separators, and error text from the model's codes. It is the editable field of `MaterialDatePicker` itself and the typed-input mode in the dialogs, so typed input is built once.
- `ClockDial` (internal, like the other parts; `Control` + `Render`):
  - 256 dial, rings at 101 (outer) and 69 (inner, 24-hour mode);
  - 48 handle, 2 track, 8 center dot;
  - the label under the handle redrawn in `OnPrimary`, clipped to the handle circle;
  - tap and drag.
- `TimeInputFields`:
  - 96×72 hour and minute fields in `DisplayMedium`, with "Hour"/"Minute" supporting text;
  - the 52×72 AM/PM selector, using the token styling: `Outline` border, `TertiaryContainer` when selected.
- `PickerDialogSurface`: a templated control holding Title, Headline, a mode-toggle slot (in the header for date, in the action row for time), content, Cancel/OK, and `IsConfirmEnabled`.
  - Look: `SurfaceContainerHigh`, 28 corners, Level3 shadow.
  - Hosted by the date, time and range dialog templates.
- `PickerFieldController`: the shared field behavior.
- `DialogHost`: see Hosting.

**Public API**

Options types hold the settings once. They are init-only records:
- `MaterialDatePickerOptions`: `SelectedDate`, `DisplayDate`, `MinDate`/`MaxDate`, `IsDateSelectable` (`Func<DateOnly,bool>?`), `IsYearSelectable` (`Func<int,bool>?`), `InputMode`, title text.
- `MaterialTimePickerOptions` and `MaterialDateRangePickerOptions` follow the same pattern.
- The controls expose the same settings as properties. One internal mapping turns a control's properties into its options.

| Type | Role | Key members |
|---|---|---|
| `MaterialCalendar` | inline calendar | `SelectedDate`, `DisplayDate`, the date settings above, `Layout` (`MaterialCalendarLayout`), `InvalidateSelectableDates()` |
| `MaterialDatePicker` | editable field + picker | `SelectedDate`, `Mode` (Docked/Modal), `InputMode`, the date settings above, `Label`, `PlaceholderText`, `IsDropDownOpen`, `SelectedDateChanged` |
| `MaterialDatePickerDialog` | code API | `static Task<DateOnly?> ShowAsync(Visual owner, MaterialDatePickerOptions? options = null, CancellationToken ct = default)` |
| `MaterialTimePicker` | field + dialog | `SelectedTime`, `Is24Hour` (`bool?`, null = culture), `InputMode` (Dial/Text), `Label`, `IsDropDownOpen`, `SelectedTimeChanged` |
| `MaterialTimePickerDialog` | code API | `ShowAsync(owner, MaterialTimePickerOptions?, ct) → Task<TimeOnly?>` |
| `MaterialDateRangePicker` | field + full-screen modal | `SelectedStartDate`, `SelectedEndDate`, the date settings, `SelectedRangeChanged` |
| `MaterialDateRangePickerDialog` | code API | `ShowAsync → Task<MaterialDateRange?>`; `MaterialDateRange` is a `readonly record struct (DateOnly Start, DateOnly? End)` |

**Results:** null means cancelled: Cancel, Esc, Back, a scrim tap, the token cancelling, or the owner leaving the visual tree.

## Hosting

### Avalonia has no dialog host

Avalonia 12.2.1 has no ContentDialog or DialogHost. What it does have:
- `Window.ShowDialog`, which is desktop-only.
- `NavigationPage.PushModalAsync`, which works only if the app is built on NavigationPage.
- `Avalonia.Dialogs`, which holds only a file chooser and the About dialog.

The public `OverlayLayer` (`OverlayLayer.GetOverlayLayer`) exists on every platform, because `Window` and `EmbeddableControlRoot` (used on Android and browser) turn on the visual layers. Our `Base/Window.axaml` and `Base/EmbeddableControlRoot.axaml` already have `PART_VisualLayerManager`.

### Modal host: internal `DialogHost : ContentControl`

Its theme lives in `Controls/DialogHost.axaml`.

**Showing a dialog**
- `ShowAsync<T>(Visual owner, Control content, CancellationToken)` resolves the owner's real TopLevel. When the owner sits inside a native `PopupRoot`, it uses `PopupRoot.ParentTopLevel`, because the popup has no overlay layer.
- The `TaskCompletionSource` uses `RunContinuationsAsynchronously`, so the caller's code doesn't run inside the OK click handler.
- On open, it closes any open light-dismiss popups, not just the field's own docked popup.
- It adds the host to that TopLevel's `OverlayLayer`, then calls `UpdateLayout()` before setting focus.
- It returns through a `TaskCompletionSource`, completed by OK, Cancel, Esc, Back or a scrim tap.

**Layout**
- The host fills the layer, and keeps following the layer's `Bounds` on resize and rotation (`OverlayLayer` is a Canvas). The scrim is a `Scrim32` brush, which also takes pointer input.
- The surface is centered, and full-screen for the range picker.
- The surface is padded by `InsetsManager.SafeAreaPadding` and by the `InputPane.OccludedRect` while typing.

**Focus**
- The surface cycles Tab with `KeyboardNavigation.TabNavigation=Cycle`.
- The host handles `LosingFocus` and cancels a move only when the target is outside the dialog's **logical** tree. Popups the dialog opens itself (the TextBox context menu, the docked month/year menus, overlay popups) live in other layers but are logical children, so they still get focus. This also covers D-pad navigation.
- Unhandled `KeyDown` is swallowed at the host, so Window `KeyBindings`, `HotKeyManager` gestures and access keys don't run commands behind the scrim. A test covers each.
- It saves the focused element on open and restores it on close if it's still attached.

**Back and Esc**
- On Android, Back arrives as an `Escape` key-down first, then `TopLevel.BackRequested`, whether or not the Escape is handled. A dialog that closed on that Escape would leave the request with nothing open, and the app would exit. So Esc is handled on the host on desktop and browser; on Android the host leaves Esc to Back (as the Demo shell does, `Views/MainView.axaml.cs`). The docked popup does the same.
- One static class handler on `TopLevel.BackRequestedEvent` checks the dialog stack for that TopLevel. The stack is kept in a `ConditionalWeakTable`, so a closed TopLevel isn't kept alive. Class handlers run before `PageNavigationHost`'s instance handler, so Back closes the dialog rather than popping a page.
- `DrawerPage` closes on Back only under a `PageNavigationHost` (`PageNavigationSystemBackButtonPressedEvent`); without one, the app handles Back itself.

**Automation:** a peer with `AutomationControlType.Window` and a name. Avalonia 12 has no IsModal or IsDialog flag.

### Docked mode: a `Popup` in the field's template

- Same pattern as the stock pickers: `IsLightDismissEnabled`, bottom placement with flip, `WindowManagerAddShadowHint=False`.
- Esc and Back close it, Back through the same class handler. Focus goes back to the field on close.
- Before the modal opens, any docked popup is closed first, because a native desktop popup draws above the scrim.

### Unverified until tested on an emulator

- Whether Android resizes the view for the soft keyboard on its own.
- How screen readers on Android and browser present the dialog.
- Whether the overlay covers the title bar our `Base/Window` draws.

Task 2b checks these on the Android emulator and in Chrome.

## Delivery

- Branch `m3-picker-controls` from master.
- Tasks are commits on the branch. After task 1a, open a **draft PR** to master, with the owner's OK. CI then runs on every push to the branch, and nothing publishes until the merge.
- Push after each task.
- Run the full suite locally once,, before marking the PR ready.
- The squash-merge publishes 12.5.0.
- After the merge, check that Dependabot's NuGet scan handles the head projects.

## Verification

- **Unit tests:** models (patterns for en-US, de-DE, ja-JP and vi-VN, validation order, the 12/24-hour dial math, range tap logic).
- **Headless tests:**
  - selection, keyboard, OK/Cancel and validation;
  - the dialog host: focus trap, Esc, result;
  - the field opens the picker in each mode;
  - obsolete names render with their variants.
- **Desktop head**, under Xvfb with `--theme`, in Dark, Light and high contrast and in Normal and Compact density:
  - Run both **with and without `--overlay-popups`**; without it is consumers' default.
  - each picker and mode;
  - the time picker in portrait and landscape;
  - the range picker full-screen;
  - a popup (tooltip or menu) opened from inside a dialog, to check it draws above the `DialogHost`.
- **Android head** on an emulator, one API level, with gesture navigation and a display cutout, in both orientations:
  - hardware Back closes dialogs and docked popups;
  - Back with a picker open from a page pushed in the `NavigationPage` sample closes the dialog and keeps the page;
  - the soft keyboard doesn't cover the typed-input fields;
  - safe-area insets.
  - Accessibility tree via `adb shell uiautomator dump`. TalkBack listening only if a device with TalkBack is available.
- **Browser head** in Chrome via Playwright:
  - each picker renders;
  - keyboard and focus trap;
  - browser Back, as defined in task 2b;
  - Playwright accessibility snapshot of a dialog.
- A final before/after set for the PR and for #85.

## Tasks

Ordered task files: `m3-pickers-1a-*.md` through `m3-pickers-7-*.md` in this folder. Each task starts by merging master into this branch, is planned in its own session, and ends with a build, targeted tests, one review and a commit; delete its file when done. Delete this overview in the release task.
