<p align="center"><img src="Desktop/Assets/LimitLoom.png" width="84" alt=""></p>
<h1 align="center">LimitLoom</h1>
<p align="center">Weekly AI usage, reset times and alerts on your desktop.</p>
<p align="center"><a href="#downloads">Downloads</a> · <a href="#install-with-an-agent">Install with an agent</a> · <a href="#choose-how-to-track-usage">Tracking modes</a> · <a href="#installation-and-removal">Installation</a> · <a href="PRIVACY.md">Privacy</a> · <a href="CODE_SIGNING.md">Code signing policy</a></p>

See how much of your Codex or Claude Code allowance is left before starting a long task. Keep the widget on top or tuck it into the tray or menu bar. Get an alert at 75%, 90% and 95% used.

## Downloads

**LimitLoom 1.6.0 prerelease** · [Release notes](https://github.com/DarkRafas/LimitLoom/releases/tag/v1.6.0) · [SHA-256 checksums](https://github.com/DarkRafas/LimitLoom/releases/download/v1.6.0/SHA256SUMS-all.txt) · [Installation steps](#installation-and-removal)

| Platform | Download | Status | Components |
|---|---|---|---|
| Windows x64 | **[Setup.exe](https://github.com/DarkRafas/LimitLoom/releases/download/v1.6.0/LimitLoom-1.6.0-Windows-x64-Setup.exe)** | Unsigned · Per-user installer | [Inventory](https://github.com/DarkRafas/LimitLoom/releases/download/v1.6.0/LimitLoom-1.6.0-win-x64.cdx.json) |
| macOS Apple Silicon | **[ARM64 ZIP](https://github.com/DarkRafas/LimitLoom/releases/download/v1.6.0/LimitLoom-1.6.0-osx-arm64.zip)** | Ad hoc signed · Unnotarized | [Inventory](https://github.com/DarkRafas/LimitLoom/releases/download/v1.6.0/LimitLoom-1.6.0-osx-arm64.cdx.json) |
| macOS Intel | **[Intel ZIP](https://github.com/DarkRafas/LimitLoom/releases/download/v1.6.0/LimitLoom-1.6.0-osx-x64.zip)** | Ad hoc signed · Unnotarized | [Inventory](https://github.com/DarkRafas/LimitLoom/releases/download/v1.6.0/LimitLoom-1.6.0-osx-x64.cdx.json) |
| Linux x64 | **[tar.gz](https://github.com/DarkRafas/LimitLoom/releases/download/v1.6.0/LimitLoom-1.6.0-linux-x64.tar.gz)** | Unsigned · Experimental | [Inventory](https://github.com/DarkRafas/LimitLoom/releases/download/v1.6.0/LimitLoom-1.6.0-linux-x64.cdx.json) |

Windows may show an unknown publisher warning. Apple has not notarized the Mac apps, so Gatekeeper may block them. [All releases](https://github.com/DarkRafas/LimitLoom/releases) · [Build from source](BUILD.md#candidate-builds)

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

## Install with an agent

Copy this prompt into a coding agent that can run commands on your computer.

```text
Help me install LimitLoom 1.6.0 from https://github.com/DarkRafas/LimitLoom/releases/tag/v1.6.0.
Identify my OS and hardware architecture. Stop if unsupported or if the same
or a newer version is installed. Download only the matching release asset.
Check its SHA-256 against the value below. Stop on any mismatch.

Windows x64 — LimitLoom-1.6.0-Windows-x64-Setup.exe
41ed6721f7a25a19801a4771e9a3c9d468dceafe3aa87f3a08246f0f7a31b3cf
macOS Apple Silicon — LimitLoom-1.6.0-osx-arm64.zip
984b51c5b1a4ceb53c8e12aacb4d3e5fbec95135116334e90448657708ecd546
macOS Intel — LimitLoom-1.6.0-osx-x64.zip
d44848eadf0fe1d598270021204a4b00b0da55364d8d484705aa1231320d7d0a
Linux x64 — LimitLoom-1.6.0-linux-x64.tar.gz
d016b73d7d1431e9e792ff7202c959036890368a2a3b8ddc839d591e7793e829

Explain the signing status and ask before installing. Windows and Linux
are unsigned. Mac builds are ad hoc signed and unnotarized. Linux is experimental.
Quit any running instance from the tray or menu bar. Keep settings and login choices.
Use the interactive Windows installer, move the extracted Mac app to Applications,
or extract Linux to a permanent user folder. Do not elevate privileges, bypass
security warnings, read credentials or inspect usage logs. Stop if blocked.
Launch once and confirm the widget and tray or menu bar icon work with me.
```

## Installation and removal

On Windows, open PowerShell in the download folder and run

```powershell
Get-FileHash -Algorithm SHA256 .\LimitLoom-1.6.0-Windows-x64-Setup.exe
```

On macOS, run `shasum -a 256` followed by the ZIP filename. On Linux, run `sha256sum LimitLoom-1.6.0-linux-x64.tar.gz`.

Compare the hash with the matching filename in [SHA256SUMS-all.txt](https://github.com/DarkRafas/LimitLoom/releases/download/v1.6.0/SHA256SUMS-all.txt). Stop if it differs. A matching hash verifies file integrity but cannot establish publisher identity.

- **Windows x64** — Quit any running copy from the tray, then open the downloaded installer. The per-user installer includes the Codex client. Choose launch at login during installation or later. Remove it from Installed Apps. Settings are retained unless you select their removal.
- **macOS** — Check **About This Mac** for an Apple chip or Intel processor. Unzip the matching download and move LimitLoom.app to Applications. If Gatekeeper blocks it, stop. Disable login and quit before moving it to Trash.
- **Linux x64** — Extract the archive to a permanent directory and run `./LimitLoom` inside the extracted `LimitLoom` folder. Your desktop may need a status notifier extension. Turn off login, quit and remove the extracted folder to uninstall.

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

[Code signing policy](CODE_SIGNING.md) · [Privacy policy](PRIVACY.md). The 1.6.0 prerelease is unsigned on Windows. No signing provider has approved this release.
