# Changelog

What's new in each version of MagGlow, newest first. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

## [1.3.0] - 2026-12-23

### Added

- **A live preview in Create.** A small strip plays your effect as you make it. Point at a motion to see it before you choose it.
- **Scenes play when you point at them.** Each card shows its scene moving, and your lights only change when you click.
- **Light mode.** MagGlow follows Windows, or you can choose Light or Dark in Settings.
- **Start with Windows**, in Settings: MagGlow starts quietly next to the clock, without opening its window. It's off until you switch it on.
- **Turn on with this PC**, in Settings: your lights come back on when you sign in, as you left them. It needs **Start with Windows**.

### Changed

- Every setting now explains what it does.
- MagGlow uses far less processor time, both with its window open and closed.

### Fixed

- A painting now comes back after a restart. Before, it was lost when MagGlow closed.
- Create remembers the last effect you played: its colours, motion, speed and name.
- The row of colours in Create no longer flickers while you drag on the wheel.

## [1.2.0] - 2026-12-23

### Added

- An icon next to the clock. Click it to open MagGlow, or right-click it for **Settings** and **Exit**.

### Changed

- Closing or minimising the window keeps MagGlow running next to the clock, so your lights still turn off with your PC. To quit, right-click the icon and choose **Exit**.

### Fixed

- At shutdown, the command to turn the lights off no longer waits behind other requests to the strip.

## [1.1.0] - 2026-12-22

### Added

- Your lights turn off with your PC when Windows shuts down, restarts or signs out. It's on by default.
- A Settings sheet, behind the gear at the top, where you can switch this off.

## [1.0.0] - 2026-12-22

The first release.

### Added

- **Colour:** a colour wheel, favourites, warm-to-cool white and colour codes.
- **Scenes:** 12 Middle-earth scenes, plus the ones stored on your strip. Add your own themes in `scenes.json`.
- **Create:** build your own effects and save them to the strip.
- **Paint:** colour the strip by hand.

[Unreleased]: https://github.com/mjviana/MagGlow/compare/v1.3.0...HEAD
[1.3.0]: https://github.com/mjviana/MagGlow/compare/v1.2.0...v1.3.0
[1.2.0]: https://github.com/mjviana/MagGlow/compare/v1.1.0...v1.2.0
[1.1.0]: https://github.com/mjviana/MagGlow/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/mjviana/MagGlow/releases/tag/v1.0.0
