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
- **Value types:** `DateOnly?` / `TimeOnly?`. The range field's start and end are `DateOnly?`; the range dialog returns both dates or nothing.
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
- Template-part types stay internal until there is a reason to make them public: `MonthGrid`, `DateInputField`, `ClockDial`, `TimeInputFields`, `PeriodSelector`, `PickerDialogSurface`, `PickerFieldController`, `DialogHost`. Making one public later doesn't break anyone. The docs say the public controls can't be re-templated with those parts yet.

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
  - validation in M3's order (pattern, then year range, then not allowed, then a date before the given start as `InvalidRange`), returning error codes;
  - the weekday row (`WeekdayRow`, shared by `MaterialCalendar` and the range list) shortens `WeekdayNames` with `NarrowDayNameConverter.Shorten`, the converter's rule applied to the model's culture.
- `TimeModel`:
  - 12/24-hour mapping and AM/PM;
  - dial angle ↔ value: minutes snap to 5 on tap and to 1 on drag;
  - typed-input rules: at most 2 digits, valid ranges, and moving to minutes automatically;
  - keyboard steps that wrap (12-hour keeps AM/PM), and the field text: the culture's short time, or `HH:mm`/`h:mm tt` when `Is24Hour` overrides it.
- `RangeSelection`: M3's tap logic (new start, end, or reset) and range order.

**Internal visual parts**
- `MonthGrid` (task 3): one month of `MonthGridDay` cells on 6 rows of 7, blank outside the month; 48 cells with 40 circles (`MaterialCalendar*` density keys); today outlined. Used by `MaterialCalendar` and by the range picker's month list.
  - Keyboard (WAI-ARIA date grid): one Tab stop (the selected day, else today, else the first selectable day); arrows ±1 day and ±1 week, Home/End to the week's ends, PageUp/PageDown a month, with Shift a year; Enter/Space select. Moves skip unselectable days and raise `NavigateRequested` when they leave the month.
  - Cell looks: `M3DateCellTheme` and `M3YearCellTheme` (`Controls/CalendarCells.axaml`, Button-targeted, keyed on `:selected`/`:today`) are the base of both the stock `CalendarDayButton`/`CalendarButton` themes and the `MonthGridDay`/`YearCell` themes. They ship with them as one merged resource group so `BasedOn` resolves.
  - `MaterialCalendar` pages with a `TransitioningContentControl` (`PageSlide`, a new `MonthGrid` per month), the header arrows, PageUp/PageDown and a horizontal swipe (`SwipeGestureRecognizer`).
  - Range states (task 6, `SetRange`): the ends are selected; a `SecondaryContainer` band the circle's height runs between them, through the days between (`:in-range`, named "In range") and the inner halves of the ends (`:range-start`/`:range-end`), only when the range spans more than one day. The days fill the row (`:range`) so the band is continuous.
- `RangeCalendar` (task 6): the range picker's picker mode. A `WeekdayRow` above a virtualized list of `RangeMonth`s (month title + `MonthGrid`) from the model's first to last month. One Tab stop: the start, else the month at the top's Tab stop; arrows that leave a month scroll to the next.
- `DateInputField` (task 4a): a `TextBox` styled by the TextBox themes (`StyleKeyOverride`), holding up to 8 digits with the pattern's delimiters inserted as the digits before them complete, and the model's error codes shown through `DataValidationErrors` (incomplete text only once focus leaves). Shows `Label` while empty and unfocused, the pattern while focused (no floating label), and is named "label, pattern". It is the editable field of `MaterialDatePicker` and the typed-input mode of the dialog, so typed input is built once.
- `DatePickerContent` (task 4a): the modal dialog. Its template is a `PickerDialogSurface` with the mode toggle in the header and a `ModeSwitchPanel` holding the modal `MaterialCalendar` and a `DateInputField` that shares the calendar's `CalendarModel`. One selection for both modes; a typed date shows its month in the calendar; OK is enabled while the selection holds a date; Enter in the field confirms. The new mode's part takes focus after the next layout, since it was hidden.
- `ModeSwitchPanel` (task 4a): Compose's `DatePickerDisplayModeAnimation` (the second child slides up from its height and fades in, the first fades and moves up 48; the height follows, clipped), driven by one `Progress` with a `DoubleTransition`. At rest only the active child is visible.
- `ClockDial` (task 5; `Control` + `Render`):
  - 256 dial (`MaterialTimePicker*` density keys), rings at 101/256 (outer) and 69/256 (inner, 24-hour mode);
  - 48 handle, 2 track, 8 center dot;
  - the labels under the handle redrawn in `OnPrimary`, clipped to the handle circle;
  - a tap snaps minutes to 5, a drag to 1; lifting the pointer on the hour dial raises `HourPicked`;
  - keys: Up/Right +1, Down/Left −1, PageUp/PageDown ±5 minutes, Enter on hours raises `HourPicked`;
  - its automation peer is a range value named "Select hour" or "Select minutes".
