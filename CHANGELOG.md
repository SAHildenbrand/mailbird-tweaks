# Changelog

## 0.2.0 — 2026-12-19

- Plain-text emails in Dark mode are shown on a white card (like HTML emails) instead of light-grey text on the dark page
- Left/right padding for plain-text emails in both Light and Dark mode
- A left margin on the email card (plain-text and HTML) to match the scrollbar gap on the right (`LeftMargin`, `HtmlEmailLeftMargin`)
- The sender line above each email (icon, name, Unsubscribe) is indented to line up with the email (`MessageHeaderLeftMargin`)
- New message headers and list rows are styled during layout, before they're drawn, so nothing visibly jumps into place
- New `PlainTextEmails` settings block, each part switchable / null-able
- New `ExtraViewerCss` setting for custom CSS in the email viewer
- Logging is now off by default (`"Logging": true` turns it on)
- `DumpVisualTree` now also includes the email viewer's embedded window
- The launcher applies a pending update (`MailbirdTweaks.new.dll`) on start, so the add-on can be updated while Mailbird is running
- README rewritten with before/after screenshots
- Maintainers: `build.ps1 -DevTools` builds a variant with a screenshot tool (not part of releases)

## 0.1.0 — 2026-12-19

First release. Tested with Mailbird for Windows 4.39.2 (Avalonia 12.1.4, .NET 10).

- Tinted background on unread conversations (separate Dark / Light colours)
- 1px separator lines between conversations
- Separate backgrounds for the message list and the reading pane
- Always-visible divider between the list and the reading pane
- Full-width message column: removes Mailbird's ~1000px cap so the email frame fills the reading pane
- Removes the 60px gap above the reading pane
- Live-reloading JSON config; every change can be switched off individually
- Diagnostics: `log.txt` and an optional window-layout dump (`tree.txt`)
- Installer with Desktop / Start menu / optional startup shortcuts, and an uninstaller
