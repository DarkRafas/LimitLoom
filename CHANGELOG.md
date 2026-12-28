# Release history

## 1.7.0 · Prerelease

- Adds optional Gemini and Claude + GPT model groups through Antigravity CLI. Each group has independent weekly and five-hour readings where reported.
- Shows remaining counts without inferring percentages and suppresses alerts without a known reset. Existing provider choices are preserved.

## 1.6.0 · Public prerelease

- Tracks weekly local usage by default, with optional Codex account tracking and Claude Code integration.
- Provides per-user Windows installation, two macOS architectures and an experimental Linux build.
- Aligns app, shared library and installer product metadata. Adds versioned software inventories and font and library attributions.
- Keeps automatic updates off in standard builds. The Windows installer is unsigned and the Mac archives are ad hoc signed for local validation only.

[Code signing policy](CODE_SIGNING.md) · [Privacy](PRIVACY.md)

## 1.5.2 · Internal

- First-run local mode, optional online tracking, connection guidance and offline About documents.
- Explicit Windows startup choice and optional preference removal on uninstall.
- Standard release packages, dependency inventories and checksums for Windows, macOS and Linux.

## 1.5.1 · Internal

Hardened account process cleanup, platform integration and dependency locks. Restricted local update handoff to preview builds and reduced Windows installer size.

## 1.5.0 · Internal

Migrated to .NET 10 and improved background scheduling, reader allocations and tray recovery.

## 1.4.0 · Internal

Added optional Codex account tracking for usage across devices.

[Code signing policy](CODE_SIGNING.md) · [Privacy](PRIVACY.md)
