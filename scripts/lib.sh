#!/usr/bin/env bash
# Helpers shared by the scripts of both apps (macos/scripts, windows/scripts) and scripts/publish.sh.
# The shared values (displayName, appName, version, repository, support) live only in the root config.json.

NIDA_ROOT=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)

# Prints a value from the shared config.json, such as "version" or "support.donateUrl".
shared_cfg() { plutil -extract "$1" raw -o - "$NIDA_ROOT/config.json"; }

# Prints the CHANGELOG.md section "## [<version>] - <date>", without its heading.
changelog_section() {
  awk -v v="$1" 'index($0, "## [" v "]") == 1 {on=1; next} /^## / {on=0} on' "$NIDA_ROOT/CHANGELOG.md"
}

# Prints the part of that section for one app ("### Mac" or "### Windows"), without its heading. Its own headings
# (#### New, #### Fixed) become ### headings, as in a changelog of that app alone.
platform_notes() {
  changelog_section "$1" | awk -v p="### $2" '$0 == p {on=1; next} /^### / {on=0} on' | sed 's/^####/###/'
}