- `PeriodSelector` (task 5): AM/PM toggle buttons, vertical (52 wide) or horizontal (landscape); `Outline` border, `TertiaryContainer` when selected.
- `TimeInputFields` (task 5): 96×72 `TimeInputBox` hour and minute fields with "Hour"/"Minute" supporting text that shows the error while the entry is out of range (the time keeps its last valid value), and a `PeriodSelector` in 12-hour mode. `TimeInputBox` takes digits only; a digit typed into a full field replaces the digit at the caret, and focus that doesn't come from a pointer selects the text.
- `TimePickerContent` (task 5): the time dialog. A `PickerDialogSurface` with the `Time` class (no headline row or divider) and the mode toggle in the action row, holding the hour and minute selectors, the `PeriodSelector` and the `ClockDial`, or `TimeInputFields` in text mode. One `TimeModel` for both modes; the new mode's part takes focus after the next layout; Enter in a field confirms. `:landscape` (dial on the right, period selector under the selectors) when the dialog host's viewport is wider than tall, shorter than `MaterialTimePickerLandscapeMaxHeight` and at least `MaterialTimePickerLandscapeMinWidth` wide. OK keeps the given time's seconds while its hour and minute are unchanged.
- `DateRangePickerContent` (task 6): the range dialog. A `PickerDialogSurface` with the `Range` class (TitleLarge "Start date – End date" headline) and the mode toggle in the header, holding a `RangeCalendar` and start and end `DateInputField`s (end checked against the start) in a `ModeSwitchPanel`. One `RangeSelection` for both modes; OK needs both dates; Enter in a field confirms. `:fullscreen` when the window's client size is under `MaterialDateRangePickerFullScreenMaxWidth` wide or `MaxHeight` tall (not the dialog host's viewport, which the soft keyboard shrinks): the content fills the viewport and the surface gets the `FullScreen` class, plus `Landscape` (`:landscape`) when the window is wider than tall; otherwise a centered dialog with a fixed width and list height.
- `PickerDialogSurface`: a templated control holding Title, Headline, a mode-toggle slot (in the header for date, in the action row for time), content, Cancel/OK, and `IsConfirmEnabled`. Controls set as `Headline` or `ModeToggle` are its logical children, so a template that sets them gets its `TemplateBinding`s and `/template/` styles.
  - Look: `SurfaceContainerHigh`, 28 corners, Level3 shadow.
  - `FullScreen` class: a top bar with Close (cancels) and Save (confirms, follows `IsConfirmEnabled`) instead of Cancel/OK, no corners or shadow, the header indented past Close. With `Landscape`, the header is a `PickerDialogLandscapeHeaderWidth` column left of the content, without the divider.
  - Hosted by the date, time and range dialog templates.
- `PickerFieldController<T>` (task 4a): the shared field behavior. One picker at a time, the field's `IsDropDownOpen` kept in step, cancelled by `IsDropDownOpen = false` or the field leaving the tree, the result applied on OK, and focus back on the field's text box if the field had it on opening. The calendar button clears focus first (pressing it focuses the text box around it, which would bring up the soft keyboard on close).
- `DialogHost`: see Hosting.

**Public API**

Options types hold the settings once. They are init-only records:
- `MaterialDatePickerOptions`: `SelectedDate`, `DisplayDate`, `MinDate`/`MaxDate`, `IsDateSelectable` (`Func<DateOnly,bool>?`), `IsYearSelectable` (`Func<int,bool>?`), `InputMode`, title text.
- `MaterialTimePickerOptions` and `MaterialDateRangePickerOptions` follow the same pattern.
- The controls expose the same settings as properties. One internal mapping turns a control's properties into its options.

