# M3 migration status (Base/ forks → hand-rolled M3)

Single source of truth for Phase B: which controls are hand-rolled to M3, which are
interim forks, and which are verified in the Demo. Update this **per control** as you go.

**States**
- ✅ **M3** — hand-rolled M3 ControlTheme in `Controls/`, owns `{x:Type}`, no `Base/` fork left.
- 🔶 **Partial** — M3 themes exist for *classed/styled* use, but the plain `{x:Type}` default
  is still the `Base/` fork (e.g. a bare `<Button>` falls back to forked-Simple).
- 🏗 **Infra (recolored)** — structural infra; kept as a `Base/` fork but recolored to M3 tokens.
- ⬜ **Forked** — verbatim Simple fork, not yet touched.

**Verified** = rendered and visually checked in the Demo (note how).

## Status

| Control | State | Verified | Notes |
|---|---|---|---|
| Button | ✅ M3 | classed ✓ | keyed M3 variants (incl. Destructive) + `{x:Type Button}` default = Filled; `Base/Button` deleted |
| TextBox | ✅ M3 | classed ✓ | keyed M3 variants + `{x:Type TextBox}` default = Outlined; `Base/TextBox` deleted |
| DrawerPage | ✅ M3 | ✓ (demo shell) | full `{x:Type DrawerPage}` ControlTheme: M3 template + SurfaceContainerLow pane/header/footer, Surface bars, Scrim32 backdrop, 360/80 widths, baked-in PART_PaneDivider (1dp OutlineVariant seam, placement-aware, hidden in Overlay); nav drawer + rail item themes; `Base/DrawerPage` deleted |
| ScrollBar | ✅ M3 | ✓ 2026-06-05 | thin pill thumb, no arrows; `Base/ScrollBar` deleted |
| AutoCompleteBox, CheckBox, ComboBox, Card, Expander, ListBox, Menu, NumericUpDown, ProgressBar, RadioButton, Slider, TabControl, TabStrip, ToggleButton, ToggleSwitch, TreeView | ✅ M3 | mostly ✓ | owned `{x:Type}` (Card via `theme:MaterialCard` + `Border.Card` classes); no `Base/` fork |
| Window, WindowDrawnDecorations | 🏗 Infra | ✓ (boots) | `Base/Window` recolored to M3 tokens; chrome stays forked |
| PopupRoot, OverlayPopupHost, EmbeddableControlRoot, ThemeVariantScope | 🏗 Infra | runs | recolored to M3 (Surface/OnSurface); pure plumbing, stay forked |
| TextSelectionHandle | 🏗 Infra | runs | selection grabber recolored to Primary; stays forked |
| SplitView, WindowDrawnDecorations | 🏗 Infra | runs | recolored to M3 (SurfaceContainerLow pane, Scrim light-dismiss; Outline window border, PrimaryFill fullscreen bar); stay forked |
| AdornerLayer, PathIcon, TransitioningContentControl, WindowNotificationManager | ⬜ Forked | runs | pure plumbing, no color refs; stay near-verbatim |
| FlyoutPresenter | ✅ M3 | — | M3 flyout/menu surface (SurfaceContainer + OutlineVariant, extra-small corners); fork deleted |
| RepeatButton | ✅ M3 | — | transparent w/ surface state-layer tints, OnSurfaceVariant, disabled 0.38; fork deleted |
| ScrollViewer | ✅ M3 | ✓ (every page) | transparent track + transparent corner filler (pairs with the thin overlay ScrollBar); dropped dead SimpleMenuScrollViewer; `Base/ScrollViewer` deleted |
| ToolTip | ✅ M3 | — | InverseSurface chip, ExtraSmall corners, fade-in on :open; `Base/ToolTip` deleted |
| HyperlinkButton, DropDownButton, SplitButton | ✅ M3 | — | hand-rolled M3 (Accent link; Tonal pill + dropdown chevron / split); forks deleted |
| CommandBar (+ Button / ToggleButton / Separator) | ✅ M3 | — | SurfaceContainer toolbar, OnSurfaceVariant content, M3 state layers (8/12%), toggle→SecondaryContainer, overflow popup = M3 menu surface; `Base/CommandBar` deleted |
| GroupBox | ✅ M3 | — | M3 outlined container, header LabelLarge OnSurfaceVariant, MediumCorner; `Base/GroupBox` deleted |
| Label | ✅ M3 | — | OnSurface, BodyLarge, disabled 0.38; `Base/Label` deleted |
| SelectableTextBlock | ✅ M3 | — | OnSurface, selection PrimaryContainer/OnPrimaryContainer; `Base/SelectableTextBlock` deleted |
| GridSplitter | ✅ M3 | — | OutlineVariant divider, Outline on hover, Primary preview; `Base/GridSplitter` deleted |
| PipsPager | ✅ M3 | — | OutlineVariant pips, Primary selected, M3 icon nav buttons; `Base/PipsPager` deleted |
| ItemsControl, HeaderedContentControl | ✅ M3 | — | structural; OnSurface foreground default; forks deleted |
| RefreshContainer, RefreshVisualizer | ✅ M3 | — | RefreshVisualizer spinner → Primary, transparent bg; forks deleted |
| NotificationCard | ✅ M3 | — | neutral snackbar default + full status mapping (info/success/warning/error → *Container/On*Container); `Base/NotificationCard` deleted |
| ContentPage, CarouselPage, Carousel | ✅ M3 | — | Surface page hosts; forks deleted |
| TabbedPage | ✅ M3 | — | M3 primary tabs: Primary indicator/label, OnSurfaceVariant unselected, surface state layers, 3dp rounded indicator; fork deleted |
| NavigationPage | ✅ M3 | — | M3 top app bar: SurfaceContainer bar, OnSurface TitleLarge header, circular back-button state layers, Primary focus ring; fork deleted |
| Calendar, CalendarButton, CalendarDayButton, CalendarItem, CalendarDatePicker, MaterialCalendar | ✅ M3 | ✓ (Date / Time page) | M3 docked date picker: 48 cells with 40 circles, one-letter weekdays (`NarrowDayNameConverter`), dropdown header + end-grouped prev/next, 72×36 month/year pills; outlined field with a trailing icon button opening a SurfaceContainerHigh popup. Day and month/year cells derive from `M3DateCellTheme` / `M3YearCellTheme` (`Controls/CalendarCells.axaml`), shared with `MaterialCalendar` |
| MaterialDatePicker, MaterialDatePickerDialog | ✅ M3 | ✓ (Date / Time page) | M3 date input field (TextBox themes, trailing calendar button) and modal date picker: SurfaceContainerHigh dialog with headline and edit/date-range mode toggle, the modal `MaterialCalendar`, the typed field (24,10,24,0 padding), Compose's mode-switch motion; docked mode: the docked `MaterialCalendar` with Cancel/OK in a popup below the field (large corners, no header) |
| MaterialDateRangePicker, MaterialDateRangePickerDialog | ✅ M3 | ✓ (Date / Time page) | M3 start and end date fields (TextBox themes, trailing calendar button on the end field, stacked when narrow) and modal date range picker: TitleLarge start–end headline, a virtualized month list with a SecondaryContainer range band, the typed start and end fields; full-screen (Close and Save top bar, no corners; header in a left column when landscape) in a compact window |
| MaterialTimePicker, MaterialTimePickerDialog | ✅ M3 | ✓ (Date / Time page) | M3 time input field (read-only, TextBox themes, trailing clock button) and modal time picker: SurfaceContainerHigh dialog with the mode toggle in the action row; hour/minute selectors (PrimaryContainer when active), AM/PM selector (TertiaryContainer), the 256 clock dial with an inner 24-hour ring; text mode with 96×72 fields and supporting text; landscape when the window is too short |
| DatePicker, TimePicker, DateTimePickerShared | ✅ M3 | ✓ (Date / Time page) | M3 Expressive ScrollField wheels (52 rows, SurfaceContainerLowest fields, Outline / OnSurface items, no band) with Cancel / OK text buttons; outlined field with a trailing icon. Removed keys: `DateTimeFlyoutBorderThickness`, `DateTimeFlyoutBorderPadding`, `M3DateTimePickerButton`, `M3DateTimePickerUpButton`, `M3DateTimePickerDownButton`, `{Date,Time}PickerFlyoutPresenter{ItemHeight,HighlightHeight,AcceptDismissHostGridHeight,ItemPadding}`, `DatePickerFlyoutPresenterMonthPadding`, `DatePickerSpacerThemeWidth` |

## How "done" is defined

A control is ✅ **M3** when: (1) a hand-authored `Controls/<X>.axaml` provides its M3 theme
(owning `{x:Type X}` where applicable), (2) the `Base/<X>.axaml` fork is **deleted**, and
(3) it's verified in the Demo. The `Base/` folder is the live "pending/partial" queue; this
table records the **verified** status the folder split can't show (and flags the 🔶 partials
that exist in both folders).
