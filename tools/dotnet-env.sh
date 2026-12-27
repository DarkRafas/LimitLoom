# Source from the repository root on Macs using a private SDK.
if [ -x "$PWD/../LimitLoom-build/net10/dotnet" ]; then
    DOTNET_ROOT="$(cd ../LimitLoom-build/net10 && pwd)"
    export DOTNET_ROOT
    export PATH="$DOTNET_ROOT:$PATH"
fi
