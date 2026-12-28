LimitLoom privacy and data use

Local mode
By default, LimitLoom reads weekly quota information from local Codex session reports. These files can contain private conversation data. The reader scans report content on this device. LimitLoom does not transmit conversations, upload logs or store a copy of your sessions. Local results may lag behind remote sessions.

Account mode
Only enable this if you want the Codex client to contact OpenAI using your account. LimitLoom requests usage at startup, about every two minutes and when you select Refresh. Failed requests retry after 30, 60 and then 120 seconds. Checks continue when hidden. The client handles sign-in, credentials and network requests under its own settings. Windows includes the client. Mac and Linux use a separate installation. When account data is unavailable, LimitLoom also checks local reports and labels the source. Browser sign-in can affect other tools using the same profile. LimitLoom does not request your password, save raw replies or start conversations. Turning account mode off stops these checks without signing out of Codex. Use the client to end its session. See https://openai.com/policies/privacy-policy/

Optional Gemini and Antigravity tracking
Both options are off by default. Either option allows LimitLoom to run the separately installed Google Antigravity CLI (agy usage --json) on activation, startup, manual refresh and about every two minutes, including while hidden. The CLI contacts Google using its signed-in account. LimitLoom sends no model prompt, reads no credential files and discards the raw response and diagnostics. It keeps quota values in memory and saves the selected options, alert thresholds reached and reset times locally. Turn off both options to stop polling. The client manages its own sign-in and data practices. See https://policies.google.com/privacy

Optional Claude Code integration
The local adapter receives Claude Code status data and replaces ~/.limitloom/claude.json with the weekly percentage, reset and sample time. It sends nothing to LimitLoom servers. Existing Claude Code service settings still apply. See https://www.anthropic.com/legal/privacy

Storage and controls
Preferences, window position, alert thresholds reached and reset times stay in ~/.limitloom/desktop.json until changed or removed. The widget, tray and alerts can show usage on your screen. Disable alerts in Preferences. LimitLoom has no analytics or automatic online update service. Launch at login adds a startup entry for your user. Disable it before moving or removing the app.

To clear saved state, quit LimitLoom and remove desktop.json. Disable the Claude adapter before removing claude.json. This does not delete provider sessions or credentials. Windows uninstall offers optional removal of desktop.json.
