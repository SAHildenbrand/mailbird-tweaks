---
name: Bug report
about: Something isn't styled, or looks wrong after a Mailbird update
labels: bug
---

**Mailbird version** (Settings > About):

**Dark or Light mode:**

**Layout** (Settings > Appearance, e.g. Horizontal / Compact / Fullscreen):

**What's wrong** (a screenshot helps a lot):

**log.txt**
Set `"Logging": true` in `mailbird-tweaks.json`, restart Mailbird with the "Mailbird (Tweaked)" shortcut,
then attach `%LOCALAPPDATA%\MailbirdTweaks\log.txt`.

**tree.txt** (if something isn't being restyled)
Set `"DumpVisualTree": true` in `mailbird-tweaks.json` while Mailbird is open with an email selected,
then attach `%LOCALAPPDATA%\MailbirdTweaks\tree.txt`. It lists Mailbird's window elements
(type names, element names, colours and sizes) - no email text or addresses.
