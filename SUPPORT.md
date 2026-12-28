LimitLoom help · 1.7.0

Gemini and Antigravity
Install Google's Antigravity CLI separately from https://antigravity.google/docs/cli/ and sign in with a supported Google plan. Check that agy usage --json works in a terminal. Keep the output private. Windows checks %LOCALAPPDATA%\agy\bin\agy.exe and %USERPROFILE%\.gemini\bin\agy.exe. Mac and Linux check ~/.local/bin/agy, /opt/homebrew/bin/agy, /usr/local/bin/agy and /usr/bin/agy.

Enable Gemini via Antigravity for Google's models or Antigravity · Claude + GPT for the shared third-party quota. These are separate from Claude Code and Codex. Refresh checks both selected groups together. If a group is missing, verify your plan and update the CLI. API-key billing, Gemini web activity and AI Studio project quotas are outside this integration.

Local readings come from this computer. For remote sessions, enable Codex account mode in Preferences. Sign in to the same account and workspace as your other computer. The footer shows the source and time of the reading. An unchanged percentage can be normal.

Windows includes the Codex client. On Mac, install ChatGPT with Codex or the Codex app in Applications, or install the official CLI in /opt/homebrew/bin or /usr/local/bin. Linux checks /usr/bin and /usr/local/bin. If offline, check your connection and choose Refresh. Last account means a cached reading. Local fallback may be older. Expired usage is unavailable until a fresh reading arrives.

Use the tray or menu bar icon to restore or quit. Confirm the icon is available before enabling Close to tray. Alerts are in-app popups. Choose Test in Preferences to try one.

For help, use the Issues tab of the repository where you obtained the app. Include OS, app version, mode and steps with sample data only. Never post logs, tokens, account details or raw screenshots. Report security concerns privately to the maintainer.

Codex and Claude Code setup
Leave Show Codex enabled for local reports. For remote sessions, turn on Use Codex account online, choose Sign in if needed and confirm Account appears after Refresh.
For Claude Code, install Python 3.8 or newer, enable Show Claude Code, then choose Claude Code setup and Copy statusLine JSON. Merge the statusLine entry into ~/.claude/settings.json, preserving other settings. If a status line already exists, use a wrapper or restore it when disconnecting. Restart Claude Code and use it normally. The weekly meter needs a seven-day quota report.

Google setup
Run agy login and finish in the browser. Return to the terminal for plan selection. Check agy login --status and agy usage. Some accounts provide only a weekly Gemini limit.

Full guide at https://github.com/DarkRafas/LimitLoom/blob/main/Desktop/README.md
