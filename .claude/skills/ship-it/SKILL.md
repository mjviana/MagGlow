---
name: ship-it
description: Publish MagGlow to GitHub, from commit to release. Runs the check and update-readme skills first. Use only when the user says "ship it" or clearly asks to publish, push or release.
---

# Ship it

"Ship it" is the go-ahead for everything below, so don't ask again. Stop and explain only if a check fails, private data turns up, or this would publish something the user hasn't heard about.

## 1. Prepare

1. If the app changed since the last release, raise `<Version>` in `MagGlow/MagGlow.csproj`: the last number for fixes, the middle one for new features. README-only changes need no new version and no release.
2. In `CHANGELOG.md`, make sure every change users will notice is listed. For a new version, move the lines under **Unreleased** to a new section `## [<version>] - <date>`, leave **Unreleased** empty, and update the links at the bottom.
3. Run the `check` skill. Everything must pass.
4. Run the `update-readme` skill.
5. Look for private data in the changes: email addresses, IP addresses, device IDs, access keys and user folder paths.

## 2. Test the download

Skip this if there's no new version.

1. Run `release.ps1`. It makes `release/MagGlow-<version>-win-x64.zip`. Don't switch it to a single file: WPF crashes at startup that way.
2. Extract the zip to a temporary folder. Run its `MagGlow.exe --shots <folder>` with .NET hidden: `DOTNET_ROOT` set to a folder that doesn't exist, and no `dotnet` on `PATH`. Every line in `log.txt` must say `ok`.

## 3. Publish

1. Commit on the feature branch, then fast-forward `main`.
2. Push with the GitHub account that owns `origin`. More than one account may be signed in, so use `gh auth token --user <owner>` for these commands only and confirm it with `gh api user`. Don't change which account is active.
3. For a new version, run `scripts/notes.ps1` in this skill's folder. It turns that version's changelog section into release notes and prints the file's path. Create the release `v<version>` with the zip and those notes. Don't write separate notes, so GitHub and the changelog always match.
4. Download the zip from GitHub and compare it with the one you tested.

## 4. Install

Install the new version on this PC as described in `CLAUDE.md`.

Finish with what changed, what was tested, what wasn't, and the link.
