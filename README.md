<p align="center"><img src="Desktop/Assets/LimitLoom.png" width="84" alt=""></p>
<h1 align="center">LimitLoom</h1>
<p align="center">Weekly AI usage, reset times and alerts on your desktop.</p>
<p align="center"><a href="#choose-how-to-track-usage">Tracking modes</a> · <a href="#installation-and-removal">Installation</a> · <a href="PRIVACY.md">Privacy</a> · <a href="CODE_SIGNING.md">Code signing policy</a></p>

**1.6.0 · Local release candidate** &nbsp; Windows x64 · macOS Apple Silicon and Intel · Linux x64 (experimental)

See how much of your Codex or Claude Code allowance is left before starting a long task. Keep the widget on top or tuck it into the tray or menu bar. Get an alert at 75%, 90% and 95% used.

<p align="center"><img src="docs/images/LimitLoom.png" width="350" alt="Dashboard with sample weekly usage and reset times"></p>

<details>
<summary>Compact view and preferences · sample data</summary>
<p><img src="docs/images/LimitLoom-compact.png" width="320" alt="Compact weekly meters"> <img src="docs/images/LimitLoom-settings.png" width="320" alt="Provider, login and notification controls"></p>
</details>

## Choose how to track usage

| Mode | What you see | When it refreshes |
|---|---|---|
| Codex local, default | Weekly reports on this computer | Every 15 seconds while active |
| Codex account, opt-in | The signed-in account, including remote sessions | Every two minutes, with earlier retries on failure |
| Claude Code, optional | The latest local status line summary | Checks the local file every 15 seconds |

Open **Preferences** to select providers, enable alerts at 75%, 90% and 95%, choose launch at login or switch to compact view. Try the tray or menu bar icon before enabling **Close to tray**. Choose **Quit LimitLoom** there to stop background checks.

**Account mode** uses the official Codex client. Sign in to the same account and workspace you use elsewhere. The footer shows the source and last reading time. Local fallback and cached account data can be older. Use **Refresh** to check again. [Privacy](PRIVACY.md) · [Troubleshooting](SUPPORT.md)

## Installation and removal

These steps describe candidate packages built from source. Verify the matching SHA-256 checksum before use. A matching hash alone does not establish publisher identity.

- **Windows x64** — Close any running copy from the tray. The per-user installer includes the Codex client. Choose launch at login during installation or later. Remove it from Installed Apps. Settings are retained unless you select their removal.
- **macOS** — Choose the Apple Silicon or Intel archive. The current candidate is ad hoc signed and has no Apple notarization. For development use the [source build](BUILD.md). Do not bypass Gatekeeper. For a trusted distribution, move LimitLoom.app to Applications before enabling login. Disable login and quit before moving it to Trash.
- **Linux x64** — Extract the archive to a permanent directory and run ./LimitLoom there. Your desktop may need a status notifier extension. Turn off login, quit and remove the extracted folder to uninstall.

On Mac and Linux, account mode needs a separately installed Codex client. For Claude Code, use Preferences → Claude Code setup and merge the adapter into your existing configuration. Remove its entry before moving the app. [Detailed guide](Desktop/README.md)

## Frequently asked questions

**Why does the percentage stay the same?** Local reports follow this computer. For remote work enable account mode and check the reading time, account and workspace. A successful refresh can return the same percentage.

**Does closing the widget stop checks?** With Close to tray enabled, monitoring continues. Choose Quit LimitLoom from the tray or menu bar to exit.

**Does it store my password?** LimitLoom leaves sign-in to the Codex client. The optional account mode uses that client's session. See [data storage and controls](PRIVACY.md).

**Can I update over 1.5.2?** Quit the old instance first. Keep the same installation path and back up your preferences. The installer retains settings by default. Earlier Codex Weekly Widget installations are separate applications.

## Project history

LimitLoom grew from [Codex Weekly Widget](https://github.com/DarkRafas/codex-weekly-widget). The original Windows widget was followed by a shared cross-platform desktop app. The [earlier releases](https://github.com/DarkRafas/codex-weekly-widget/releases) are historical builds. This independent project is unaffiliated with OpenAI and Anthropic.

## Development

[Build and test](BUILD.md) · [Contribute](CONTRIBUTING.md) · [Release notes](CHANGELOG.md) · [Report a security concern](SECURITY.md)

One .NET 10 and Avalonia codebase serves all three platforms. Standard builds do not install unsigned local updates. LimitLoom is distributed under the [MIT license](LICENSE). [Third-party notices](THIRD_PARTY_NOTICES.md)

## Code signing policy

[Code signing policy](CODE_SIGNING.md) · [Privacy policy](PRIVACY.md). This candidate is unsigned on Windows. No signing provider has approved this release.
