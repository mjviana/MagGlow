---
name: update-readme
description: Bring MagGlow's README up to date, including its text, screenshots and demo video. Use after a change that users can see or that affects setup, settings or files, and when asked to update the README, pictures or video. Publishes nothing.
---

# Update the README

1. **Text.** Compare the changes with `README.md` and update what is no longer true or is missing. Keep it friendly, short and free of jargon, with British spelling.
2. **Pictures.** If anything visible changed, make new ones. This takes about three minutes, so run it in the background:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .claude/skills/update-readme/scripts/pictures.ps1
   ```

   It uses demo mode, rewrites the pictures and video in `docs` and prints the path of a contact sheet.
3. **Look** at the contact sheet and at any new picture before going on.

Good to know:

- A new screen needs a still in `Record()` in `MagGlow/MainWindow.Capture.cs`, its name in `scripts/pictures.js`, and a place in the README.
- `theme.webp` is made from the JSON example in the README, so the two always match.
- `docs/motions` is not made by this script. It only needs changing if the motions change.
- Pictures must not show anything from the user's own screen or strip.
