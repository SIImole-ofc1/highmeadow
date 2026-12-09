#!/bin/bash
# Builds the Mac version of Highmeadow into build/:
#   Highmeadow.app                the game
#   Highmeadow-VERSION.dmg        the installer: open it and drag the game into Applications
#   Highmeadow-mac-arm64.zip      what the in-game updater downloads
#
# Usage: scripts/build-mac.sh [version]     (the version defaults to 1.0.<number of commits>)
set -euo pipefail
cd "$(dirname "$0")/.."

VERSION="${1:-1.0.$(git rev-list --count HEAD)}"
ARCH="arm64"
OUT="build"
APP="$OUT/Highmeadow.app"

rm -rf "$OUT/publish" "$APP" "$OUT/dmg" "$OUT/Highmeadow.iconset"
mkdir -p "$OUT"

echo "==> Building Highmeadow $VERSION for Mac ($ARCH)"
dotnet publish src/Highmeadow -c Release -r "osx-$ARCH" --self-contained -p:PublishReadyToRun=true \
    -p:Version="$VERSION" -o "$OUT/publish" -nologo -v quiet

echo "==> Painting the app icon"
"$OUT/publish/Highmeadow" --icon "$OUT/icon.png" >/dev/null
ICONSET="$OUT/Highmeadow.iconset"
mkdir -p "$ICONSET"
for size in 16 32 128 256 512; do
    sips -z "$size" "$size" "$OUT/icon.png" --out "$ICONSET/icon_${size}x${size}.png" >/dev/null
    sips -z $((size * 2)) $((size * 2)) "$OUT/icon.png" --out "$ICONSET/icon_${size}x${size}@2x.png" >/dev/null
done
iconutil -c icns "$ICONSET" -o "$OUT/Highmeadow.icns"

echo "==> Putting the app together"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
ditto "$OUT/publish" "$APP/Contents/MacOS"
rm -f "$APP/Contents/MacOS/"*.pdb
cp "$OUT/Highmeadow.icns" "$APP/Contents/Resources/Highmeadow.icns"
sed "s/__VERSION__/$VERSION/g" packaging/Info.plist > "$APP/Contents/Info.plist"
# Apple computers only run signed code. This is a local signature, not one from an Apple developer account.
codesign --force --deep --sign - "$APP"
codesign --verify --deep --strict "$APP"

echo "==> Making the installer"
mkdir -p "$OUT/dmg"
ditto "$APP" "$OUT/dmg/Highmeadow.app"
ln -s /Applications "$OUT/dmg/Applications"
rm -f "$OUT"/Highmeadow-*.dmg
hdiutil create -quiet -volname "Highmeadow" -srcfolder "$OUT/dmg" -ov -format UDZO "$OUT/Highmeadow-$VERSION.dmg"
rm -rf "$OUT/dmg"

echo "==> Packing the update download"
rm -f "$OUT/Highmeadow-mac-$ARCH.zip"
ditto -c -k --keepParent "$APP" "$OUT/Highmeadow-mac-$ARCH.zip"

echo
echo "Built Highmeadow $VERSION:"
ls -lh "$OUT/Highmeadow-$VERSION.dmg" "$OUT/Highmeadow-mac-$ARCH.zip" | awk '{print "  " $NF "  (" $5 ")"}'
