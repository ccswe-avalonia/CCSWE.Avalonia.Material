# M3 pickers 7: Release

Part of #85. Read `m3-pickers.md` (decisions, conventions, architecture, hosting, verification) first; plan this task in its own session.

- README, NuGet README, `CLAUDE.md` intro, `MIGRATION.md` (the `Material*` rename and the obsolete names) and the audit doc. The docs say the Avalonia pickers are themed as close as they go, and to prefer `Material*` for M3.
- `version.json` 12.4 → 12.5.
- Demo screenshots.
- Member order (`CLAUDE.md` § Class member order: each group alphabetized regardless of access) in the branch's new files that still group methods by access: `DialogHost`, `CalendarCell`, `CalendarModel`, `DateInputField`, `DatePickerContent`, `MaterialCalendar`, `MaterialDatePicker`, `ModeSwitchPanel`, `MonthGrid`. One commit, moves only.
- One review of the whole branch diff against master (`git diff master...`) by a fresh reviewer that gets the code, not earlier conclusions; on top of each task's own review. Fix its findings, then run the full test suite once locally before taking #86 out of draft.
- The final PR.
- Comment on #85 and close it.
