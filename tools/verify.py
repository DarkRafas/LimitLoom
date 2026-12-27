"""Validate the expected candidate files, provenance metadata and checksums."""
from pathlib import Path
import json
import sys
from release import VERSION, TARGETS, digest

folder, rid = Path(sys.argv[1]), sys.argv[2]
if rid not in TARGETS:
    raise ValueError("Unknown platform")
base = "LimitLoom-"+VERSION+"-"
sbom = base+rid+".cdx.json"
package = base+("Windows-x64-Setup.exe" if rid=="win-x64" else rid+(".zip" if rid.startswith("osx") else ".tar.gz"))
expected = {package,sbom}
if {p.name for p in folder.iterdir()} != expected | {"SHA256SUMS"}:
    raise ValueError("Unexpected output files")
actual = (folder/"SHA256SUMS").read_text(encoding="ascii").splitlines()
if sorted(actual)!=sorted(digest(folder/f)+"  "+f for f in expected):
    raise ValueError("Checksum mismatch")
data = json.loads((folder/sbom).read_text(encoding="utf-8"))
if data["metadata"]["component"]["version"] != VERSION:
    raise ValueError("Wrong product version")
names = {c["name"] for c in data["components"]}
if "Avalonia" not in names or ("@openai/codex" in names) != (rid=="win-x64"):
    raise ValueError("Unexpected components")
if not any(n.lower().endswith("runtime."+rid) for n in names):
    raise ValueError("Missing runtime")
print(package, "verified", len(names), "components")
