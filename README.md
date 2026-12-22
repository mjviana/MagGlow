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
    <td width="50%" valign="top"><img src="docs/scenes.webp" alt="Scenes screen with the Middle-earth collection"><br><br><b>🌋 Scenes</b><br>Twelve Middle-earth moods or your own themes, plus every scene already stored on your strip.</td>
  </tr>
  <tr>
    <td width="50%" valign="top"><img src="docs/create.webp" alt="Create screen with a palette, motion styles and speed"><br><br><b>✨ Create</b><br>Mix up to 7 colours, choose a motion, speed and direction, then save it to the strip.</td>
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

## Not a Tolkien fan? Bring your own theme

The scenes live in one plain text file, [`MagGlow/scenes.json`](MagGlow/scenes.json). Edit them, delete them or replace them all:

```json
[
  {
    "name": "Space",
    "scenes": [
      {
        "name": "Mars",
        "description": "Red dust at sunset",
        "colours": ["#FF4400", "#661100", "#FFB070"],
        "motion": "Flow",
        "secondsPerStep": 6
      }
    ]
  }
]
```

- **colours:** 1 to 7 colour codes.
- **motion:** `Flow`, `Wheel`, `Fade`, `Pulse`, `Highlight` or `Random`.
- **secondsPerStep:** from 0.1 (fast) to 60 (slow).

Add more blocks for more themes. Then run `install.ps1` (see below) to put your scenes in the app. If there's a mistake in the file, the Scenes screen tells you what to fix.

## Get started

You need Windows 10 or 11, the [.NET 11 SDK](https://dotnet.microsoft.com/download), and a strip that's already set up in the Nanoleaf phone app.

**1. Install.** Download this repository, open a terminal in its folder and run:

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

## Will it work with my strip?

| Strip | Works? |
|---|---|
| MAGRGB, Wi-Fi model **NL72S2** (firmware 4.0.0) | ✅ Tested |
| Other Wi-Fi strips that offer **Connect to API** in the Nanoleaf app | 🤞 Probably, but untested |
| Older Bluetooth/Thread MAGRGB (**NL62**) | ❌ No |

## Good to know

- **Keep MagGlow open while painting.** It sends the picture continuously. Colours, scenes and effects carry on without it.
- **Use it on a network you trust.** The strip only accepts unencrypted commands on the local network.
- **Your strip's access key stays on your PC**, encrypted for your Windows account in `%USERPROFILE%\.magglow`.

## For developers

Open `MagGlow.slnx` in Visual Studio 2026.

| File | What's inside |
|---|---|
| `MagGlow/MainWindow.xaml` | The interface |
| `MagGlow/Api.cs` | Talks to the strip |
| `MagGlow/Discovery.cs` | Finds the strip on the network |
| `MagGlow/scenes.json` | The Middle-earth scenes, ready to edit |
| `MagGlow/Ambiences.cs` | Loads and checks the scenes file |
| `MagGlow/FakeStrip.cs` | A simulated strip |

No strip nearby? Run `MagGlow.exe --demo` to use the simulated one, which is also how the pictures above were made. Run the checks with:

```powershell
dotnet run --project MagGlow.Tests
```

MagGlow uses the official [Nanoleaf Open API](https://nanoleaf.atlassian.net/wiki/spaces/nlapid/pages/2296381472).

---

<sub>An unofficial fan project, not affiliated with or endorsed by Secretlab, Nanoleaf or the rights holders of The Lord of the Rings.</sub>
