import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import time

with tempfile.TemporaryDirectory() as folder:
    env = dict(os.environ, HOME=folder, USERPROFILE=folder)
    path = Path(folder) / ".limitloom" / "claude.json"
    def send(value):
        report = {"session_id": "private", "rate_limits": {"seven_day": value}}
        return subprocess.run([sys.executable, str(Path(__file__).with_name("claude_status.py"))],
                              env=env, input=json.dumps(report), text=True, capture_output=True, check=True)
    reset = int(time.time()) + 86400
    assert not send(None).stdout and not path.exists()
    assert "36.5%" in send({"resets_at": reset, "used_percentage": 36.5}).stdout
    saved = json.loads(path.read_text())
    assert set(saved) == {"timestamp", "used_percentage", "resets_at"}
    assert saved["used_percentage"] == 36.5 and saved["resets_at"] == reset
    for invalid in [-1, 101, None, True, "bad"]:
        assert not send({"resets_at": reset, "used_percentage": invalid}).stdout
    assert json.loads(path.read_text()) == saved
    print("Claude status adapter passed")
