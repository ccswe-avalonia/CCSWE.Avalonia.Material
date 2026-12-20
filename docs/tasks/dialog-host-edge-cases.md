# DialogHost and picker edge cases

Found in the M3 picker review (#85); each is rare. Fix when touching `DialogHost` or `PickerFieldController`, with a test each.

- Arrow keys the dialog doesn't handle (focus on OK, no XY target) reach the window's `KeyDown` handlers behind the scrim. Mark them handled after default navigation, or document it next to the text-key note.
- `OwnerThemeVariant` and `FlowDirection` are copied at open; an OS theme change while a dialog is open leaves the old palette. Follow the owner's `ActualThemeVariant` until close.
- When the owner is in a flyout that `CloseLightDismissPopups` closes, both focus restores are skipped and focus ends up nowhere. Fall back to the popup's placement target.
- The scrim closes the dialog on right and middle clicks, and on a press that starts on the scrim and is released over the content. Check `InitialPressMouseButton` and the release point.
- `PickerFieldController.Open` is `async void`: a faulted show task or a throwing apply (a consumer's change handler) reaches the dispatcher unhandled.
- A tap on a picker's calendar button clears focus, so a mouse user doesn't get focus back on the field after closing (keyboard opening with Alt+Down does). Limit the clear to touch and pen if it matters.
- The full-screen range picker on Android leaves the status and navigation bar strips showing the scrim; let the full-screen surface extend under the insets and pad its content.
