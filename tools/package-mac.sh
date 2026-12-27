#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
. tools/dotnet-env.sh
case "$(uname -m)" in
 arm64) arch=arm64; rid=osx-arm64 ;;
 x86_64) arch=x86_64; rid=osx-x64
   if [[ $(sysctl -n hw.optional.arm64 2>/dev/null || true) == 1 ]]; then arch=arm64; rid=osx-arm64; fi ;;
 *) exit 1 ;;
esac
if [[ $# -gt 0 ]]; then
  case "$1" in osx-arm64) rid=$1; arch=arm64 ;; osx-x64) rid=$1; arch=x86_64 ;; *) exit 2 ;; esac
fi
mkdir -p ../LimitLoom-build
root=$(mktemp -d "$PWD/../LimitLoom-build/$rid.XXXXXX")
app="$root/LimitLoom.app"
bin="$app/Contents/MacOS"
dotnet publish Desktop -p:PrivatePreview=false -p:RestoreLockedMode=true -p:DebugType=None -c Release -r "$rid" --self-contained true --artifacts-path "$root/artifacts" -o "$bin"
python3 tools/release.py inventory "$bin" "$rid"
mkdir -p "$app/Contents/Resources"
cp Desktop/Assets/LimitLoom.icns "$app/Contents/Resources/LimitLoom.icns"
python3 - "$app" <<'PY'
import sys, plistlib, xml.etree.ElementTree as ET
from pathlib import Path
v=ET.parse('Desktop/LimitLoom.csproj').findtext('.//Version')
with (Path(sys.argv[1])/'Contents/Info.plist').open('wb') as f:
    plistlib.dump(dict(CFBundleDisplayName='LimitLoom',CFBundleName='LimitLoom',
        CFBundleIconFile='LimitLoom.icns',CFBundleIdentifier='local.limitloom.desktop',CFBundleExecutable='LimitLoom',
        CFBundleInfoDictionaryVersion='6.0',CFBundlePackageType='APPL',
        CFBundleShortVersionString=v,CFBundleVersion=v,NSHighResolutionCapable=True),f)
PY
plutil -lint "$app/Contents/Info.plist"
test -x "$bin/LimitLoom"
test -f "$bin/claude_status.py"
for file in "$bin/LimitLoom" "$bin/createdump" "$bin"/*.dylib; do
    lipo "$file" -verify_arch "$arch"
    [[ "$file" == "$bin/LimitLoom" ]] && continue
    codesign --verify "$file" 2>/dev/null || codesign --force --sign - "$file"
done
codesign --deep --force --sign - "$app"
codesign --verify --deep --strict --verbose=2 "$app"
spctl --assess --type execute -v "$app" || echo 'Gatekeeper assessment failed. Local preview only.'
echo "$app"
