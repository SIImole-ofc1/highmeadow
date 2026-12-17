#!/bin/bash
# Publishes a new version of Highmeadow on GitHub, where the game's "Check for updates" button finds it.
#
# Every commit gets its own version number (1.0.<number of commits>), so:
#   1. commit your changes        git add -A && git commit -m "What changed"
#   2. run this script            scripts/release.sh
set -euo pipefail
cd "$(dirname "$0")/.."

if [ -n "$(git status --porcelain)" ]; then
    echo "There are changes that aren't committed yet. Commit them first, for example:"
    echo "  git add -A && git commit -m \"What changed\""
    exit 1
fi

# 1.0.0 .. 1.0.99, then 1.1.0 .. 1.1.99, then 1.2.0 and so on.
N=$(git rev-list --count HEAD)
VERSION="1.$((N / 100)).$((N % 100))"
TAG="v$VERSION"

if gh release view "$TAG" >/dev/null 2>&1; then
    echo "Version $VERSION is already published. Commit a change to make a new version."
    exit 0
fi

echo "==> Running the tests"
dotnet test --project tests/Highmeadow.Core.Tests

scripts/build-mac.sh "$VERSION"
scripts/build-windows.sh "$VERSION"

echo "==> Uploading the code"
git push -q origin HEAD

# The release notes list the commits since the last published version.
git fetch -q --tags origin
PREVIOUS="$(gh release list --limit 1 --json tagName --jq '.[0].tagName // empty')"
if [ -n "$PREVIOUS" ] && git rev-parse -q --verify "refs/tags/$PREVIOUS" >/dev/null; then
    NOTES="$(git log --no-merges --format='- %s' "$PREVIOUS..HEAD")"
else
    NOTES="$(git log --no-merges --format='- %s' -n 20)"
fi

echo "==> Publishing version $VERSION"
gh release create "$TAG" \
    --target "$(git rev-parse HEAD)" \
    --title "Highmeadow $VERSION" \
    --notes "$NOTES" \
    "build/Highmeadow-$VERSION.dmg" \
    "build/Highmeadow-mac-arm64.zip" \
    "build/Highmeadow-Windows-Setup.exe"
git fetch -q --tags origin

echo
echo "Highmeadow $VERSION is published. In the game, open Settings and choose Check for updates."
