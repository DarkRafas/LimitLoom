"""Build unsigned candidates, inventory resolved dependencies and hash artifacts."""
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tarfile
import tempfile
import xml.etree.ElementTree as ET

REPO = Path(__file__).resolve().parents[1]
VERSION = ET.parse(REPO / "Desktop/LimitLoom.csproj").findtext(".//Version")
TARGETS = ("win-x64", "osx-arm64", "osx-x64", "linux-x64")


def digest(path):
    result = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1048576), b""):
            result.update(chunk)
    return result.hexdigest()


def inventory(folder, rid):
    deps = json.loads((folder / "LimitLoom.deps.json").read_text(encoding="utf-8-sig"))
    if rid not in TARGETS or not deps["runtimeTarget"]["name"].endswith("/"+rid):
        raise ValueError("Wrong runtime")
    if "LimitLoom/"+VERSION not in deps["libraries"]:
        raise ValueError("Wrong version")
    for item in ("PRIVACY.txt", "LICENSE.txt", "SUPPORT.txt", "THIRD_PARTY_NOTICES.txt",
                 "claude_status.py", "LimitLoom.dll", "Usage.dll"):
        if not (folder/item).is_file():
            raise ValueError("Missing "+item)
    cache = Path(os.environ.get("NUGET_PACKAGES", Path.home()/".nuget/packages"))
    components, notices = [], {}
    # Some MIT packages only ship a license expression and a copyright field.
    mit = (REPO/"LICENSE").read_text(encoding="utf-8").split("Permission is hereby",1)[1]
    ofl = (REPO/"docs/licenses/Inter-OFL.txt").read_text(encoding="utf-8")
    if "SIL OPEN FONT LICENSE" not in ofl:
        raise ValueError("Inter license missing")
    notices[ofl] = ["Inter 3.19"]
    components.append(dict(type="library", name="Inter", version="3.19",
                           licenses=[{"license":{"id":"OFL-1.1"}}]))
    if "Usage/"+VERSION not in deps["libraries"]:
        raise ValueError("Shared library version mismatch")
    for key, data in sorted(deps["libraries"].items()):
        name, version = key.rsplit("/", 1)
        if name == "LimitLoom":
            continue
        item = dict(type="library", name=name, version=version)
        if data["type"] != "project":
            name = name.removeprefix("runtimepack.")
            package = cache/name.lower()/version.lower()
            spec = ET.parse(next(package.glob("*.nuspec")))
            license_tag = spec.find(".//{*}license")
            if license_tag is None or not license_tag.text:
                raise ValueError("Missing license for "+name)
            if license_tag.get("type") == "expression":
                if license_tag.text != "MIT":
                    raise ValueError("Review license for "+name)
                item["licenses"] = [{"license":{"id":"MIT"}}]
                holder = spec.findtext(".//{*}copyright") or spec.findtext(".//{*}authors")
                if not holder:
                    raise ValueError("No MIT attribution for "+name)
                notices.setdefault(holder+"\n\nPermission is hereby"+mit, []).append(name)
            elif license_tag.get("type") != "file" or not (package/license_tag.text).is_file():
                raise ValueError("Missing license file for "+name)
            else:
                item["licenses"] = [{"license":{"name":name+" license in Dependency-Licenses.txt"}}]
            item["purl"] = "pkg:nuget/"+name+"@"+version
            for f in sorted(package.iterdir()):
                if f.is_file() and ("license" in f.name.lower() or "notice" in f.name.lower()):
                    notices.setdefault(f.read_text(encoding="utf-8-sig"), []).append(name)
        else:
            item["licenses"] = [{"license":{"id":"MIT"}}]
        components.append(item)
    if rid == "win-x64":
        components.append(dict(type="application", name="@openai/codex", version="0.180.0-win32-x64",
            licenses=[{"license":{"id":"Apache-2.0"}}],
            hashes=[{"alg":"SHA-256","content":digest(folder/"codex.exe")}]))
    (folder/"Dependency-Licenses.txt").write_text("\n".join(
        ", ".join(names)+"\n"+body for body,names in notices.items()), encoding="utf-8")
    sbom = {"bomFormat":"CycloneDX","specVersion":"1.5","version":1,
            "metadata":{"component":{"type":"application","name":"LimitLoom","version":VERSION,"licenses":[{"license":{"id":"MIT"}}]}},
            "components":components}
    (folder/"SBOM.cdx.json").write_text(json.dumps(sbom,indent=2)+"\n",encoding="utf-8")


def build(rid, dest):
    if rid not in TARGETS:
        raise ValueError("Unsupported runtime")
    dest.mkdir(parents=True, exist_ok=False)
    base = "LimitLoom-"+VERSION+"-"+rid
    if rid == "win-x64":
        script = [sys.executable, "tools/package-windows.py"]
        output = subprocess.check_output(script,cwd=REPO,text=True)
        exe = Path(output.strip().splitlines()[-1])
        folder = exe.parent/"app"
        shutil.copyfile(exe,dest/exe.name)
    elif rid.startswith("osx-"):
        app = Path(subprocess.check_output(["bash","tools/package-mac.sh",rid],
                   cwd=REPO,text=True).strip().splitlines()[-1])
        folder = app/"Contents/MacOS"
        subprocess.run(["ditto","-c","-k","--keepParent",app,dest/(base+".zip")],check=True)
    else:
        work = Path(tempfile.mkdtemp())
        folder = work/"LimitLoom"
        subprocess.run(["dotnet","publish","Desktop","-r",rid,"-c","Release","--self-contained",
            "true","-p:PrivatePreview=false","-p:RestoreLockedMode=true","-p:DebugType=None",
            "--artifacts-path",work/"obj","-o",folder],cwd=REPO,check=True)
        inventory(folder,rid)
        with tarfile.open(dest/(base+".tar.gz"),"w:gz") as archive:
            archive.add(folder,arcname="LimitLoom")
    shutil.copyfile(folder/"SBOM.cdx.json",dest/(base+".cdx.json"))
    lines = [digest(f)+"  "+f.name+"\n" for f in sorted(dest.iterdir())]
    (dest/"SHA256SUMS").write_text("".join(lines),encoding="ascii")


if __name__ == "__main__":
    if sys.argv[1] == "inventory":
        inventory(Path(sys.argv[2]),sys.argv[3])
    else:
        build(sys.argv[1], Path(sys.argv[2]).resolve())
