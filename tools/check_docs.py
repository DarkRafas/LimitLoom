"""Check repository links and skip platform jobs only for known documentation."""
import json
import os
from pathlib import Path
import re
import subprocess
from urllib.parse import unquote, urlsplit

# PRIVACY.md, SUPPORT.md and THIRD_PARTY_NOTICES.md ship with the app.
DOCS = {
    "README.md", "Desktop/README.md", "BUILD.md", "CHANGELOG.md",
    "CODE_SIGNING.md", "CONTRIBUTING.md", "SECURITY.md",
    ".github/ISSUE_TEMPLATE/bug.md", ".github/pull_request_template.md",
}


def docs_only(event, data):
    if event == "pull_request":
        pr = data["pull_request"]
        revision = pr["base"]["sha"] + "..." + pr["head"]["sha"]
    elif event == "push" and data.get("ref", "").startswith("refs/heads/"):
        revision = data["before"] + ".." + data["after"]
    else:
        return False
    diff = subprocess.run(["git", "diff", "--no-renames", "--name-only", "-z",
                           revision, "--"], stdout=subprocess.PIPE)
    paths = set(os.fsdecode(diff.stdout).split("\0")) - {""}
    return diff.returncode == 0 and bool(paths) and paths <= DOCS


def check_links():
    tracked = set(os.fsdecode(subprocess.check_output(["git", "ls-files", "-z"])).split("\0"))
    root = Path.cwd()
    for name in sorted(tracked):
        if not name.endswith(".md"):
            continue
        source = Path(name)
        body = source.read_text(encoding="utf-8")
        for link in re.findall(r'\]\(([^)]+)\)|(?:src|href)="([^"]+)"', body):
            url = urlsplit(link[0] or link[1])
            if url.scheme or url.netloc:
                continue
            target = (source.parent / unquote(url.path)) if url.path else source
            path = target.resolve().relative_to(root).as_posix()
            if path not in tracked or not target.is_file():
                raise ValueError(f"{source}: missing {path}")
            if url.fragment and path.endswith(".md"):
                headings = re.findall(r"^#+ (.+)$", target.read_text(encoding="utf-8"), re.M)
                anchors = {re.sub(r"[^\w -]", "", h.lower()).replace(" ", "-") for h in headings}
                if unquote(url.fragment) not in anchors:
                    raise ValueError(f"{source}: missing {path}#{url.fragment}")


if __name__ == "__main__":
    check_links()
    if "GITHUB_OUTPUT" in os.environ:
        payload = json.loads(Path(os.environ["GITHUB_EVENT_PATH"]).read_text())
        skip = docs_only(os.environ["GITHUB_EVENT_NAME"], payload)
        with open(os.environ["GITHUB_OUTPUT"], "a", encoding="utf-8") as out:
            print(f"docs_only={str(skip).lower()}", file=out)
        print("Documentation only" if skip else "Full platform checks")
