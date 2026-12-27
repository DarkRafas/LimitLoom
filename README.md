# LimitLoom

See how much of your weekly Codex or Claude Code allowance you’ve used, how much is left and when it resets. LimitLoom runs as a small desktop widget with a menu bar or tray icon.

**1.5.2 release candidate · Unreleased.** No public installer or signing approval is implied. This project grew out of Codex Weekly Widget. It is independent of OpenAI and Anthropic.

<img src="docs/images/LimitLoom.png" width="350" alt="Sample dashboard showing weekly Codex and Claude readings">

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

## Development

[Build and test](BUILD.md) · [Contribute](CONTRIBUTING.md) · [Release notes](CHANGELOG.md) · [Report a security concern](SECURITY.md)

One .NET 10 and Avalonia codebase serves all three platforms. Standard builds do not install unsigned local updates. LimitLoom is distributed under the [MIT license](LICENSE). [Third-party notices](THIRD_PARTY_NOTICES.md)

## Code signing policy

[Code signing policy](CODE_SIGNING.md) · [Privacy policy](PRIVACY.md). This candidate is unsigned on Windows. No signing provider has approved this release.
