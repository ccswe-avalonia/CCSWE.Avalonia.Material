# M3 pickers 5: Time picker

Part of #85. Read `m3-pickers.md` (decisions, conventions, architecture, hosting, verification) first; plan this task in its own session.

- `ClockDial` and `TimeInputFields`, with their dimension keys; a digit typed into a full field replaces by caret position (Compose's `isReplacingTwoDigits`) before `TimeModel.EnterHour`/`EnterMinute`;
- the dialog in portrait and landscape layouts;
- `MaterialTimePickerDialog` and the `MaterialTimePicker` field.
