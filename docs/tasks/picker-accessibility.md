# Picker accessibility follow-ups

Found while verifying the M3 pickers (#85) on an Android emulator with `uiautomator dump`; TalkBack wasn't driven.

- The page behind an open `DialogHost` stays in the accessibility tree, so TalkBack may reach it. Check with TalkBack; if it can, hide the layer's siblings from automation while a dialog is open (restore on close).
- `WeekdayRow` labels dump by their narrow text ("S", "M") although their automation names are the full day names. Check what TalkBack reads; if it's the narrow text, find how Avalonia's Android peer picks text over the name.
