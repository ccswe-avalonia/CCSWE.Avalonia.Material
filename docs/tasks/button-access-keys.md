# Access keys on button-like controls

The `Button`, `ToggleButton`, `RepeatButton`, `CheckBox`, `RadioButton`, `ToggleSwitch` and `MaterialFloatingActionButton` themes don't set `RecognizesAccessKey="True"` on their content presenter, so `Content="_Save"` shows the underscore and Alt+S does nothing. Fluent sets it on these templates; our `Label`, `HyperlinkButton`, `DropDownButton`, `SplitButton`, `GroupBox` and `HeaderedContentControl` themes already do.

- Set `RecognizesAccessKey="True"` on each theme's `PART_ContentPresenter`.
- Test: an access key on each control raises its click or toggles it (`DialogHostTests` drives access keys with `AccessText`).
