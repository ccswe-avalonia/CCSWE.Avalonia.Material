# M3 pickers 4b: Docked date picker

Part of #85. Read `m3-pickers.md` (decisions, conventions, architecture, hosting, verification) first; plan this task in its own session.

- the field's Docked mode: a popup holding `MaterialCalendar` with `Layout="Docked"` (task 3 built the month and year menus), plus Cancel/OK.
- `MaterialDatePicker.ShowPicker` shows the modal dialog for `Mode="Docked"` until this task: replace that with the popup, through `PickerFieldController`.
