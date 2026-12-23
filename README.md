<div align="center">

<img src="docs/icon.png" width="112" alt="MagGlow icon">

# MagGlow

**A beautiful Windows app for your Secretlab MAGRGB lights.**

Pick a colour, play a scene, build your own effects or paint the strip by hand.<br>
It works directly over your Wi-Fi, with no account and no cloud.

![Windows 10 and 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0A84FF?style=flat-square)
![.NET 11](https://img.shields.io/badge/.NET-11-5E5CE6?style=flat-square)
![C# and WPF](https://img.shields.io/badge/C%23-WPF-BF5AF2?style=flat-square)

<img src="docs/demo.webp" width="860" alt="MagGlow in action: choosing colours, playing Middle-earth scenes, creating an effect and painting the strip">

</div>

## What it does

<table>
  <tr>
    <td width="50%" valign="top"><img src="docs/colour.webp" alt="Colour screen with a colour wheel, favourites and a white slider"><br><br><b>🎨 Colour</b><br>A big colour wheel, favourites, warm-to-cool white and exact colour codes.</td>
    <td width="50%" valign="top"><img src="docs/scenes.webp" alt="Scenes screen with the Middle-earth collection"><br><br><b>🌋 Scenes</b><br>Twelve Middle-earth moods or your own themes, plus every scene already stored on your strip. Point at one to see it move.</td>
  </tr>
  <tr>
    <td width="50%" valign="top"><img src="docs/create.webp" alt="Create screen with a palette, motion styles, a live preview and speed"><br><br><b>✨ Create</b><br>Mix up to 7 colours, choose a motion, speed and direction, and watch a live preview. Then save it to the strip.</td>
    <td width="50%" valign="top"><img src="docs/paint.webp" alt="Paint screen showing a rainbow across the strip"><br><br><b>🖌️ Paint</b><br>Drag colours across the strip, blend from end to end, or go full rainbow.</td>
  </tr>
</table>

The glowing bar at the top previews your lights and names the scene that's playing. Changes made in the Nanoleaf phone app show up too.

## A light for every corner of Middle-earth

| Calm | | Dramatic | |
|---|---|---|---|
| **The Shire** | Green hills, golden evening | **The One Ring** | Gold with fire inside |
| **Rivendell** | Waterfalls at dusk | **Mines of Moria** | Torchlight in deep stone |
| **Lothlórien** | Silver trees, golden leaves | **The Balrog** | Shadow and flame |
| **Rohan** | Wind over the grasslands | **Mordor** | Lava under black sky |
| **Minas Tirith** | The White City at dawn | **Eye of Sauron** | It sees you |
| **Grey Havens** | The last ship west | **Paths of the Dead** | Ghostly green mist |

Not a Tolkien fan? [Make your own theme](#make-your-own-theme) in a few minutes.

## Get started

You need a 64-bit Windows 10 or 11 PC and a strip that's already set up in the Nanoleaf phone app.

**1. Get MagGlow.** Choose one:

**The easy way: download it.** Get the zip from the [latest release](../../releases/latest), extract it and open `MagGlow.exe`. There's nothing else to install.

> [!NOTE]
> Windows may show "Windows protected your PC" the first time, because the app isn't signed with a paid certificate. If you downloaded it from this page, choose **More info → Run anyway**.

**Or build it yourself.** Install the [.NET 11 SDK](https://dotnet.microsoft.com/download), download this repository, open a terminal in its folder and run:

```powershell
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

This builds MagGlow and adds it to your desktop and Start menu.

**2. Pair, just once.** Open MagGlow. The first time, it looks for your strip and shows this screen:

<div align="center"><img src="docs/pair.webp" width="640" alt="First-time screen saying Found your strip, and asking you to tap Connect to API in the Nanoleaf phone app"></div>

Now pick up your phone:

1. Open the **Nanoleaf** app.
2. Go to the settings of your strip.
3. Tap **Connect to API**.

MagGlow notices within a couple of seconds and the screen disappears. You won't see it again unless you reset the strip or move to another PC.

## Make your own theme

All the scenes come from one text file, [`MagGlow/scenes.json`](MagGlow/scenes.json). You don't need to write any code. Here's how to add a small **Space** theme:

**1. Open the file.** Open it in any text editor, such as Notepad. If you downloaded the zip, it's the `scenes.json` next to `MagGlow.exe`. If you built the app yourself, it's `MagGlow/scenes.json` in this project.

**2. Add your theme.** Find the first line that contains only `[` and paste this right below it:

```json
  {
    "name": "Space",
    "scenes": [
      {
        "name": "Mars",
        "description": "Red dust at sunset",
        "colours": ["#FF4400", "#661100", "#FFB070"],
        "motion": "Flow",
        "secondsPerStep": 6
      },
      {
        "name": "Nebula",
        "description": "Clouds of new stars",
        "colours": ["#5B2BFF", "#FF3FA4", "#00C2FF"],
        "motion": "Fade",
        "secondsPerStep": 8
      }
    ]
  },
```

**3. Update the app.** Save the file. If you downloaded the zip, exit MagGlow (right-click its icon next to the clock) and open it again. If you built it yourself, run the install command again:

```powershell
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

**4. Play it.** In MagGlow, go to **Scenes**, and your theme is there:

<div align="center"><img src="docs/theme.webp" width="640" alt="Scenes screen with the new Space theme, containing Mars and Nebula, above Middle-earth"></div>

### What each setting does

| Setting | What it does | Allowed values |
|---|---|---|
| `name` | The title on the card. Each scene needs a different one. | Any text |
| `description` | The small line under the title. Optional. | Any text |
| `colours` | The colours of the scene, in order. | 1 to 7 colour codes, like `"#FF4400"` |
| `motion` | How the colours move. `Flow` if you leave it out. | One of the six below |
| `secondsPerStep` | How long each colour change takes. 4 if you leave it out. | 0.1 (fast) to 60 (slow) |

> [!TIP]
> Need a colour code? Pick a colour on MagGlow's **Colour** screen and copy the code shown there.

### Choose a motion

These all use the same three colours: `"#FF2D55"`, `"#FFBE1E"` and `"#1E78FF"`.

| Motion | Looks like | What happens |
|---|---|---|
| **Flow** | <img src="docs/motions/flow.webp" width="300" alt="Animation of the Flow motion"> | Each colour pours in from one end and pushes out the last one. |
| **Wheel** | <img src="docs/motions/wheel.webp" width="300" alt="Animation of the Wheel motion"> | All the colours blend into one gradient that keeps moving along the strip. |
| **Fade** | <img src="docs/motions/fade.webp" width="300" alt="Animation of the Fade motion"> | The whole strip changes together, from one colour to the next. |
| **Pulse** | <img src="docs/motions/pulse.webp" width="300" alt="Animation of the Pulse motion"> | Each colour swells and dims, like a slow heartbeat. |
| **Highlight** | <img src="docs/motions/highlight.webp" width="300" alt="Animation of the Highlight motion"> | Mostly the first colour, with the others appearing here and there. |
| **Random** | <img src="docs/motions/random.webp" width="300" alt="Animation of the Random motion"> | Different parts of the strip change colour at random. |

<sub>These are illustrations based on Nanoleaf's descriptions. The exact look on your strip may differ a little.</sub>

### Good to know about themes

- **Only want your own?** Delete the Middle-earth block. To show only the scenes stored on your strip, leave just `[]` in the file.
- **Made a mistake?** MagGlow skips that scene and tells you what to fix at the top of the Scenes screen.

## Will it work with my strip?

| Strip | Works? |
|---|---|
| MAGRGB, Wi-Fi model **NL72S2** (firmware 4.0.0) | ✅ Tested |
| Other Wi-Fi strips that offer **Connect to API** in the Nanoleaf app | 🤞 Probably, but untested |
| Older Bluetooth/Thread MAGRGB (**NL62**) | ❌ No |

## Light and dark

MagGlow follows Windows: if your PC uses light mode, so does MagGlow. You can also choose **Light** or **Dark** yourself in Settings, behind the gear.

<div align="center"><img src="docs/light.webp" width="640" alt="MagGlow in light mode, showing the scenes"></div>

## Good to know

- **What's new?** Every version is listed in the [changelog](CHANGELOG.md).
- **A painting needs MagGlow running**, because it sends the picture continuously. The window can be closed. MagGlow remembers your painting and carries on with it after a restart, unless you've chosen something else since. Colours, scenes and effects carry on without MagGlow.
- **The lights turn off with your PC** when it shuts down, restarts or signs out, as long as MagGlow is running. You can switch this off in Settings, behind the gear.
- **They can turn on with it too.** In Settings, switch on **Start with Windows**, which opens MagGlow quietly next to the clock when you sign in. Then switch on **Turn on with this PC**, and your lights come back as you left them.
- **Closing the window doesn't quit MagGlow.** It stays next to the clock, in the small drawer behind the arrow. Click its icon to open it again, or right-click it for **Settings** and **Exit**.

<div align="center"><img src="docs/settings.webp" width="640" alt="Settings sheet with a choice of appearance and three switches: Start with Windows, Turn on with this PC and Turn off with this PC"></div>

- **Use it on a network you trust.** The strip only accepts unencrypted commands on the local network.

## Where your strip's key is kept

When you pair, the strip gives MagGlow an access key. MagGlow needs it to control your lights.

- **Where it is:** in `%USERPROFILE%\.magglow\settings.json`, outside this project, so it can't end up in your repository by accident. Everyone who installs MagGlow pairs with their own strip and gets their own key.
- **How it's protected:** it's encrypted with [Windows Data Protection](https://learn.microsoft.com/dotnet/standard/security/how-to-use-data-protection) for your Windows account. Windows manages the encryption key, and MagGlow never stores or sees it. Copying the file to another PC or Windows account doesn't reveal the access key.
- **What it doesn't protect against:** programs running under your own Windows account can decrypt it. It's also sent unencrypted over your local network with each command, because that's all the strip supports.
- **How to start over:** exit MagGlow, delete `settings.json` and pair again.

The code is in [`Settings.cs`](MagGlow/Settings.cs).

## For developers

Open `MagGlow.slnx` in Visual Studio 2026.

| File | What's inside |
|---|---|
| `MagGlow/MainWindow.xaml` | The interface |
| `MagGlow/Appearance.cs` | The colours for light and dark mode |
| `MagGlow/MotionPreview.cs` | The moving previews in Scenes and Create |
| `MagGlow/Api.cs` | Talks to the strip |
| `MagGlow/Tray.cs` | The icon next to the clock |
| `MagGlow/AutoStart.cs` | Starts MagGlow with Windows |
| `MagGlow/Discovery.cs` | Finds the strip on the network |
| `MagGlow/scenes.json` | The Middle-earth scenes, ready to edit |
| `MagGlow/Ambiences.cs` | Loads and checks the scenes file |
| `MagGlow/FakeStrip.cs` | A simulated strip |

No strip nearby? Run `MagGlow.exe --demo` to use the simulated one, which is also how the pictures above were made. Run the checks with:

```powershell
powershell -ExecutionPolicy Bypass -File .claude\skills\check\scripts\check.ps1
```

If you use Claude Code, the project comes with three skills: `check` lints and tests, `update-readme` refreshes this page and its pictures, and `ship-it` publishes a new version.

To make the zip for a new release, set `<Version>` in `MagGlow/MagGlow.csproj` and run:

```powershell
powershell -ExecutionPolicy Bypass -File .\release.ps1
```

MagGlow uses the official [Nanoleaf Open API](https://nanoleaf.atlassian.net/wiki/spaces/nlapid/pages/2296381472).

## Licence

[MIT](LICENSE). Use it, change it and share it, as long as you keep the copyright notice.

---

<sub>An unofficial fan project, not affiliated with or endorsed by Secretlab, Nanoleaf or the rights holders of The Lord of the Rings.</sub>
