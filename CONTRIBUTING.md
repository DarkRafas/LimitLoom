# Contributing

Use the shared Desktop and Core projects. Describe the user-visible change, data flows, supported platforms, backwards compatibility and tests. Use sample data only. Run [local checks](BUILD.md) and identify platforms you could not run.

For process launches, prefer explicit executable locations, structured arguments, cancellation and bounded waits. Validate persisted data and file sizes. Keep account output and credentials out of logs. Preserve preferences and opt-in choices. Include tests for failure and recovery. Do not add telemetry or network access without prior review.

Review dependency locks, licenses, native code and workflows alongside source. External changes need maintainer review. Signing and release decisions belong to the owner. [Private security reporting](SECURITY.md).
