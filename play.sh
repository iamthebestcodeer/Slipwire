#!/bin/bash
set -eu
cd "$(dirname "$0")"
if [[ -e /dev/dri/by-path/pci-0000:00:02.0-render && ${DISPLAY:-} == :0 ]]; then
    export DRI_PRIME=pci-0000_00_02_0
fi
game=./bin/Release/net11.0/linux-x64/publish/Slipwire
if [[ -x ./Slipwire ]]; then game=./Slipwire; fi

exec "$game" "$@"
