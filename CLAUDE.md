# MagGlow

Windows app (C#, WPF) for Secretlab MAGRGB light strips. The README explains the app and its files.

## Design

It should feel like something Apple made.

- The top bar has one switch: power. Preferences go in the Settings sheet behind the gear.
- Don't add anything that looks like a button but isn't one.
- Reuse the styles in `MagGlow/App.xaml`. Text uses British spelling ("Colour").
- Every colour needs a value for light and dark in `MagGlow/Appearance.cs`. Use its names, never fixed colours, and look at both modes.
- Closing the window hides MagGlow next to the clock. Only **Exit** in that menu quits.

## Working on a change

1. Work on a branch, not on `main`.
2. Use the `check` skill, and `update-readme` if users can see the change. Don't wait to be asked.
3. Add a line under **Unreleased** in `CHANGELOG.md` if users will notice the change. Say what it means for them, not how the code works.
4. Install it so the user can try it.
5. Don't offer a release after every change. Finished changes wait under **Unreleased** until there are a few worth releasing together. Suggest one sooner only for an important fix. Publishing always needs a yes, or the words "ship it".

Explain things in short, plain language.

## Installing

Run `install.ps1` in the user's own terminal. AppData folders made by other tools can end up in a private copy that Windows doesn't see. Then check that one copy is running and says "Connected".

If a test changes the real lights, say so first and put them back afterwards.
