#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
. tools/dotnet-env.sh
export LIMITLOOM_TEST_HOME="$(mktemp -d)"
out="$LIMITLOOM_TEST_HOME/build"
dotnet build Desktop -c Release -p:DefineConstants=TEST_MILESTONE --artifacts-path "$out"
app=$(find "$out/bin" -type f -name LimitLoom | head -1)
LIMITLOOM_UI_ONLY=1 "$app" --original
cat "$LIMITLOOM_TEST_HOME"/*.txt
grep -q 'Quit while hidden passed' "$LIMITLOOM_TEST_HOME"/*.txt
