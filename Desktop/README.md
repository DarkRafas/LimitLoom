# Connect your providers

Open **Preferences** using the sliders at the top of the widget. First launch enables local Codex reports and usage alerts. Account checks and other providers are optional. Enable a new provider before hiding your last visible one.

## Codex on this computer

1. Leave **Show Codex** on and **Use Codex account online** off.
2. Use Codex locally. LimitLoom looks for weekly quota reports under `CODEX_HOME` or `~/.codex`. No separate LimitLoom login is needed.
3. Select **Refresh**. The footer should show **Local report** and its timestamp. If a remote session leaves no local report, use account mode.

## Codex across devices

1. Windows includes the client. On macOS, use ChatGPT with Codex or Codex in Applications, or install the [Codex CLI](https://developers.openai.com/codex/cli/). Linux needs the CLI. See [supported paths](../SUPPORT.md).
2. Turn on **Show Codex** and **Use Codex account online**. If the client already has a session, try **Refresh** first. Otherwise choose **Sign in** and finish in the browser with the same account and workspace you use on other computers.
3. Check for **Account** and a recent timestamp. Checks run every two minutes, including while hidden. **Last account** means a check failed and a previous reading remains valid. **Local fallback** means the widget is using a local report.

To switch accounts, disable online mode, change accounts in Codex and enable it again. Signing in can change the profile shared by other Codex tools.

## Claude Code

1. Install Python 3.8 or later. Confirm `python --version` on Windows or `python3 --version` on macOS and Linux.
2. Select **Show Claude Code → Claude Code setup → Copy statusLine JSON** in Preferences.
3. Back up `~/.claude/settings.json` (Windows `%USERPROFILE%\\.claude\\settings.json`). If the file is new, paste the copied JSON. Otherwise merge only the `statusLine` property into the existing JSON object. If another status line is configured, preserve it and use a [wrapper that passes the same input to both commands](https://code.claude.com/docs/en/statusline). Avoid duplicate keys.
4. Restart Claude Code and use it normally. The adapter needs a report containing `rate_limits.seven_day`. Once available, the widget checks the local summary every 15 seconds. This works independently of the Antigravity Claude + GPT meter.

To disconnect, restore your previous status line and hide Claude Code. Update the adapter path if you move the app. The local summary lives in `~/.limitloom/claude.json`.

## Gemini and Antigravity

Both options use the same Google sign-in. Install the [official Antigravity CLI](https://antigravity.google/docs/getting-started/?tab=cli) separately on each computer. Open a new terminal or PowerShell window and run these commands one at a time.

```sh
agy --version
agy login
agy login --status
agy usage
```

Finish sign-in in your browser, then return to the terminal to select your plan if prompted. Skip `agy login` if the intended account is already connected. Keep account details and raw output private.

| In Preferences | What to compare with `agy usage` |
|---|---|
| **Gemini via Antigravity** | The shared Gemini model quota. This excludes the Gemini web app and AI Studio API billing. |
| **Antigravity · Claude + GPT** | The third-party model quota inside Antigravity. This is separate from your Claude Code and Codex accounts. |

Enable either option or both. Click **Refresh** and look for **Checked** beside Antigravity. The two groups share one online request every two minutes. Turn off both to stop Google polling.

- A CLI reading of 80% remaining corresponds to 20% used. A count is displayed as a count.
- Only windows reported by your plan appear. Some accounts show just Gemini weekly. A disabled window shows **Unavailable**. Alerts require a percentage and a future reset time.
- If the group is missing, check your [plan's quota display](https://antigravity.google/docs/cli/commands/usage/) and verify that `agy usage --json` works privately. Use Google account sign-in. API-key sessions do not provide this plan report.
- If the widget cannot find the CLI, check the [installation paths](../SUPPORT.md). Having the Antigravity desktop app alone may be insufficient.

## Alerts and startup

**Test** shows an eight-second popup. Thresholds are 75%, 90% and 95% used. A jump across several thresholds produces one alert for the reading. The widget remembers triggered thresholds until the quota resets.

Check that the tray or menu bar icon restores the widget before enabling **Close to tray**. **Quit LimitLoom** ends background checks. Disable **Launch at login** before moving the app.

[Back to downloads](../README.md#downloads) · [Privacy](../PRIVACY.md) · [Support](../SUPPORT.md)
