# MailbirdTweaks

A small add-on for **Mailbird 4 on Windows** that makes the inbox easier to scan and emails easier to read. It brings back some of the clear separation Mailbird Classic had.

It doesn't change any Mailbird files. You start Mailbird from a different shortcut, and you can undo every change from one settings file.

<p align="center">
  <a href="https://buymeacoffee.com/sahildenbrand">
    <picture>
      <source media="(prefers-color-scheme: dark)" srcset="docs/images/buy-me-a-coffee-dark.png">
      <source media="(prefers-color-scheme: light)" srcset="docs/images/buy-me-a-coffee-light.png">
      <img src="docs/images/buy-me-a-coffee-light.png" alt="Buy me a coffee" height="28">
    </picture>
  </a>
  <br>
  <sub>Free to use. If it made your inbox nicer, a coffee is appreciated.</sub>
</p>

![Mailbird with MailbirdTweaks: tinted unread rows, a clear divider, and a plain-text email on a white card](docs/images/overview.png)

> MailbirdTweaks is a personal project. It isn't made by, or connected to, Mailbird. The names and emails in these screenshots are made up.

---

## What it changes

### 1. Unread emails stand out

Mailbird only shows unread emails in **bold**. MailbirdTweaks also gives them a tinted background and adds a thin line between emails, so you can see at a glance what's new.

**Before**
![Message list before: unread emails are only bold](docs/images/list-before.png)

**After**
![Message list after: unread emails have a blue tint and rows are separated by lines](docs/images/list-after.png)

### 2. Plain-text emails are readable in Dark mode

In Dark mode, Mailbird shows plain-text emails as light grey text right on the dark background, with no space on the sides. MailbirdTweaks puts them on a white card with padding, the same way Mailbird already shows HTML emails.

**Before**
![Plain-text email before: grey text on a dark background](docs/images/plaintext-before.png)

**After**
![Plain-text email after: dark text on a white card with padding](docs/images/plaintext-after.png)

### 3. Emails use the whole reading pane

Mailbird 4 keeps the email in a narrow column, about 1000 pixels wide, in the middle of the reading pane. It also leaves an empty gap between the message list and the email. MailbirdTweaks lets the email fill the pane, removes the gap and makes the divider line easy to see.

**Before**
![Reading pane before: the email sits in a narrow centred column](docs/images/reading-pane-before.png)

**After**
![Reading pane after: the email fills the reading pane](docs/images/reading-pane-after.png)

Dark mode and Light mode each have their own colours, and they switch automatically when you change Mailbird's theme.

---

## What you need

- **Windows 10 or 11**
- **Mailbird 4 for Windows**, the current version (installed to `%LOCALAPPDATA%\MailbirdForWindows`). Tested with **4.39.2**.

It does **not** work with Mailbird Classic (version 3) or Mailbird for Mac. You don't need to install anything else.

---

## Install

1. **Download** `MailbirdTweaks-v0.2.0.zip` from the [Releases](../../releases) page. It's also in this repo's [`release`](release) folder, and the [`installer`](installer) folder has the same files unzipped.
2. **Unzip** it, for example into your Downloads folder.
3. **Quit Mailbird completely.** Right-click its icon in the system tray (near the clock) and choose **Exit**.
4. **Double-click `install.cmd`** in the unzipped folder. It:
   - copies MailbirdTweaks to `%LOCALAPPDATA%\MailbirdTweaks`
   - adds a **Mailbird (Tweaked)** shortcut to your Desktop and Start menu
   - asks whether to start it with Windows
5. **From now on, open Mailbird with the "Mailbird (Tweaked)" shortcut.**

> **Windows warning?** The scripts aren't signed, so Windows may say they came from the internet. Click **Run** (or **More info → Run anyway**). To avoid the warning, right-click the zip, choose **Properties**, tick **Unblock**, then unzip.

**Start with Windows:** if you said yes during install, also turn **off** Mailbird's own "start with Windows" setting. Otherwise Windows opens a normal Mailbird first, and the tweaked shortcut just switches to that window.

**Updating:** quit Mailbird, unzip the new version and run its `install.cmd`. Your settings are kept.

---

## Change colours or turn things off

All settings are in one file:

```
%LOCALAPPDATA%\MailbirdTweaks\mailbird-tweaks.json
```

