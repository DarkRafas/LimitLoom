<p align="center"><img src="Desktop/Assets/LimitLoom.png" width="84" alt=""></p>
<h1 align="center">LimitLoom</h1>
<p align="center">AI usage, reset times and alerts on your desktop.</p>
<p align="center"><a href="#downloads">Downloads</a> · <a href="#install-with-an-agent">Install with an agent</a> · <a href="#connect-your-providers">Connect providers</a> · <a href="#installation-and-removal">Installation</a> · <a href="PRIVACY.md">Privacy</a> · <a href="CODE_SIGNING.md">Code signing policy</a></p>

Track Codex, Claude Code and Gemini usage on your desktop. Antigravity reports Gemini and Claude + GPT limits separately. Keep the widget on top or tuck it into the tray or menu bar. Get an alert at 75%, 90% and 95% used.

## Downloads

**LimitLoom 1.7.0 prerelease** · [Release notes](https://github.com/DarkRafas/LimitLoom/releases/tag/v1.7.0) · [SHA-256 checksums](https://github.com/DarkRafas/LimitLoom/releases/download/v1.7.0/SHA256SUMS-all.txt) · [Installation steps](#installation-and-removal)

| Platform | Download | Status | Components |
|---|---|---|---|
| Windows x64 | **[Setup.exe](https://github.com/DarkRafas/LimitLoom/releases/download/v1.7.0/LimitLoom-1.7.0-Windows-x64-Setup.exe)** | Unsigned · Per-user installer | [Inventory](https://github.com/DarkRafas/LimitLoom/releases/download/v1.7.0/LimitLoom-1.7.0-win-x64.cdx.json) |
| macOS Apple Silicon | **[ARM64 ZIP](https://github.com/DarkRafas/LimitLoom/releases/download/v1.7.0/LimitLoom-1.7.0-osx-arm64.zip)** | Ad hoc signed · Unnotarized | [Inventory](https://github.com/DarkRafas/LimitLoom/releases/download/v1.7.0/LimitLoom-1.7.0-osx-arm64.cdx.json) |
| macOS Intel | **[Intel ZIP](https://github.com/DarkRafas/LimitLoom/releases/download/v1.7.0/LimitLoom-1.7.0-osx-x64.zip)** | Ad hoc signed · Unnotarized | [Inventory](https://github.com/DarkRafas/LimitLoom/releases/download/v1.7.0/LimitLoom-1.7.0-osx-x64.cdx.json) |
| Linux x64 | **[tar.gz](https://github.com/DarkRafas/LimitLoom/releases/download/v1.7.0/LimitLoom-1.7.0-linux-x64.tar.gz)** | Unsigned · Experimental | [Inventory](https://github.com/DarkRafas/LimitLoom/releases/download/v1.7.0/LimitLoom-1.7.0-linux-x64.cdx.json) |

Windows may show an unknown publisher warning. Apple has not notarized the Mac apps, so Gatekeeper may block them. [All releases](https://github.com/DarkRafas/LimitLoom/releases) · [Build from source](BUILD.md#candidate-builds)

<p align="center"><img src="docs/images/LimitLoom.png" width="350" alt="Dashboard with sample weekly usage and reset times"></p>

<details>
<summary>Compact view and preferences · sample data</summary>
<p><img src="docs/images/LimitLoom-compact.png" width="320" alt="Compact weekly meters"> <img src="docs/images/LimitLoom-settings.png" width="320" alt="Provider, login and notification controls"></p>
</details>

## Connect your providers

Open **Preferences** using the sliders. Select a provider below for step-by-step setup.

| Provider | How to connect | Refresh |
|---|---|---|
| [Codex local](Desktop/README.md#codex-on-this-computer) | Leave **Show Codex** on. Use Codex on this computer. | 15 seconds |
| [Codex across devices](Desktop/README.md#codex-across-devices) | Enable **Use Codex account online**. Sign in to the same workspace. | 2 minutes |
| [Claude Code](Desktop/README.md#claude-code) | Enable **Show Claude Code**. Open **Claude Code setup** and merge the copied status line into your Claude settings. Requires Python 3.8+. | 15 seconds |
| [Gemini](Desktop/README.md#gemini-and-antigravity) | Install the Antigravity CLI, run `agy login` and select **Gemini via Antigravity**. | 2 minutes |
| [Antigravity](Desktop/README.md#gemini-and-antigravity) | Use the same Google login and select **Antigravity · Claude + GPT** for the shared third-party quota. | Same Google check |

Google reports different windows by plan. Compare **Refresh** with `agy usage`. LimitLoom shows the percentage used, so 80% remaining means 20% used. Gemini web and AI Studio API quotas are separate.

[Full setup and troubleshooting](Desktop/README.md) · [Alerts and startup](Desktop/README.md#alerts-and-startup) · [Privacy](PRIVACY.md)

## Install with an agent

Copy this prompt into a coding agent that can run commands on your computer.

```text
Help me install LimitLoom 1.7.0 from https://github.com/DarkRafas/LimitLoom/releases/tag/v1.7.0.
Identify my OS and hardware architecture. Stop if unsupported or if the same
or a newer version is installed. Download only the matching release asset.
Check its SHA-256 against the value below. Stop on any mismatch.

Windows x64 — LimitLoom-1.7.0-Windows-x64-Setup.exe
1af9a29dc0e9de130a5f81d37c84a75502ef64627bfac9ae8850ed53d48233c1
macOS Apple Silicon — LimitLoom-1.7.0-osx-arm64.zip
a7e60bbbc2019f74a1622e78795bd1bed4e250dfdb00530d3b38c7509ea136ed
macOS Intel — LimitLoom-1.7.0-osx-x64.zip
a18fbaa313bf7ec85d72e657f97f2b1185b1a10784fe070954d4c70c947d3537
Linux x64 — LimitLoom-1.7.0-linux-x64.tar.gz
170329d29c8cd560f55bbdd2877cee4867bb2c8a3dd993f6e116e5f62ced5075

Explain the signing status and ask before installing. Windows and Linux
are unsigned. Mac builds are ad hoc signed and unnotarized. Linux is experimental.
Quit any running instance from the tray or menu bar. Keep settings and login choices.
Use the interactive Windows installer, move the extracted Mac app to Applications,
or extract Linux to a permanent user folder. Do not elevate privileges, bypass
security warnings, read credentials or inspect usage logs. Stop if blocked.
Launch once and confirm the widget and tray or menu bar icon work with me.
Ask which providers I want. Follow the provider guide in Desktop/README.md.
Let me complete sign-in and choose my plan. Do not change existing status lines
or enable online checks without my permission.
```

## Installation and removal

On Windows, open PowerShell in the download folder and run

```powershell
Get-FileHash -Algorithm SHA256 .\LimitLoom-1.7.0-Windows-x64-Setup.exe
```

On macOS, run `shasum -a 256` followed by the ZIP filename. On Linux, run `sha256sum LimitLoom-1.7.0-linux-x64.tar.gz`.

Compare the hash with the matching filename in [SHA256SUMS-all.txt](https://github.com/DarkRafas/LimitLoom/releases/download/v1.7.0/SHA256SUMS-all.txt). Stop if it differs. A matching hash verifies file integrity but cannot establish publisher identity.

- **Windows x64** — Quit any running copy from the tray, then open the downloaded installer. The per-user installer includes the Codex client. Choose launch at login during installation or later. Remove it from Installed Apps. Settings are retained unless you select their removal.
- **macOS** — Check **About This Mac** for an Apple chip or Intel processor. Unzip the matching download and move LimitLoom.app to Applications. If Gatekeeper blocks it, stop. Disable login and quit before moving it to Trash.
- **Linux x64** — Extract the archive to a permanent directory and run `./LimitLoom` inside the extracted `LimitLoom` folder. Your desktop may need a status notifier extension. Turn off login, quit and remove the extracted folder to uninstall.

On Mac and Linux, account mode needs a separately installed Codex client. For Claude Code, use Preferences → Claude Code setup and merge the adapter into your existing configuration. Remove its entry before moving the app. [Detailed guide](Desktop/README.md)

## Frequently asked questions

**Why does the percentage stay the same?** Local reports follow this computer. For remote work enable account mode and check the reading time, account and workspace. A successful refresh can return the same percentage.

**Does closing the widget stop checks?** With Close to tray enabled, monitoring continues. Choose Quit LimitLoom from the tray or menu bar to exit.

**Does it store my password?** The Codex and Antigravity clients manage sign-in. LimitLoom uses their existing sessions when you opt in. See [data storage and controls](PRIVACY.md).

**Can I upgrade from 1.6.0?** Quit the old instance first. Keep the same installation path and back up your preferences. The installer retains settings by default. Earlier Codex Weekly Widget installations are separate applications.

## Project history

LimitLoom grew from [Codex Weekly Widget](https://github.com/DarkRafas/codex-weekly-widget). The original Windows widget was followed by a shared cross-platform desktop app. The [earlier releases](https://github.com/DarkRafas/codex-weekly-widget/releases) are historical builds. This independent project is unaffiliated with OpenAI, Anthropic and Google.

## Development

[Build and test](BUILD.md) · [Contribute](CONTRIBUTING.md) · [Release notes](CHANGELOG.md) · [Report a security concern](SECURITY.md)

One .NET 10 and Avalonia codebase serves all three platforms. Standard builds do not install unsigned local updates. LimitLoom is distributed under the [MIT license](LICENSE). [Third-party notices](THIRD_PARTY_NOTICES.md)

## Code signing policy

[Code signing policy](CODE_SIGNING.md) · [Privacy policy](PRIVACY.md). The 1.7.0 prerelease is unsigned on Windows. No signing provider has approved this release.
