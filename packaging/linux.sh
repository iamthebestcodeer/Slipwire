#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
export DOTNET_PROCESSOR_COUNT=3
version=1.0.0
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
mkdir -p dist
dotnet publish Slipwire.csproj -c Release -r linux-x64 -m:3 -o "$work/native"
root="$work/deb"
game="$root/usr/lib/slipwire"
mkdir -p "$game" "$root"/{DEBIAN,usr/bin,usr/share/applications,usr/share/icons/hicolor/256x256/apps}
install -m755 "$work/native"/{Slipwire,libraylib.so} play.sh "$game/"
cp -R "$work/native/assets" "$game/"
install -m644 assets/slipwire.png "$root/usr/share/icons/hicolor/256x256/apps/"
cat >"$root/usr/bin/slipwire" <<'LAUNCH'
#!/bin/sh
exec "$(dirname "$0")/../lib/slipwire/play.sh" "$@"
LAUNCH
chmod +x "$root/usr/bin/slipwire"
cat > "$root/usr/share/applications/slipwire.desktop" <<'DESKTOP'
[Desktop Entry]
Type=Application
Name=Slipwire
Comment=Collect the coins and survive 30 precision courses
Exec=slipwire
Icon=slipwire
Categories=Game;ArcadeGame;
Terminal=false
DESKTOP
cat > "$root/DEBIAN/control" <<CONTROL
Package: slipwire
Version: $version
Architecture: amd64
Section: games
Priority: optional
Maintainer: iamthebestcodeer <195955473+iamthebestcodeer@users.noreply.github.com>
Homepage: https://github.com/iamthebestcodeer/Slipwire
Depends: libc6 (>= 2.38), libx11-6, libgl1, libxrandr2, libxi6, libxcursor1, libxinerama1, util-linux, bash
Recommends: libpulse0
Installed-Size: $(du -sk "$root/usr" | cut -f1)
Description: Precision arcade game with 30 courses and original electronic music
 Dodge moving patrols and rotating obstacles while collecting coins.
CONTROL
dpkg-deb --build --root-owner-group -Zxz -z3 "$root" "dist/slipwire_${version}_amd64.deb"

# A type 2 AppImage consists of the upstream runtime followed by a SquashFS.
app="$work/AppDir"
mkdir "$app"
cp -R "$root/usr" "$app/"
cp "$root/usr/share/applications/slipwire.desktop" "$app/"
cp assets/slipwire.png "$app/"
ln -s slipwire.png "$app/.DirIcon"
cat > "$app/AppRun" <<'LAUNCH'
#!/bin/sh
exec "$(dirname "$0")/usr/bin/slipwire" "$@"
LAUNCH
chmod +x "$app/AppRun"
if [[ -n ${APPIMAGE_RUNTIME:-} ]]; then
    cp "$APPIMAGE_RUNTIME" "$work/runtime"
else
    curl -fsSL https://github.com/AppImage/type2-runtime/releases/download/continuous/runtime-x86_64 -o "$work/runtime"
fi
echo "617aa77314d57c8b8e4fae9c3f0b35af7b30d5529cb69e98f64f92510ed98a46  $work/runtime" | sha256sum -c -
mksquashfs "$app" "$work/fs" -root-owned -noappend -no-progress -processors 3 -comp zstd
image="dist/Slipwire-$version-x86_64.AppImage"
cat "$work/runtime" "$work/fs" > "$image"
chmod +x "$image"
