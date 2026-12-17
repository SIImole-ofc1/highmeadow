#!/bin/bash
# Builds the Windows version of Highmeadow on this Mac, into build/:
#   Highmeadow-Windows-Setup.exe   the installer, for 64-bit Windows 10 and 11. The in-game updater
#                                  downloads the same file and runs it quietly.
#
# Usage: scripts/build-windows.sh [version]     (the version defaults to 1.0.<number of commits>)
# Needs NSIS for the installer (brew install makensis); it's installed if it's missing.
set -euo pipefail
cd "$(dirname "$0")/.."

N=$(git rev-list --count HEAD)
VERSION="${1:-1.$((N / 100)).$((N % 100))}"
OUT="build"
PUB="$OUT/publish-win"
ART="$OUT/installer"

command -v makensis >/dev/null || brew install makensis

echo "==> Painting the installer pictures and icon"
# They're painted by the game itself, so this Mac's copy of it does the painting.
if [ -x "$OUT/publish/Highmeadow" ]; then
    "$OUT/publish/Highmeadow" --installer-art "$ART" >/dev/null
else
    dotnet run --project src/Highmeadow -c Release -nologo -v quiet -- --installer-art "$ART" >/dev/null
fi

echo "==> Building Highmeadow $VERSION for Windows (x64)"
rm -rf "$PUB"
dotnet publish src/Highmeadow -c Release -r win-x64 --self-contained -p:PublishReadyToRun=true \
    -p:Version="$VERSION" -p:ApplicationIcon="$PWD/$ART/Highmeadow.ico" -o "$PUB" -nologo -v quiet
rm -f "$PUB"/*.pdb

echo "==> Making the installer"
rm -f "$OUT/Highmeadow-Windows-Setup.exe"
makensis -V2 -DVERSION="$VERSION" -DSRC="$PWD/$PUB" -DART="$PWD/$ART" \
    -DOUTFILE="$PWD/$OUT/Highmeadow-Windows-Setup.exe" packaging/windows/highmeadow.nsi

echo
echo "Built Highmeadow $VERSION for Windows:"
ls -lh "$OUT/Highmeadow-Windows-Setup.exe" | awk '{print "  " $NF "  (" $5 ")"}'
