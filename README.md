# Nimi for Windows · 0.9.6

Nimi is an early Windows port of the ideas in [Veylit](https://github.com/code-savan/veylit/tree/3f8a2b9). The reference checkout was 3f8a2b9. The original MIT notice is in VEYLIT-LICENSE.txt. Nimi uses C#, WPF and Windows APIs. It ships without the Swift app.

## What's new in 0.9.6

Settings → About shows the installed version, last check and available stable release. Nimi checks the public [GitHub releases](https://github.com/Kiranrpn/Nimi/releases) once a day while running and retries failed automatic checks after an hour. GitHub receives a standard HTTPS request including your IP address. No notes, clipboard contents or account credentials are sent. Automatic checks pause during privacy mode. Turn off Automatic checks to use Check now only.

Island notifications announce each new release once. Quiet previews, full-screen suppression and privacy mode defer the banner. Choose View to open About, then Open GitHub to review and download the release. Nimi never downloads or executes an installer automatically. Exit Nimi before upgrading. Earlier builds without update checks require a manual upgrade first.

For maintainers, publish a stable GitHub Release in Kiranrpn/Nimi with a three-part tag matching the installer version, such as v0.9.6. Attach the tested MSI and portable ZIP before publishing. Drafts and prereleases are excluded. Run test-updates.ps1 with -Live to verify the public feed.

## What's new in 0.9.5

This release builds on 0.9.3. Full, Half and Mini center visible controls and use the same spacing in the appearance preview. Hover can retry after a temporary interruption or when the island reappears beneath the pointer. Check Settings → Pointer behavior and per-app rules if you prefer Peek or Click only.

## What's new in 0.9.3

The island uses a smaller transparent surface at rest while retaining its full internal layout. Animated pets reuse their drawing geometry, and move with the visualizer on the same rendering clock during playback. Steps and blinks ease in and out. The transition engine shares compact spring data sampled at 240 Hz and interpolates between samples at the display cadence. The island uses WPF software rendering for its small layered window. Settings and secondary windows keep the system default.

## What's new in 0.9.2

Drag a file from Shelf onto the background of an open File Explorer folder or a visible subfolder. Files move across drives as well as within one drive. The original folder gets a numbered copy. Existing names are preserved. A receiving app gets the file as an attachment and decides when to upload it. Shelf removes accepted drops without waiting for remote upload confirmation. Canceled or failed drops stay on Shelf. Internal drags reorder rows.

In Settings → Productivity, choose Always copy to keep originals. Turn off Remove after successful drop to keep Shelf references and follow moved files. Unsupported or ambiguous Explorer destinations remain on Shelf. For a reliable move, use a regular folder in Windows File Explorer. Third-party file managers use the app drop behavior.

## What's new in 0.9.0

Shelf and Copies fill the row until you point at them. Shelf toolbar icons expand to show their labels. Island hover still uses a 32 ms filter. Tab hover requires movement away from the initial pointer position, a 155 ms dwell and a 380 ms opening grace period. Clicks work immediately. Scroll positions and recent clipboard searches stay in memory only.

Settings → Privacy → Save clip sources records available clipboard app and web path information for new copies. For pictures it may also show the foreground app when the clipboard changed. This context cannot prove which app or page a screenshot depicts. Search Copies by source or open View for details. Settings → Appearance → Hide empty bell is available when Notifications is selected.

## What's new in 0.8.5

Hover over a copy for View, Pin or Unpin, Copy and Remove. Clicking the item also copies it. Shelf reveals View, Send, Open, Copy and Remove on hover. Pause on an unlabeled action icon for a short hint. Find Sharing settings and Devices under Settings → Productivity. In Appearance, Expanded clock and Expanded battery are independent of the resting island.

## What's new in 0.8.3

Settings → Tabs and Settings → General share the same Open island to choice. Last used tab includes hover switches. Last clicked tab remembers a click on a tab (including a tab already previewed) or keyboard tab selection. It starts on Today until you select a tab. Pick a specific visible tab for a fixed opening view, or Smart for activity-based selection. Switch on hover works independently.

## What's new in 0.8.2

Hover over a tab for 80 ms to switch without pinning the island. Disable Switch on hover in Settings → Tabs for click-only navigation. During QR sharing, click to leave the active transfer. Hovering over a meeting preview opens the island. Point directly at an alarm action to use it.

Settings → Appearance → Resting indicator → Notifications combines Windows Notification Center items with unread Nimi alerts. Windows items refresh every four seconds while the indicator is enabled outside privacy mode. Nimi reads the count without storing notification contents. If access is unavailable, only Nimi alerts count. Dismiss Windows notifications in Notification Center and clear Nimi alerts by opening Today → Recent alerts.

## What's new in 0.8.1

In Settings → Appearance, choose a resting indicator (audio visualizer, battery percentage, unread Nimi alerts or none). Open Recent alerts in Today to clear the session count. The standard island shows the clock before the song title during playback. Small prioritizes the time and Mini keeps a single indicator. The global audio visualizer switch still controls playback bars.

Shelf and the sharing picker fan out up to three thumbnail cards with an overflow count. Selecting files updates the stack. Supported local images load in the background. Other items show type icons. Notifications animate their symbols, device charge levels and transitions between compact and wide alerts.

Music retries late Windows artwork and responds to image updates with unchanged track metadata. Nimi uses the player’s Windows media session. No external cover search is performed.

Delete the current note from Notes or the floating editor. Undo restores its text, image, position and pin. If you write a replacement first, Undo keeps it in the notebook. Undo lasts until the next undoable action or app exit. Notebook entries have a separate Delete button.

Todoist priorities are not imported. Calendar events from Todoist can appear through a subscribed calendar. The Google subscription supports one calendar at a time and refreshes every 15 minutes.

## What's new in 0.8

The 32 ms hover filter and solid black background are unchanged. Shorter closing springs and an animated selection pill accompany tab changes. Moving between standard panels slides the old content out. Sensitive views skip the outgoing animation. Closing with × waits for pointer exit before reopening. Nimi suspends hover while Settings or the guide is open.

Appearance includes a size preview, clock and sparkle switches and fixed icon-only navigation. Mini shows a white focus ring during sessions. Right-click the compact island to pause or resume. Focus has a Restart button. Today accepts “7:30 tomorrow” in the alarm field. With the island collapsed and previews enabled, the alarm offers five-minute snooze and dismissal. Alarms only run while Nimi and the computer are awake.

Settings remembers your last section. Search finds sections by keyword. Notifications has separate switches for volume, brightness, song changes, power, Bluetooth, meetings, focus, alarms and sharing. Activity previews remains a master switch for temporary activity cards. Reset is scoped to a section and preserves user content, startup registration, privacy protections and external calendar connections. About provides release checks, island notification settings and the local guide. Downloads are manual.

Music decodes artwork in the background and batches player updates. The monochrome meter responds to quiet passages and decays on silence. Double-click artwork to return to a supported player, right-click to select a source. Album images retain their original color.

Drag within Shelf to reorder. Drag out to move or attach. Local file sizes and availability are checked as rows load. The trash icon clears Shelf references with Undo and keeps originals. Copies separates pins and shows timestamps, highlights search terms and supports right-click actions. Text entries paste as plain text. In Notes use Ctrl + N for a new note or Ctrl + L for the searchable notebook. Rename edits the first line. Each saved note keeps its own caret and scroll position.

One-click QR sharing includes a countdown ring, Copy link, transfer speed, completion feedback and New code after the link closes. The generated HTTP URL allows anyone with access to the link and network to download once. Only share on trusted networks. A completed transfer means the server finished transmitting the file. Google and Windows still control native discovery and delivery.

## Core behavior

The island reopens on the last tab you deliberately selected, even after restarting. Today is the initial destination until your first selection. Settings → General → Open island to also offers Smart and individual tabs. Shortcuts, file drops and system previews leave this choice alone. Settings → Tabs hides and reorders tabs. Ctrl + Tab and Ctrl + Shift + Tab move through visible tabs. Escape returns from a detail view first.

Settings → Appearance → Island size previews Default (222), Small (111) or Mini (42) in Windows logical pixels. All expand to the same width. Small shows the clock when idle and Mini centers the icon or meter. Turn off Show Nimi name to remove the label from the default compact clock. Hover uses a fixed 32 ms filter. Unpinned panels begin closing on exit, with no cooldown. Turn off Activity previews for fewer interruptions. Settings → Apps adds foreground rules based on executable names. Click only, Hide and Open Music apply to the selected program. Choosing Normal removes its rule. Settings → Shortcuts changes the final key of each Ctrl + Alt combination.

Shelf supports Ctrl and Shift selection on file names, sending and dragging selections, file counts and sizes, and Space to preview. It remembers the most recently chosen sharing method and highlights it without sending automatically. Retry is available for ten minutes. A picker handoff does not confirm delivery. QR download links still use one-time local HTTP. Image previews skip UNC paths.

Copies keeps recent search text in memory for up to two minutes between openings, cleared on privacy or locked-panel exit. Use Up and Down to choose a result. The pop-out button opens a movable clipboard window that closes on focus loss. Notes supports a synchronized floating editor, saved cursor position and remembered floating geometry. The custom Focus field remembers minutes, responds to the wheel and accepts Enter. A completed session can offer a five-minute break while the island is collapsed.

In Music, double-click the cover to show a recognized running player or right-click to choose the media source. The choice persists. With Follow Windows selected, Prefer music apps gives actively playing non-browser sessions priority. Scroll the speaker or volume rail to adjust volume. Track duration, seek and metadata depend on the player.

## Island basics

Hover to open and quickly shake the pointer sideways back and forth. Nimi fades away and passes clicks to the app underneath until the pointer leaves the expanded rectangle. Pinned panels and cursor drags are excluded. Ctrl + Alt + Space brings it back early. Settings → General → Shake to hide turns this off.

Open Settings from the gear or tray, or press Ctrl + comma while the island has focus. General includes display selection, pointer following, full-screen hiding and optional idle hiding. Smart island prioritizes imminent meetings, active focus, activities, upcoming events, playback, pinned notes and paused sessions. Last used tab is the default. New profiles get a three-step guide. Replay it from Settings or the tray. Shortcuts lists the global keys and any registration conflicts.

The island keeps its position, velocity and fade through mid-motion reversals. Music includes scrolling long titles, fading covers and audio peaks smoothed at composition time. The meter samples more slowly in silence and stops animating when idle. Shelf shows recent share handoffs, retry and discovery help for ten minutes. Google Quick Share and Windows handle recipient discovery and delivery.

## Installation

Run the unsigned portable executable or use Nimi-0.9.6.msi for a per-user installation with a Start menu shortcut. Before switching from portable to installed, turn off portable startup and quit from the tray. After installation, re-enable startup if desired. Remove the installed version via Windows Settings → Apps → Installed apps. Local history and preferences are retained.

## Using Nimi

Settings → Appearance → Pointer behavior cycles among full hover, a short preview with click to open, and click only. Opening, closing, opacity and scale use a single spring timeline. Switching direction starts at the current geometry. Settings → Appearance → Reduce motion removes the transition. Settings → Appearance includes the edge-light effect for power, low battery and Bluetooth connection events. It can be turned off separately.

Today → Alarm lets you create multiple named one-time or daily alarms. The bell shows recent Nimi alerts for this session. Existing alarms migrate automatically. Alarms need the app running and the PC awake. The cloud icon opens the Google Calendar subscription panel. Paste a Google Calendar iCal link there to opt into HTTPS updates every 15 minutes. Treat private calendar addresses as secrets. They are stored with the app's Windows user protection. Google receives subscription requests. Nimi skips recognized Google calendar feed addresses during clipboard capture. This is a read-only subscription, separate from Outlook and file import. Daily and weekly ICS rules have limited support, including intervals, weekday sets, end dates, counts and exclusions. IANA zone conversion uses Windows ICU. Complex recurrences, overrides and time-zone changes across daylight saving boundaries may differ from the original calendar.

Existing Windows Hello locks can be removed once under Settings → Privacy after verification. Known password manager process names and clipboard exclusion markers are filtered, but sensitive data can still come from browsers and other apps. Optional camera privacy relies on Windows camera usage reporting and can miss apps or lag by a few seconds. Manual privacy remains available.

## Background operation

The island and floating note use the Windows tool-window style to stay out of Alt+Tab and the taskbar. Use the tray icon or Ctrl + Alt + Space to get back. Settings → General → Start at login creates a per-user Startup shortcut. Existing portable Run entries remain supported. Turn it off before moving the executable.

The top bar has shortcuts for Music, Today, Focus, Shelf, Copies and Notes, plus the battery and device list, pin, Settings and close. Hover for labels. Choose Settings → Productivity → View windows to group available windows by desktop. Hover over a listed window to request a live Windows thumbnail. Desktop composition and protected-window rules can affect availability. Windows Task View handles window moves. Settings → Productivity → Open Undo lets you opt into a session-only list of recently closed foreground applications. Reopening starts an executable without its prior document state. Settings → Productivity → Folder options → Watch file changes tracks the last 25 rename events inside one chosen directory tree. Undo asks before moving a file back and refuses to overwrite a destination. Use Settings → Productivity → Open Undo → Recycle Bin to request restoration of a recent deleted file through Windows. This requires confirmation and only works for files still in the Recycle Bin.

## Sending files

Choose Android for Google Quick Share or Windows PC for Windows Nearby sharing. Troubleshoot shows receiver steps and system shortcuts. Nimi checks the local Bluetooth and Wi-Fi state and remembers the latest send selection in memory for 10 minutes under Shelf → Retry send. The native picker owns peer discovery, acceptance and transfer. A visible picker cannot prove that a phone was found or a file arrived.

Drop on the left to stage files. Drop on the right for the recipient menu. Shelf → Send or Send all opens the same choices. Quick Share calls the Explorer command registered by the installed Google Quick Share app. Windows Share opens the system picker for nearby PCs and installed targets. Bluetooth opens the Windows transfer wizard, where you select the file. The recipients and native transfers are managed by those apps.

For a single file choose QR link on a trusted network. The receiver scans from the same network. This opens an **unencrypted HTTP** listener on a private IPv4 adapter with a gateway. Anyone with the URL can retrieve that file. Avoid sensitive data or shared/public networks. The random link accepts one download starting within two minutes. Stop closes the link. Keep this panel open during transfer. The transfer times out after 30 minutes. Firewalls, VPN routing and Wi-Fi isolation can block incoming connections. No firewall exceptions are installed. Transfer tests use loopback only.

## Clipboard, notes and audio

Enable Save clip sources in Options to remember the clipboard owner and web source path when available in HTML copies. URL query strings, fragments and credentials are excluded. Alt + Enter pastes the first text match with its source, Alt + Shift + Enter appends a simple reference, and Ctrl + O opens the source. View supports text, images, hex colors and local file previews. Video starts muted and uses Windows codecs. Nimi does not automatically load web pages. Ctrl + V can attach a single image to a note, including in the floating window. Click to copy, right-click to remove. Press F1 in the island for shortcuts.

The headphone button offers Windows playback devices. The output selection uses a version-dependent Windows audio policy interface. If unavailable, choose Windows mixer. The test enumerates devices without changing your current audio output. Source app artwork badges require a local executable path. Settings → Music → Still browser bars stops meter movement during recognized browser playback.

## Calendar and live activities

Imported local ICS files are checked for updates about every 30 seconds. Stop syncing in Today → Events. A fresh import replaces the local list, including items previously removed from the list. Settings → Productivity → Classic Outlook optionally reads the next seven days from the default calendar of a running classic Outlook instance every two minutes. It does not start Outlook or connect to a cloud account. This integration is unverified on this PC. Outlook security prompts may apply.

While Nimi is running, a local script can display an activity using `Start-Process .\bin\Nimi.exe -ArgumentList '--activity "Delivery arriving" 4'`. The last number is minutes (0 clears it, maximum 1440). The title is plain text, never executed. The latest activity is stored using user DPAPI in activity.bin beside state.bin. This is a Windows input for the timed card in the reference clip. There is no connection to an iPhone.

## Motion, sound and clock

Nimi animates a rounded clip over a fixed layout. The spring keeps its velocity when direction changes. Animation is on by default even when Windows interface animations are off. Choose Settings → Appearance → Reduce motion to snap transitions. This preference does not change Windows.

Choose AM/PM or 24 hour in Settings. Privacy is in Settings and on Ctrl + Alt + P. While private, only Focus and Settings are available. Settings → Privacy → Presentation privacy uses Windows presentation mode. It cannot detect every screen recording, video call or camera.

The audio bars follow the default multimedia output endpoint, including audio without media metadata. They show a short history of peak amplitude. Separate outputs and exclusive-mode playback can be missed. Click album art to pick a player. Scroll horizontally over Music to skip. The Windows mixer shortcut uses Win + Ctrl + V.

Select displays in General, pets in Appearance, browser and meter controls in Music and Rich clips in Privacy. Notes → Notebook switches local notes. Shelf → Share opens the Windows share sheet for the chosen file. File transfers require a compatible installed or Windows sharing target.

## Run

Open bin/Nimi.exe on 64-bit Windows 11 with .NET Framework 4.8. The executable is unsigned and portable. It runs once per Windows session. Hover over the top-center capsule to expand it. Click inside to keep it open. Click away, press Escape or use × to close the panel. Right-click the tray icon to quit. Login startup defaults to off.

| Keys | Action |
| --- | --- |
| Ctrl + Alt + Space | Toggle the island |
| Ctrl + Alt + N | Open the floating note |
| Ctrl + Alt + V | Open clipboard history |
| Ctrl + Alt + P | Toggle manual privacy |
| Ctrl + Alt + Z | Restore the last item removed from the shelf or clipboard |

Clipboard capture starts disabled. Enable it under Settings → Privacy. Text can include passwords or other sensitive material. History holds 100 entries. Text is capped at 16,000 characters per item. Rich clips defaults on and includes copied file references and images up to 32 MiB encoded PNG and 32 million pixels each. The 256 MiB image budget evicts older unpinned images first. Full images are encrypted separately under LocalAppData\Nimi\ClipImages. Removing a copy keeps it available until Undo is replaced or the session ends. Pinned entries survive expiry. Search and press Enter to attempt to paste into the previous app. A click copies without pasting. Clear all clips also clears pins. Privacy hides personal panels, closes the floating note and pauses capture. Treat privacy as a convenience, not a guarantee against recording.

Preferences, clipboard entries, the note, imported events, alarm and shelf paths live in %LOCALAPPDATA%\Nimi\state.bin, protected with Windows current-user DPAPI. Other programs running as you can potentially read this data. Quit Nimi before removing that file to reset it. Shelf operations retain references to originals. They do not provide backups.

## Feature status

| Area | Implemented | Remaining work |
| --- | --- | --- |
| Island | Fixed transparent WPF window, interruptible spring, hover, click, tray, shortcuts, monitor selection, six pets, reduced motion, pitch-black notch and floating styles | True glass blur, exclusive fullscreen behavior, pet behavior parity, full trackpad gesture support |
| Music | Windows media session title, artist, artwork, previous/play/next, seek where supported, compact artwork, transient previews, volume slider, output meter, player picker, white visualizer, horizontal scroll, browser title option | Packaged app icons and more granular player rules |
| Today | Imports up to 500 upcoming events from local ICS files, file refresh, optional classic Outlook, local activities, next meeting, Join links, Google iCal, basic recurring events, Nimi alerts, multiple daily or one-time alarms | Full calendar provider integration, complex recurrence, Windows notification history and iPhone activities |
| Focus | 15/25/50 or custom minutes, progress, pause, extension, session restore, tray progress ring and keep-awake | Scheduled focus routines |
| Shelf and Drop | File staging, limited previews, Quick Share handoff, Windows Share, QR downloads with progress, copy, open, drag out, links to Windows Bluetooth transfer and sharing settings | In-island peer discovery and native transfer progress, encrypted browser transfers |
| Copies | Search, pin, retention, text, images, source attribution, video previews and file references | Remote website previews and rich-format paste |
| Notes | Pinned first line, local autosaved notebook with a detachable always-on-top window | Rich text and Apple Notes integration |
| Privacy and undo | Manual, presentation and camera privacy, Hello for Copies, app reopen, watched renames, Recycle Bin restore, shelf and clipboard undo | Automatic screen-sharing detection, full file recovery |
| System | Volume and power status peeks, brightness where supported via WMI, device battery rings when available, edge lighting, desktop groups and window thumbnails, Windows settings shortcuts | Per-earbud readings where unreported, direct pairing, lock screen integration and automatic installation |

ICS import replaces the prior list after a successful import. Use UTC, local times or Windows-recognized time zone IDs. Unsupported zones are skipped. Join recognizes HTTPS links on Zoom, Google Meet, Teams and Webex domains. Focus sessions restore after exit. Alerts require the app to be running. Alarms cannot wake a sleeping PC. Hardware and player support vary.

## Build and verify

From this folder in Windows PowerShell, run `powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1`. This invokes the Windows .NET Framework 64-bit compiler and references the installed Windows metadata. The icon is included. The included dependencies/zxing.dll is ZXing.Net 0.16.11 from NuGet, embedded in the executable by the build script. Its license is included. No separate SDK or package restore is required.

For an MSI, build with `-OutputDir bin\v82` and run `.\package.ps1 -WixDir path\to\wix` with the WiX 3.14.1 binaries.

Quit any running Nimi instance before testing. Run `Start-Process .\bin\Nimi.exe -ArgumentList '--test' -Wait` for panel renders and bin/test.txt. Run `Start-Process .\bin\Nimi.exe -ArgumentList '--window-test' -Wait` for a brief desktop test and bin/window-test.txt. The tests check rendering, API availability, a sample calendar event, timer restore, image conversion, clock formats, simulated audio peaks, privacy summary, shortcut conflicts and animation callbacks. Callback counts do not measure presented frames. The motion tests also simulate spring steps across refresh intervals from 60 to 240 Hz. These are not physical display measurements. Tests transfer a sample image over loopback. They do not exercise every control, native picker delivery or a second physical device.

Shell.cs and Motion.cs own the window, interruptible spring curves and previews. Media.cs and Audio.cs integrate the Windows player and audio endpoint. Time.cs handles timers and status. Calendar.cs handles ICS and the floating editor. Data.cs manages persistence, clipboard and the shelf. Nimi.cs contains the test harness.