| Type | Role | Key members |
|---|---|---|
| `MaterialCalendar` | inline calendar | `SelectedDate`, `DisplayDate`, the date settings above, `Layout` (`MaterialCalendarLayout`: Modal = month-year button and year grid; Docked = month and year menus), `SelectedDateChanged`, `InvalidateSelectableDates()` |
| `MaterialDatePicker` | editable field + picker | `SelectedDate`, `Mode` (Modal/Docked, Modal by default), `InputMode` (`MaterialDateInputMode`: Calendar/Input; modal only), the date settings above, `Label`, `IsDropDownOpen`, `SelectedDateChanged`; Outlined, or Filled with the `Filled` class; Alt+Down opens the picker |
| `MaterialDatePickerDialog` | code API | `static Task<DateOnly?> ShowAsync(Visual owner, MaterialDatePickerOptions? options = null, CancellationToken ct = default)` |
| `MaterialTimePicker` | read-only field + dialog | `SelectedTime`, `Is24Hour` (`bool?`, null = culture), `InputMode` (`MaterialTimeInputMode`: Dial/Text), `Label`, `IsDropDownOpen`, `SelectedTimeChanged`; no `Mode` (M3 has no docked time picker); a click, Enter, Space or Alt+Down opens the dialog |
| `MaterialTimePickerDialog` | code API | `ShowAsync(owner, MaterialTimePickerOptions?, ct) → Task<TimeOnly?>` |
| `MaterialDateRangePicker` | two editable fields + picker | `SelectedStartDate`, `SelectedEndDate` (`DateOnly?`), `DisplayDate`, `MinDate`/`MaxDate`, `IsDateSelectable`, `InputMode`, `StartLabel`/`EndLabel`, `IsDropDownOpen`, `SelectedRangeChanged` (once when the picker sets both); the fields stack under `MaterialDateRangePickerStackWidth`; the calendar button or Alt+Down opens the picker |
| `MaterialDateRangePickerDialog` | code API | `ShowAsync(owner, MaterialDateRangePickerOptions?, ct) → Task<MaterialDateRange?>`; `MaterialDateRange` is a `readonly record struct (DateOnly Start, DateOnly End)`; full-screen in a compact window |

**Results:** null means cancelled: Cancel, Esc, Back, a scrim tap, the token cancelling, or the owner leaving the visual tree.

## Hosting

### Avalonia has no dialog host

Avalonia 12.2.1 has no ContentDialog or DialogHost. What it does have:
- `Window.ShowDialog`, which is desktop-only.
- `NavigationPage.PushModalAsync`, which works only if the app is built on NavigationPage.
- `Avalonia.Dialogs`, which holds only a file chooser and the About dialog.

The public `OverlayLayer` (`OverlayLayer.GetOverlayLayer`) exists on every platform, because `Window` and `EmbeddableControlRoot` (used on Android and browser) turn on the visual layers. Our `Base/Window.axaml` and `Base/EmbeddableControlRoot.axaml` already have `PART_VisualLayerManager`.

### Modal host: internal `DialogHost` (task 2b)

`Dialogs/DialogHost.cs`, theme `Controls/DialogHost.axaml`; the chrome is `PickerDialogSurface`. `DialogHost.ShowAsync<T>(owner, content, confirm, ct)` returns `confirm()` on `ConfirmRequestedEvent` and null on `CancelRequestedEvent`, Esc, Back, a scrim tap, the token, or the owner leaving the tree.

**Opening**
- Resolves the owner's window (`PopupRoot.ParentTopLevel` from inside a native popup) and adds the host to its `OverlayLayer`.
- Takes the owner's theme variant and `FlowDirection` (the overlay would otherwise take the window's), then closes open light-dismiss popups, flyouts and context menus, found by walking the tree: `TopLevel.OpenedPopups` arrived in Avalonia 12.1, and the library builds against 12.0. An owner inside one of them leaves the tree as it closes, so the dialog then doesn't watch the owner.
- Focuses the innermost visible part marked `DialogHost.IsInitialFocusScope` that is focusable or holds a focusable element (the time dialog's dial or text fields inside the surface's content), else the first focusable element in the dialog, else the host itself. On close, restores the previous focus, then removes the host; when the window closes under it, the host completes without removing itself from the detaching layer.

**Layout**
- The scrim fills the layer, system bars and cutout included, and follows the layer's `Bounds`.
- The content is inset by `SafeAreaPadding`, plus `InputPane.OccludedRect.Height` while the pane is open, and scrolls when it doesn't fit (landscape with the keyboard). The focused element is brought into view when the pane opens.

