# Build, verify and review

Use .NET SDK 10.0.405 for this candidate, Python 3.9+ and Git. The global SDK policy accepts later .NET 10 feature bands for development. Use a clean checkout. Restore uses NuGet and the per-platform lock files. Review any lock change separately. Run all commands from the repository root. On Windows use python in place of python3.

## Local checks

```sh
python3 tools/check.py
dotnet run --project Desktop -c Release -- --demo
```

Demo mode uses sample data. On macOS run `bash tools/test-mac.sh` in a graphical session for an isolated settings and tray test. AccountChecks uses a simulated client by default. Do not use live accounts in CI.

## Candidate builds

Use an empty parent location and a new output directory per invocation. A failed build may leave partial output. Do not distribute it. Intermediate builds and cached Codex files live in a sibling LimitLoom-build directory. On Mac use Xcode command line tools. Windows needs NSIS 3 on PATH. Run the preparation step to verify the pinned Codex download and license files before packaging. Only run commands for your target.

```sh
python3 tools/prepare-codex.py
python3 tools/release.py win-x64 ../out/windows
python3 tools/verify.py ../out/windows win-x64

python3 tools/release.py osx-arm64 ../out/apple
python3 tools/verify.py ../out/apple osx-arm64
python3 tools/release.py osx-x64 ../out/intel
python3 tools/verify.py ../out/intel osx-x64

python3 tools/release.py linux-x64 ../out/linux
python3 tools/verify.py ../out/linux linux-x64
```

Each folder contains an unsigned or ad hoc signed package, a CycloneDX inventory from resolved runtime libraries, and SHA256SUMS. The inventory does not enumerate all libraries statically linked inside upstream binaries. The build checks NuGet license declarations and collects license files present at package roots. Review embedded assets, upstream notices and redistribution terms separately. Checksums change after signing. Regenerate them for final signed artifacts.

## Approval checklist

1. Review the commit, dependency locks, bundled client hash, notices and build scripts. Confirm MFA and repository protections.
2. Run portable checks and the manual candidate workflow from the reviewed commit. Inspect the build logs and compare artifact inventories. The workflow only uploads review artifacts.
3. On clean systems verify startup choice, upgrades preserving settings, tray recovery, account sign-in and switching, offline retry, sleep, alerts, display changes and uninstall. Record the actual native platforms tested.
4. Obtain maintainer approval before any external signing submission. Verify signatures, notarization, post-signing hashes and clean installs before any public distribution. Retain the previous trusted installer for rollback.

For rollback quit the new process, preserve settings and reinstall the earlier trusted version. Avoid simultaneously running different versions with shared preferences.

## Continuous integration

Run `python3 tools/check_docs.py` from the repository root to check Markdown links to tracked files and headings. Pushes and pull requests limited to the documentation list in that script run only this check. Bundled notices, privacy and support text, mixed changes, unknown comparisons and manual runs get platform checks.

Routine tests use Windows, Linux and macOS 26 Intel. The candidate workflow still runs native tests and packaging on both Intel and Apple Silicon Macs. A separate workflow can retry one unassigned Mac job on a first attempt when GitHub reports hosted runner allocation failure. It never checks out the triggering revision. Test failures, ordinary cancellations and repeat attempts require review.
