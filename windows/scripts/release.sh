#!/usr/bin/env bash
# Signs the Windows installers for updates and writes windows/appcast.xml, on this Mac, with the EdDSA key that stays
# in the Keychain. The installers come from the draft GitHub release v<version>, which the release workflow builds
# when the tag is pushed (.github/workflows/release.yml at the root); with --local, from artifacts/installer
# (scripts/build-vm.sh). Build the Mac part with macos/scripts/package.sh, then publish both with scripts/publish.sh
# at the root of the repository.
#
#   scripts/release.sh            installers from the draft release
#   scripts/release.sh --local    installers built in the VM
set -euo pipefail
cd "$(dirname "$0")/.."
source scripts/lib.sh

DISPLAY_NAME=$(cfg displayName)
EXE=$(cfg executableName)
VERSION=$(cfg version)
REPOSITORY=$(cfg repository)
TAG="v$VERSION"

mkdir -p artifacts/installer
if [[ "${1:-}" != "--local" ]]; then
  DRAFT=$(gh release view "$TAG" --repo "$REPOSITORY" --json isDraft --jq .isDraft 2>/dev/null) \
    || { echo "No release $TAG yet: push the tag $TAG and wait for the release workflow." >&2; exit 1; }
  [[ $DRAFT == true ]] || { echo "Release $TAG is already published." >&2; exit 1; }
  rm -f artifacts/installer/"$EXE-$VERSION"-setup-*.exe
  echo "Downloading the installers of $TAG…"
  gh release download "$TAG" --repo "$REPOSITORY" --pattern "$EXE-$VERSION-setup-*.exe" --dir artifacts/installer
fi
for ARCH in x64 arm64; do
  FILE="artifacts/installer/$EXE-$VERSION-setup-$ARCH.exe"
  [[ -f "$FILE" ]] || { echo "Missing $FILE." >&2; exit 1; }
  echo "Installer: $FILE ($(du -h "$FILE" | cut -f1))"
done

# Appcast for the app's updater (NetSparkle; WinSparkle in 1.6.2 and older): each installer is signed with the
# EdDSA key in the Keychain, and so is the appcast itself (appcast.xml.signature).
SPARKLE=$(sparkle_dir)
ACCOUNT=$(cfg update.keyAccount)
NOTES=$(platform_notes "$VERSION" Windows)
[[ -n "$NOTES" ]] || { echo "CHANGELOG.md has no '### Windows' in the section '## [$VERSION]'." >&2; exit 1; }
# The description holds only this version's notes, as simple HTML: the app reads the headings, items and bold text
# from it, and older versions (WinSparkle) show it as a web page in the Windows font.
NOTES_HTML=$(notes_html <<<"$NOTES")
ENCLOSURES=""
for ARCH in x64 arm64; do
  FILE="artifacts/installer/$EXE-$VERSION-setup-$ARCH.exe"
  SIGNATURE=$("$SPARKLE/bin/sign_update" --account "$ACCOUNT" "$FILE")
  ENCLOSURES+="      <enclosure url=\"$(expand "$(cfg update.downloadUrl)" "$VERSION" "$ARCH")\" sparkle:os=\"windows-$ARCH\" type=\"application/octet-stream\" sparkle:installerArguments=\"/SILENT /SP- /NOICONS\" $SIGNATURE/>
"
done
cat > appcast.xml <<XML
<?xml version="1.0" encoding="utf-8"?>
<rss version="2.0" xmlns:sparkle="http://www.andymatuschak.org/xml-namespaces/sparkle">
  <channel>
    <title>$DISPLAY_NAME</title>
    <item>
      <title>$DISPLAY_NAME $VERSION</title>
      <pubDate>$(LC_ALL=C date -u "+%a, %d %b %Y %H:%M:%S +0000")</pubDate>
      <sparkle:version>$VERSION</sparkle:version>
      <sparkle:shortVersionString>$VERSION</sparkle:shortVersionString>
      <sparkle:minimumSystemVersion>$(cfg minimumWindows)</sparkle:minimumSystemVersion>
      <description><![CDATA[$NOTES_HTML
]]></description>
$ENCLOSURES    </item>
  </channel>
</rss>
XML
sign_appcast
echo "Appcast: windows/appcast.xml, signed in appcast.xml.signature. Check it without changing it (a change breaks"
echo "the signature: run this script again instead), then publish with scripts/publish.sh at the root of the repository."
