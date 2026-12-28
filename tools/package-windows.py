"""Build a standard per-user installer with .NET 10, Python 3.9+ and NSIS 3."""
from pathlib import Path
import json
import os
import subprocess
import tempfile
import xml.etree.ElementTree as ET

repo = Path(__file__).resolve().parents[1]
project = repo / "Desktop/LimitLoom.csproj"
version = ET.parse(project).findtext(".//Version")
build = repo.parent / "LimitLoom-build"
build.mkdir(exist_ok=True)
work = Path(tempfile.mkdtemp(prefix="setup-", dir=build))
app = work / "app"
output = work / f"LimitLoom-{version}-Windows-x64-Setup.exe"
subprocess.run(["dotnet", "publish", project, "-p:RestoreLockedMode=true", "-p:PrivatePreview=false", "-c", "Release", "-r", "win-x64",
                "--self-contained", "true", "--artifacts-path", work / "artifacts",
                "-o", app, "-p:DebugType=None"], check=True)
deps = json.loads((app / "LimitLoom.deps.json").read_text(encoding="utf-8-sig"))
if not deps["runtimeTarget"]["name"].endswith("/win-x64") or "LimitLoom/"+version not in deps["libraries"]:
    raise ValueError("Unexpected version or target")
# Stage only the verified official CLI host for app-server and browser login.
import hashlib
import shutil
account = build / "account"
cli = account / "package/vendor/x86_64-pc-windows-msvc/bin/codex.exe"
with cli.open("rb") as stream:
    digest = hashlib.sha256()
    for chunk in iter(lambda: stream.read(1024*1024), b""):
        digest.update(chunk)
if digest.hexdigest() != "1ced3037c27ab68bd7e53e7ef5801293fea743ec7474b6318d2788c8d0bbf9a2":
    raise ValueError("Expected official @openai/codex 0.180.0-win32-x64")
for filename, expected in {
    "LICENSE-codex.txt":"d17f227e4df5da1600391338865ce0f3055211760a36688f816941d58232d8dc",
    "NOTICE-codex.txt":"9d71575ecfd9a843fc1677b0efb08053c6ba9fd686a0de1a6f5382fd3c220915"
}.items():
    if hashlib.sha256((account/filename).read_bytes()).hexdigest() != expected:
        raise ValueError("Codex legal file mismatch")
for source in (cli,account/"LICENSE-codex.txt",account/"NOTICE-codex.txt"):
    shutil.copyfile(source,app/source.name)
from release import inventory
inventory(app, "win-x64")
files = sorted(app.iterdir())
if any(not f.is_file() or f.is_symlink() or '$' in f.name or '"' in f.name for f in files):
    raise ValueError("Expected flat self-contained publish output")
# Use native absolute paths for each file. NSIS on Windows rejects mixed-separator globs.
payload = work / "payload.nsh"
payload.write_text(''.join(f'File "{f}"\n' for f in files), encoding="utf-8-sig")
deletes = work / "delete.nsh"
deletes.write_text(''.join(f'Delete "$INSTDIR\\{f.name}"\n' for f in files))
flag = "/" if os.name == "nt" else "-"
options = ["V2", f"DVERSION={version}", f"DOUTPUT={output}", f"DPAYLOAD_LIST={payload}", f"DDELETE_LIST={deletes}"]
subprocess.run(["makensis", *(flag+option for option in options), repo/"tools/windows.nsi"], check=True)
print(output)
