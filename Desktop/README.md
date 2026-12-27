# Using LimitLoom

On first launch, local Codex tracking and threshold alerts are enabled. Claude and online mode are off. Use **View dashboard** or **Done** to leave Preferences. Existing users retain their choices. Pin keeps the widget above other windows. Drag the title to move it.

<img src="../docs/images/LimitLoom-compact.png" width="350" alt="Compact mode with sample data">

## Account and local data

Local Codex mode reads weekly reports under CODEX_HOME or ~/.codex. It cannot see a session that is only on another computer. Enable **Use Codex account online** to ask the client for weekly limits. A browser sign-in may change the profile shared with other Codex tools. To change accounts, disable account mode, switch using Codex and enable it again.

**Account** means the last check succeeded. **Last account** means the last good sample is still valid but a check failed. **Local fallback** means a local report is available instead. An expired reading is unavailable, never assumed to be zero. Automatic checks continue when the widget is hidden.

## Claude Code

Enable Show Claude Code and select Claude Code setup. Python 3.8+ is required for the adapter. Review the generated command before merging statusLine into ~/.claude/settings.json. Preserve other entries and any existing status line. Restart Claude Code and send a request. The adapter writes a small summary into ~/.limitloom/claude.json. Remove its configuration before moving or uninstalling the app.

## Alerts and startup

Test shows an eight-second in-app popup. Crossing multiple thresholds in one reading produces a single alert. Previously reached thresholds are remembered until reset. No system notification history is written. Pin and Close to tray are independent. Check that your tray is accessible first.

Launch at login uses the current user's Run entry on Windows, a LaunchAgent on Mac or the XDG autostart folder on Linux. Turn this off before moving the executable. Use **About** for the local privacy, support and license documents.

[Back to overview](../README.md)
