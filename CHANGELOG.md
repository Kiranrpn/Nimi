# Nimi release history

## 0.9.6

Settings → About now checks for stable releases on GitHub. The island can notify you when an update is available. Clipboard monitoring pauses in privacy mode and stops when you turn history off.

## 0.9.5

This release builds on 0.9.3. Full, Half and Mini center visible controls and use the same spacing in the appearance preview. Hover can retry after a temporary interruption or when the island reappears beneath the pointer. Check Settings → Pointer behavior and per-app rules if you prefer Peek or Click only.

## 0.9.3

The island uses a smaller transparent surface at rest while retaining its full internal layout. Animated pets reuse their drawing geometry, and move with the visualizer on the same rendering clock during playback. Steps and blinks ease in and out. The transition engine shares compact spring data sampled at 240 Hz and interpolates between samples at the display cadence. The island uses WPF software rendering for its small layered window. Settings and secondary windows keep the system default.

## 0.9.2

Drag a file from Shelf onto the background of an open File Explorer folder or a visible subfolder. Files move across drives as well as within one drive. The original folder gets a numbered copy. Existing names are preserved. A receiving app gets the file as an attachment and decides when to upload it. Shelf removes accepted drops without waiting for remote upload confirmation. Canceled or failed drops stay on Shelf. Internal drags reorder rows.

In Settings → Productivity, choose Always copy to keep originals. Turn off Remove after successful drop to keep Shelf references and follow moved files. Unsupported or ambiguous Explorer destinations remain on Shelf. For a reliable move, use a regular folder in Windows File Explorer. Third-party file managers use the app drop behavior.

## 0.9.0

Shelf and Copies fill the row until you point at them. Shelf toolbar icons expand to show their labels. Island hover still uses a 32 ms filter. Tab hover requires movement away from the initial pointer position, a 155 ms dwell and a 380 ms opening grace period. Clicks work immediately. Scroll positions and recent clipboard searches stay in memory only.

Settings → Privacy → Save clip sources records available clipboard app and web path information for new copies. For pictures it may also show the foreground app when the clipboard changed. This context cannot prove which app or page a screenshot depicts. Search Copies by source or open View for details. Settings → Appearance → Hide empty bell is available when Notifications is selected.

## 0.8.5

Hover over a copy for View, Pin or Unpin, Copy and Remove. Clicking the item also copies it. Shelf reveals View, Send, Open, Copy and Remove on hover. Pause on an unlabeled action icon for a short hint. Find Sharing settings and Devices under Settings → Productivity. In Appearance, Expanded clock and Expanded battery are independent of the resting island.

## 0.8.3

Settings → Tabs and Settings → General share the same Open island to choice. Last used tab includes hover switches. Last clicked tab remembers a click on a tab (including a tab already previewed) or keyboard tab selection. It starts on Today until you select a tab. Pick a specific visible tab for a fixed opening view, or Smart for activity-based selection. Switch on hover works independently.

## 0.8.2

Hover over a tab for 80 ms to switch without pinning the island. Disable Switch on hover in Settings → Tabs for click-only navigation. During QR sharing, click to leave the active transfer. Hovering over a meeting preview opens the island. Point directly at an alarm action to use it.

Settings → Appearance → Resting indicator → Notifications combines Windows Notification Center items with unread Nimi alerts. Windows items refresh every four seconds while the indicator is enabled outside privacy mode. Nimi reads the count without storing notification contents. If access is unavailable, only Nimi alerts count. Dismiss Windows notifications in Notification Center and clear Nimi alerts by opening Today → Recent alerts.

## 0.8.1

In Settings → Appearance, choose a resting indicator (audio visualizer, battery percentage, unread Nimi alerts or none). Open Recent alerts in Today to clear the session count. The standard island shows the clock before the song title during playback. Small prioritizes the time and Mini keeps a single indicator. The global audio visualizer switch still controls playback bars.

Shelf and the sharing picker fan out up to three thumbnail cards with an overflow count. Selecting files updates the stack. Supported local images load in the background. Other items show type icons. Notifications animate their symbols, device charge levels and transitions between compact and wide alerts.

Music retries late Windows artwork and responds to image updates with unchanged track metadata. Nimi uses the player’s Windows media session. No external cover search is performed.

Delete the current note from Notes or the floating editor. Undo restores its text, image, position and pin. If you write a replacement first, Undo keeps it in the notebook. Undo lasts until the next undoable action or app exit. Notebook entries have a separate Delete button.

Todoist priorities are not imported. Calendar events from Todoist can appear through a subscribed calendar. The Google subscription supports one calendar at a time and refreshes every 15 minutes.

## 0.8

The 32 ms hover filter and solid black background are unchanged. Shorter closing springs and an animated selection pill accompany tab changes. Moving between standard panels slides the old content out. Sensitive views skip the outgoing animation. Closing with × waits for pointer exit before reopening. Nimi suspends hover while Settings or the guide is open.

Appearance includes a size preview, clock and sparkle switches and fixed icon-only navigation. Mini shows a white focus ring during sessions. Right-click the compact island to pause or resume. Focus has a Restart button. Today accepts “7:30 tomorrow” in the alarm field. With the island collapsed and previews enabled, the alarm offers five-minute snooze and dismissal. Alarms only run while Nimi and the computer are awake.

Settings remembers your last section. Search finds sections by keyword. Notifications has separate switches for volume, brightness, song changes, power, Bluetooth, meetings, focus, alarms and sharing. Activity previews remains a master switch for temporary activity cards. Reset is scoped to a section and preserves user content, startup registration, privacy protections and external calendar connections. About provides release checks, island notification settings and the local guide. Downloads are manual.

Music decodes artwork in the background and batches player updates. The monochrome meter responds to quiet passages and decays on silence. Double-click artwork to return to a supported player, right-click to select a source. Album images retain their original color.

Drag within Shelf to reorder. Drag out to move or attach. Local file sizes and availability are checked as rows load. The trash icon clears Shelf references with Undo and keeps originals. Copies separates pins and shows timestamps, highlights search terms and supports right-click actions. Text entries paste as plain text. In Notes use Ctrl + N for a new note or Ctrl + L for the searchable notebook. Rename edits the first line. Each saved note keeps its own caret and scroll position.

One-click QR sharing includes a countdown ring, Copy link, transfer speed, completion feedback and New code after the link closes. The generated HTTP URL allows anyone with access to the link and network to download once. Only share on trusted networks. A completed transfer means the server finished transmitting the file. Google and Windows still control native discovery and delivery.
