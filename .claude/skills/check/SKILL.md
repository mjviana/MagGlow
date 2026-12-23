---
name: check
description: Lint and test MagGlow. Use after changing the app's code, look or scenes, and when asked to test it, lint it or check that everything still works. Publishes nothing and doesn't touch the real lights.
---

# Check

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .claude/skills/check/scripts/check.ps1
```

It lints the code, then tests the connection code and the interface with a simulated strip. It ends with `EVERYTHING PASSED` or a list of what failed, and prints the folder with the screenshots.

1. New behaviour needs a check of its own. Interface: `TakeShots()` in `MagGlow/MainWindow.Capture.cs`. Everything else: `MagGlow.Tests/Program.cs`.
2. Look at the screenshots of every screen that changed. The script can't tell whether something looks good.
3. Fix what fails and run it again. `dotnet format whitespace MagGlow.slnx` fixes layout. Don't switch off a lint rule or remove a check just to pass. Rules that don't suit this app are listed with a reason in `.editorconfig`.

Say what passed, what failed and what these checks can't cover, such as the real strip.
