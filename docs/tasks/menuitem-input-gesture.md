# Keyboard shortcuts in menu items

The `MenuItem` theme (`Controls/Menu.axaml`) has no part for `InputGesture`, so a menu item never shows its shortcut, though the TextBox and SelectableTextBlock context menus set one (Ctrl+X, Ctrl+C, Ctrl+V). Fluent shows it in a trailing column.

- Show `InputGesture` right-aligned before the submenu chevron, in the M3 trailing-text style (`LabelLarge`, `OnSurfaceVariant`). Check the role's contrast in all four themes: the menu row is one of the places `OnSurfaceMuted` was left out because it failed.
- Hide the part when there's no gesture, and keep the row's layout unchanged when the item is disabled.
- Test: the text appears with a gesture and is absent without one. Add a gesture to a Demo menu.
