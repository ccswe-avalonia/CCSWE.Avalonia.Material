# M3 pickers 1a: Conventions and the Material* rename

Part of #85. Read `m3-pickers.md` (decisions, conventions, architecture, hosting, verification) first; plan this task in its own session.

- Write the custom-control conventions into `CLAUDE.md`, including the updates to existing rules.
- Turn on `GenerateDocumentationFile`.
- Add the root `Strings.axaml`, and move the two picker strings into it.
- Rename the existing controls to `Material*` and move them into feature folders.
- Obsolete forwarders, per "Renaming the existing controls" and "Keeping the old names working" under Conventions. First check whether `AVLN5001` fires on type references.
- Test: each obsolete name renders with the new theme, including the variant classes.
- Update the Demo, README and tests.
