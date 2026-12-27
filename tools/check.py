"""Run portable checks without contacting a usage provider."""
import os
from pathlib import Path
import subprocess
import sys

root = Path(__file__).resolve().parents[1]
os.chdir(root)
os.environ["CI"] = "true"


def run(*args):
    subprocess.run(args, check=True)


for target in ("Core", "Desktop", "tests/AccountChecks", "tests/ReaderChecks"):
    run("dotnet", "build", target, "-c", "Release", "-p:AnalysisLevel=latest-recommended",
        "-p:NuGetAudit=true" if os.getenv("GITHUB_ACTIONS") else "-p:RestoreLockedMode=true",
        "-warnaserror")
    if target.startswith("tests/"):
        run("dotnet", "run", "--project", target, "-c", "Release", "--no-build")
run(sys.executable, "tools/test_adapter.py")
