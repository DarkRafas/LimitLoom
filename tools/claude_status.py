"""Claude Code statusLine adapter. Store only the weekly quota reading."""
import json
import math
import os
from pathlib import Path
import sys
import tempfile
from datetime import datetime, timezone

def main():
    report = json.load(sys.stdin)["rate_limits"]["seven_day"]
    used, reset = report["used_percentage"], report["resets_at"]
    if type(used) not in (int, float) or not math.isfinite(used) or not 0 <= used <= 100:
        return
    now = datetime.now(timezone.utc)
    if type(reset) is not int or not now.timestamp() < reset <= 253402300799:
        return
    folder = Path.home() / ".limitloom"
    folder.mkdir(mode=0o700, exist_ok=True)
    with tempfile.NamedTemporaryFile(dir=folder, delete=False, mode="w") as f:
        json.dump(dict(used_percentage=used, resets_at=reset, timestamp=now.isoformat()), f)
    try:
        os.replace(f.name, folder / "claude.json")
    finally:
        Path(f.name).unlink(missing_ok=True)
    print(f"Claude weekly: {used:g}% used")

if __name__ == "__main__":
    try:
        main()
    except (KeyError, TypeError, ValueError, OverflowError, OSError):
        pass
