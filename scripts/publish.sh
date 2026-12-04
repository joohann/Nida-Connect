#!/usr/bin/env bash
# Publishes release v<version> of both apps, once the Mac has signed them:
#   1. the tag v<version> is pushed, and GitHub builds the Windows installers into a draft release;
#   2. windows/scripts/release.sh signs them and writes and signs windows/appcast.xml;
#   3. macos/scripts/package.sh builds the dmg, writes macos/appcast.xml and uploads the dmg to the draft;
#   4. this script checks that the draft holds exactly the signed dmg and both installers, publishes it with the
#      notes from CHANGELOG.md, checks every download in both appcasts and only then commits and pushes the appcasts,
#      so neither app learns about the update before its files can be downloaded.
#
#   scripts/publish.sh
#
# Stops before changing anything when a file or an appcast for this version is missing, the draft's files differ
# from the signed ones, the working tree has other changes, main is not in step with GitHub, or the release is
# already published.
set -euo pipefail
cd "$(dirname "$0")/.."
source scripts/lib.sh

DISPLAY_NAME=$(shared_cfg displayName)
VERSION=$(shared_cfg version)
REPOSITORY=$(shared_cfg repository)
TAG="v$VERSION"
MAC_EXE=$(plutil -extract executableName raw -o - macos/config.json)
WIN_EXE=$(plutil -extract executableName raw -o - windows/config.json)
FILES=("macos/build/$MAC_EXE-$VERSION.dmg"
       "windows/artifacts/installer/$WIN_EXE-$VERSION-setup-x64.exe"
       "windows/artifacts/installer/$WIN_EXE-$VERSION-setup-arm64.exe")
APPCASTS=(macos/appcast.xml windows/appcast.xml)

for FILE in "${FILES[@]}"; do
  [[ -f "$FILE" ]] || { echo "Missing $FILE: run windows/scripts/release.sh and macos/scripts/package.sh first." >&2; exit 1; }
done
for APPCAST in "${APPCASTS[@]}"; do
  grep -q "<sparkle:version>$VERSION</sparkle:version>" "$APPCAST" 2>/dev/null \
    || { echo "$APPCAST is not for $VERSION." >&2; exit 1; }
done
# The Windows app trusts the feed only with its signature, which must match the appcast byte for byte.
[[ -f windows/appcast.xml.signature ]] && (cd windows && source scripts/lib.sh && verify_appcast) \
  || { echo "windows/appcast.xml.signature is missing or does not match: run windows/scripts/release.sh again." >&2; exit 1; }
[[ $(git branch --show-current) == main ]] || { echo "Publish from main." >&2; exit 1; }
[[ -z $(git status --porcelain | grep -v -e ' macos/appcast.xml$' -e ' windows/appcast.xml$' -e ' windows/appcast.xml.signature$' || true) ]] \
  || { echo "Commit or set aside other changes first." >&2; exit 1; }
git fetch -q origin main
[[ $(git rev-parse HEAD) == $(git rev-parse origin/main) ]] || { echo "main differs from origin/main: push or pull first." >&2; exit 1; }
DRAFT=$(gh release view "$TAG" --repo "$REPOSITORY" --json isDraft --jq .isDraft 2>/dev/null || echo none)
[[ $DRAFT == true ]] || { echo "Release $TAG is not a draft ($DRAFT): push the tag, or it is already published." >&2; exit 1; }

NOTES=$(mktemp)
CHECK=$(mktemp -d)
trap 'rm -rf "$NOTES" "$CHECK"' EXIT
changelog_section "$VERSION" > "$NOTES"
[[ -s "$NOTES" ]] || { echo "CHANGELOG.md has no section '## [$VERSION]'." >&2; exit 1; }

# The appcasts' signatures are for the local files: the draft must hold exactly those.
gh release download "$TAG" --repo "$REPOSITORY" --dir "$CHECK"
for FILE in "${FILES[@]}"; do
  cmp -s "$FILE" "$CHECK/$(basename "$FILE")" \
    || { echo "$(basename "$FILE") in the draft is missing or differs from the signed one." >&2; exit 1; }
done

echo "Publishing release $TAG…"
gh release edit "$TAG" --repo "$REPOSITORY" --draft=false --title "$DISPLAY_NAME $VERSION" --notes-file "$NOTES"

for URL in $(grep -ho '<enclosure url="[^"]*"' "${APPCASTS[@]}" | sed 's/.*url="//; s/"$//'); do
  STATUS=$(curl -sSIL -o /dev/null -w '%{http_code}' "$URL")
  [[ $STATUS == 200 ]] || { echo "Download not reachable ($STATUS): $URL. Appcasts not pushed." >&2; exit 1; }
  echo "Reachable: $URL"
done

git add "${APPCASTS[@]}" windows/appcast.xml.signature
git commit -q -m "Publish the appcasts for $VERSION"
git push -q origin main
echo "Published $DISPLAY_NAME $VERSION: https://github.com/$REPOSITORY/releases/tag/$TAG"
