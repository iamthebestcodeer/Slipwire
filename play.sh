#!/bin/bash
set -eu
cd "$(dirname "$0")"
export DOTNET_PROCESSOR_COUNT=3
export MESA_SHADER_CACHE_DISABLE=true
if [[ -e /dev/dri/by-path/pci-0000:00:02.0-render && ${DISPLAY:-} == :0 ]]; then
    export DRI_PRIME=pci-0000_00_02_0
fi
game=./bin/Release/net11.0/linux-x64/publish/Slipwire
if [[ -x ./Slipwire ]]; then game=./Slipwire; fi

# Mesa's shader compiler worker can reset its mask while OpenGL starts.
# Reapply the limit to this game and its workers once initialization settles.
pid=$$
(
    sleep 1
    if [[ /proc/$pid/exe -ef "$game" ]]; then
        taskset -apc 0-2 "$pid" >/dev/null
    fi
) &
exec taskset -c 0-2 "$game" "$@"
