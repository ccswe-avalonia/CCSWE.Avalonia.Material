# M3 pickers 3: MaterialCalendar

Part of #85. Read `m3-pickers.md` (decisions, conventions, architecture, hosting, verification) first; plan this task in its own session.

- `MaterialCalendar`, both layouts, keyboard navigation, automation peer.
- `MonthGrid` and its dimension keys.
- The weekday row shortens `CalendarModel.WeekdayNames`; `NarrowDayNameConverter` decides from `CurrentCulture`, so give it the model's culture when the two can differ.
