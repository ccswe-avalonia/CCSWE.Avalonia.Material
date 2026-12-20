# Picker localization gaps

Found in the M3 picker review (#85).

- `DateInputField.OnTextInput` and `DateInputFormat.ExtractDigits` accept only ASCII `0-9`, so Persian or Arabic digits from a native keyboard (۱۸) are dropped. Map Unicode decimal digits (`CharUnicodeInfo.GetDecimalDigitValue`) to ASCII before filtering.
- `TimeModel.Format` with `Is24Hour = false` on a 24-hour culture uses `h:mm tt`, which puts the period last even where the culture puts it first (ja-JP: 午後 2:05). The dialog always shows `StringTimePickerAm`/`Pm`, so the field and dialog can differ. Derive the 12-hour pattern from the culture's `ShortTimePattern` instead.
- The year range is fixed at 1900–2100 (`CalendarModel.DefaultMinYear`/`DefaultMaxYear`): a `MinDate` before 1900 can't be reached, and one after 2100 leaves no selectable month. Compose exposes `yearRange`; add a year-range property to `MaterialCalendar`, both date fields and both options types.