**Keys and focus**: static class handlers on `TopLevel` act on the window's topmost dialog, never on a `PopupRoot` (events in a popup bubble through the `Popup` to the window, so a ComboBox sees its Esc first).
- `GettingFocus` redirects focus outside the dialog's logical tree to its first focusable element (or the host). Popups the dialog opens are logical descendants, so they keep focus.
- Unhandled `KeyDown` is swallowed, except Tab and the arrow keys, so keyboard and D-pad navigation still work, and keys with text (no Ctrl, Alt or Meta) sent by a `TextBox`: X11 and Windows attach a key's text to its key down, so a handled one types nothing. Esc cancels.
- `KeyBindings` and `HotKeyManager` gestures run before `KeyDown`, walking up visual parents from the focused element. On open, the host adds a no-op binding to the window's `VisualLayerManager` for each gesture bound above it; walks from the dialog (`OverlayLayer`) and from its overlay popups (an internal popup layer) both reach it first. The shadow of a bound Esc does the dialog's Esc: it closes the dialog's topmost open popup, else the dialog.
- A lone Alt key-up is swallowed, so the main menu doesn't open.

**Back**
- A `BackRequested` class handler cancels the topmost dialog; class handlers run before `PageNavigationHost`'s, so a page isn't popped.
- On Android, Back arrives as an `Escape` (Avalonia maps `KEYCODE_BACK` to `Key.Escape`), then `BackRequested`, whether or not the Escape was handled; a keyboard's Esc arrives alone. So the Escape acts (closing a popup in the dialog, or the dialog), and a `BackRequested` within a second of it is consumed: one Back closes one layer.
- Desktop raises `BackRequested` for Alt+Left and mouse button 4 too. Avalonia.Browser 12.2.1 never raises it.
- `DrawerPage` closes on Back only under a `PageNavigationHost` (`PageNavigationSystemBackButtonPressedEvent`); without one, the app handles Back itself.

**Automation:** a peer with `AutomationControlType.Window`, named by the content's `AutomationProperties.Name` (the surface's `Title`). Avalonia 12 has no IsModal or IsDialog flag.

### Docked mode: a `Popup` in the field's template

- Same pattern as the stock pickers: `IsLightDismissEnabled`, bottom placement with flip, `WindowManagerAddShadowHint=False`.
- Built in task 4b for the date field: `PART_Popup` holds a `PickerDialogSurface` with the `Docked` class (no header, large corners) around the docked `MaterialCalendar`, so Cancel/OK come from the surface. The field opens it through `PickerFieldController`; OK returns the calendar's date, and Cancel, Esc, Back, light dismiss and `IsDropDownOpen = false` keep the field's date. Picking a day doesn't commit.
- Focus moves to the calendar's tab stop after the popup's first layout; Tab cycles inside the popup; focus goes back to the field's text box on close.
- Esc the calendar leaves unhandled (no menu or year grid open) closes the popup. Back while it's open closes it. `BackAfterEscape` (internal, shared with `DialogHost`) records the Escape that closed a layer on Android, and consumes the `BackRequested` that follows it, so one Back closes one layer.
- A click outside closes the popup (light dismiss) before it reaches anything else, so a modal can't open over it by pointer.

### Checked in task 2b

- Android (pixel6-api36.1, portrait and landscape): Back closes the dialog and keeps the page; with the dialog's ComboBox open, Back closes only the dropdown; a scrim tap doesn't reach the control under it; the dialog stays above the keyboard; the scrim covers the cutout and system bars; a hardware Esc (`keyevent 111`) closes the dialog. The uiautomator dump shows the dialog named by its title, and the page's nodes behind it stay in the tree. TalkBack is on the image but wasn't driven.
- Desktop (Xvfb, with and without `--overlay-popups`) and Chrome: Esc, Tab cycling, the scrim, and a ComboBox and ToolTip drawing above the dialog. The Demo's window under Xvfb draws no title bar, so covering `Base/Window`'s title bar wasn't checked.
- The browser head has no accessibility tree (Avalonia.Browser has no accessibility bridge).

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
  - Whether TalkBack can reach the page behind an open dialog (its nodes stay in the tree).
  - The weekday labels (`WeekdayRow`) appear in the uiautomator dump by their narrow text ("S", "M"), not the full day names set as their automation names.
- **Browser head** in Chrome via Playwright:
  - each picker renders;
  - keyboard and focus trap;
- A final before/after set for the PR and for #85.

## Tasks

Ordered task files: `m3-pickers-1a-*.md` through `m3-pickers-7-*.md` in this folder. Each task starts by merging master into this branch, is planned in its own session, and ends with a build, targeted tests, one review and a commit; delete its file when done. Delete this overview in the release task.
