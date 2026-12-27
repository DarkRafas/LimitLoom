"""Prepare the pinned official Windows client for the standard NSIS build."""
import base64
import hashlib
from pathlib import Path
import shutil
import tarfile
import urllib.request

root = Path(__file__).resolve().parents[2] / "LimitLoom-build/account"
root.mkdir(parents=True,exist_ok=True)

def fetch(name, url, algorithm, expected):
    target = root / name
    if not target.is_file():
        with urllib.request.urlopen(url,timeout=120) as response, target.with_suffix(".part").open("wb") as out:
            shutil.copyfileobj(response,out)
        target.with_suffix(".part").replace(target)
    digest = hashlib.new(algorithm)
    with target.open("rb") as stream:
        for block in iter(lambda: stream.read(1048576),b""):
            digest.update(block)
    if digest.hexdigest()!=expected:
        raise ValueError("Unexpected checksum for "+name)
    return target

archive = fetch("cli.tgz","https://registry.npmjs.org/@openai/codex/-/codex-0.180.0-win32-x64.tgz",
    "sha512",base64.b64decode("d2lvL89PG2IqUOoF66EeGOUP9swhXcXDrjcEUqf0oEwa6jUWbGGpi6pnZWugr4UsqsHNcPgMlA5JnHINRH6g0Q==").hex())
entry="package/vendor/x86_64-pc-windows-msvc/bin/codex.exe"
exe=root/entry
if not exe.is_file():
    exe.parent.mkdir(parents=True,exist_ok=True)
    with tarfile.open(archive) as tar, tar.extractfile(entry) as source, exe.open("xb") as out:
        shutil.copyfileobj(source,out)
for name,digest in {
    "LICENSE":"d17f227e4df5da1600391338865ce0f3055211760a36688f816941d58232d8dc",
    "NOTICE":"9d71575ecfd9a843fc1677b0efb08053c6ba9fd686a0de1a6f5382fd3c220915"
}.items():
    fetch(name+"-codex.txt","https://raw.githubusercontent.com/openai/codex/rust-v0.180.0/"+name,"sha256",digest)
