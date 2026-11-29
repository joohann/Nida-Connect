#!/usr/bin/env bash
# Shared helpers for the scripts. The values come from macos/config.json (the Mac part) and the shared config.json
# at the root of the repository (name, version, repository, support).
source "$(dirname "${BASH_SOURCE[0]}")/../../scripts/lib.sh"

# Prints a value from macos/config.json, or else from the shared config.json.
cfg() { plutil -extract "$1" raw -o - config.json 2>/dev/null || shared_cfg "$1"; }

# Writes the config the app reads: the shared config.json and macos/config.json in one file. A key may be in only one.
bundle_config() {
  local both
  both=$(jq -r --slurpfile shared "$NIDA_ROOT/config.json" 'keys[] | select(. as $k | $shared[0] | has($k))' config.json)
  [[ -z "$both" ]] || { echo "In both config.json and macos/config.json: $both" >&2; return 1; }
  jq -s '.[0] + .[1]' "$NIDA_ROOT/config.json" config.json > "$1"
}

# Fills {appName}, {repository} and {version} in a config template.
expand() {
  local s=$1 version=${2:-$(cfg version)}
  s=${s//\{appName\}/$(cfg appName)}
  s=${s//\{executableName\}/$(cfg executableName)}
  s=${s//\{repository\}/$(cfg repository)}
  s=${s//\{version\}/$version}
  printf '%s' "$s"
}

# Downloads the pinned Sparkle release once, checks its SHA-256 and prints the folder.
sparkle_dir() {
  local version sha dir archive
  version=$(cfg update.sparkleVersion)
  sha=$(cfg update.sparkleSha256)
  dir="build/vendor/Sparkle-$version"
  if [[ ! -d "$dir/Sparkle.framework" ]]; then
    mkdir -p "$dir"
    archive="$dir.tar.xz"
    curl -sSfL -o "$archive" \
      "https://github.com/sparkle-project/Sparkle/releases/download/$version/Sparkle-$version.tar.xz"
    if [[ $(shasum -a 256 "$archive" | cut -d' ' -f1) != "$sha" ]]; then
      rm -rf "$dir" "$archive"
      echo "Sparkle $version: checksum does not match, stopped." >&2
      return 1
    fi
    tar -xJf "$archive" -C "$dir"
    rm -f "$archive"
  fi
  printf '%s' "$dir"
}