Open it in Notepad, change a value and save it. **Mailbird updates within about a second, with no restart needed.** The file has short comments explaining each part.

- **To turn one change off,** set its value to `null` (for a colour) or `false` (for an on/off switch). That part goes back to Mailbird's normal look.
- **To turn everything off,** set `"Enabled": false` and restart Mailbird.
- **Colours** are written like `"#1F3250"`. Dark mode colours are in the `"Dark"` section and Light mode colours are in the `"Light"` section.

<details>
<summary><b>Full list of settings</b></summary>

**Colours** (in both the `"Dark"` and `"Light"` sections)

| Setting | What it controls | Dark default | Light default |
|---|---|---|---|
| `UnreadRowBackground` | Background of unread emails in the list | `#1F3250` | `#E6F0FF` |
| `UnreadRowForeground` | Text colour of unread emails (`null` = Mailbird's) | `null` | `null` |
| `ListBackground` | Background of read emails in the list | `#1C1D21` | `#FFFFFF` |
| `RowSeparator` | Line between emails | `#33363D` | `#E2E4E8` |
| `RowSeparatorWidth` | Thickness of that line, in pixels | `1` | `1` |
| `ReadingPaneBackground` | Area behind the toolbar and subject | `#2A2C32` | `#F3F4F6` |
| `PaneDivider` | Line between the list and the reading pane | `#50545E` | `#C5C9D0` |
| `PaneDividerSize` | Thickness of that line, in pixels | `3` | `3` |

Hovered and selected emails keep Mailbird's own highlight.

**Reading pane layout**

| Setting | Default | What it does | To undo |
|---|---|---|---|
| `ReadingColumnFullWidth` | `true` | Lets the email fill the reading pane | `false` |
| `ReadingColumnMargin` | `"12,0,12,0"` | Space around the email (left, top, right, bottom) | `null` |
| `ReadingPaneMargin` | `"0,0,0,0"` | Removes the gap above the reading pane | `null` |
| `MessageHeaderLeftMargin` | `16` | Moves the sender line (icon, name, Unsubscribe) in, so it lines up with the email | `null` |

**Plain-text emails** (the `"PlainTextEmails"` section)

| Setting | Default | What it does | To undo |
|---|---|---|---|
| `Enabled` | `true` | Turns this whole section on or off | `false` |
| `Padding` | `"16px 24px"` | Space inside the card, around the text (Light and Dark mode) | `null` |
| `LeftMargin` | `"16px"` | Space to the left of the card, so it matches the gap on the right | `null` |
| `DarkModeBackground` | `"#FFFFFF"` | Card colour in Dark mode | `null` |
| `DarkModeText` | `"#3E3F43"` | Text colour on the card | `null` |
| `DarkModeLink` | `"#1A5FD6"` | Link colour on the card | `null` |
| `DarkModeQuoteText` | `"#6B6C73"` | Colour of quoted earlier messages | `null` |
| `CornerRadius` | `4` | Roundness of the card's corners, in pixels | `0` |

**HTML emails**

| Setting | Default | What it does | To undo |
|---|---|---|---|
| `HtmlEmailLeftMargin` | `"16px"` | Space to the left of the white box, so it matches the gap on the right | `null` |

Apart from that margin, HTML emails, the email editor and Mailbird's "Full Dark Mode" are never changed.

**Advanced**

| Setting | What it's for |
|---|---|
| `ExtraViewerCss` | Your own CSS for the email viewer. Mailbird uses `#__MailbirdMainContent` for the email, `.history_container` for quoted messages, and puts `dark-mode` / `full-dark-emails` on `<body>`. |
| `Logging` | Off by default. Set to `true` to write a log to `log.txt`, for troubleshooting (see below). |
| `DumpVisualTree` | Off by default. Set to `true` to write Mailbird's window layout to `tree.txt`, for troubleshooting (see below). |
| `ReadingPaneName`, `ReadingColumnNames`, `ListGridType`, `RowPanelType`, `RowPanelName`, `DividerNames`, `EmbeddedHostType` | The names of the Mailbird parts that get restyled. Only change these if a Mailbird update renames something. |

</details>

---

## Uninstall

1. Quit Mailbird (tray icon → **Exit**).
2. Run `%LOCALAPPDATA%\MailbirdTweaks\uninstall.cmd`. It removes the shortcuts and the add-on, and asks whether to keep your settings file.
3. Open Mailbird the normal way. Mailbird itself was never changed, so there's nothing else to undo.

---

## Troubleshooting

Everything MailbirdTweaks writes is in `%LOCALAPPDATA%\MailbirdTweaks`. Logging is off by default: to get a `log.txt`, set `"Logging": true` in the settings and restart Mailbird with the shortcut.

| Problem | What to try |
|---|---|
| **Nothing looks different** | Mailbird was probably already running when you clicked the shortcut. Quit it from the tray icon, then open it again with **Mailbird (Tweaked)**. With logging on, `log.txt` should show `loaded into ...Mailbird.exe` and `Installed.` |
| **Something looks wrong** | Set that setting to `null` (see above) to hand it back to Mailbird, then turn on `"Logging"`, [open an issue](../../issues) and attach `log.txt`. |
| **One change stopped working after a Mailbird update** | Mailbird may have renamed something. Open an email, set `"DumpVisualTree": true` and save. A `tree.txt` file appears that lists Mailbird's window parts. It contains no email text or addresses. Attach it to an issue. |

---

## How it works

Mailbird 4 is a .NET app. .NET can load extra code when an app starts, using a **startup hook** set by the `DOTNET_STARTUP_HOOKS` environment variable.

- The **Mailbird (Tweaked)** shortcut sets that variable for Mailbird only, then starts it. Nothing is changed system-wide, and no Mailbird files are edited, so Mailbird updates don't remove the add-on.
- Inside Mailbird, the add-on finds the message list, the reading pane and the divider, and sets their colours and sizes directly. New rows and email headers are styled as Mailbird lays them out, before they appear on screen. It steps aside for hovered and selected emails, so Mailbird's own highlight still shows. It tells unread emails apart using the `Unread` marker Mailbird already puts on each row.
- Emails are shown in a small built-in web browser. The add-on adds one stylesheet to that page for plain-text emails, and adds it again each time an email opens.

**Limits**

- The changes only apply when Mailbird is opened with the **Mailbird (Tweaked)** shortcut.
- A Mailbird update can rename parts of its window. When that happens, the affected change stops working until the names in the settings are updated. Nothing breaks.
- HTML emails are shown as Mailbird shows them, apart from the small left margin.

---

## For developers

### Build from source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and Mailbird 4 installed. The project builds against the copy of Avalonia (the UI library) inside Mailbird, so the versions always match, and nothing is downloaded from NuGet.

```powershell
git clone <this repo>
cd mailbird-tweaks
./build.ps1
```

`build.ps1` builds the DLL, copies it into `installer\` (so that folder is always ready to install), and writes `release\MailbirdTweaks-v<version>.zip`.

To build only the DLL, or to use a Mailbird install in a different place:

```powershell
dotnet build src/MailbirdTweaks -c Release
dotnet build src/MailbirdTweaks -c Release -p:MailbirdDir="D:\path\to\MailbirdForWindows\current"
```

### What's in the repo

```
src/MailbirdTweaks/
  StartupHook.cs     entry point .NET calls when Mailbird starts
  Tweaker.cs         message list, reading pane and divider styling; settings reload
  ViewerCss.cs       stylesheet added to the email viewer (plain-text emails)
  Config.cs          the settings file format
  DevCapture.cs      maintainers only: screenshot tool (not in release builds)
installer/           ready-to-install files: DLL, install.cmd, uninstall.cmd,
                     launcher, default settings
release/             zip for each version
docs/images/         README screenshots
build.ps1            build and package
```

### Make a release

1. Change `<Version>` in `src/MailbirdTweaks/MailbirdTweaks.csproj` and add a note to `CHANGELOG.md`.
2. Run `./build.ps1`, then commit `installer\MailbirdTweaks.dll` and the new zip in `release\`.
3. On GitHub, create a release tagged `v<version>` and attach the zip from `release\`.

### Update the screenshots

`./build.ps1 -DevTools` builds a special version to `artifacts\dev\` that can save Mailbird's window to an image. Install that DLL, open Mailbird, then add `"DevCapture": "<name>"` to the settings and save. The image is saved to `%LOCALAPPDATA%\MailbirdTweaks\captures\<name>.bmp`. Replace any real names and email addresses before adding images to `docs/images/`.

---

## License

[MIT](LICENSE)
