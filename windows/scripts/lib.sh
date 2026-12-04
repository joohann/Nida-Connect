#!/usr/bin/env bash
# Shared helpers for the scripts. The values come from windows/config.json (the Windows part) and the shared
# config.json at the root of the repository (name, version, repository).
source "$(dirname "${BASH_SOURCE[0]}")/../../scripts/lib.sh"

# Prints a value from windows/config.json, or else from the shared config.json.
cfg() { plutil -extract "$1" raw -o - config.json 2>/dev/null || shared_cfg "$1"; }

# Fills {repository}, {version}, {executableName} and {arch} in a config template.
expand() {
  local s=$1 version=${2:-$(cfg version)} arch=${3:-}
  s=${s//\{appName\}/$(cfg appName)}
  s=${s//\{executableName\}/$(cfg executableName)}
  s=${s//\{repository\}/$(cfg repository)}
  s=${s//\{version\}/$version}
  s=${s//\{arch\}/$arch}
  printf '%s' "$s"
}

# Downloads the pinned Sparkle release once (for its sign_update tool), checks its SHA-256 and prints the folder.
sparkle_dir() {
  local version sha dir archive
  version=$(cfg update.sparkleVersion)
  sha=$(cfg update.sparkleSha256)
  dir="artifacts/vendor/Sparkle-$version"
  if [[ ! -x "$dir/bin/sign_update" ]]; then
    mkdir -p "$dir"
    archive="$dir.tar.xz"
    curl -sSfL -o "$archive" "https://github.com/sparkle-project/Sparkle/releases/download/$version/Sparkle-$version.tar.xz"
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

# Runs a command line in the Windows VM as the signed-in user, in a hidden window, and prints its output.
# Jobs go through a hidden .vm folder in the shared copy, so nothing appears on the Windows desktop.
vm_run() {
  local local_dir="$NIDA_SHARE_LOCAL/.vm" share="$NIDA_SHARE_UNC\\.vm"
  mkdir -p "$local_dir"
  rm -f "$local_dir/done.txt" "$local_dir/out.txt"
  printf '@echo off\r\n%s > "%s\\out.txt" 2>&1\r\necho done> "%s\\done.txt"\r\n' "$1" "$share" "$share" > "$local_dir/job.cmd"
  printf 'WScript.Quit CreateObject("WScript.Shell").Run("cmd /c ""%s\\job.cmd""", 0, False)\r\n' "$share" > "$local_dir/hidden.vbs"
  prlctl exec "$NIDA_VM" --current-user wscript.exe //B //Nologo "$share\\hidden.vbs" >/dev/null
  local t=0
  while [[ ! -f "$local_dir/done.txt" && $t -lt 6000 ]]; do sleep 0.2; t=$((t + 1)); done
  cat "$local_dir/out.txt" 2>/dev/null
}

# Turns the changelog notes of one app (### headings, "- **Title.** text" items) into a small HTML page in the
# Windows font, for the update window. Text is escaped; **bold** becomes <b>.
notes_html() {
  printf '%s' '<html><head><meta charset="utf-8"><meta name="color-scheme" content="light"><style>:root{color-scheme:light}body{background:#fff;font-family:"Segoe UI Variable Text","Segoe UI",sans-serif;font-size:13px;line-height:1.45;color:#1a1a1a;margin:10px 12px}h3{font-size:14px;font-weight:600;margin:12px 0 4px}h3:first-child{margin-top:0}ul{margin:0;padding-left:18px}li{margin:4px 0}</style></head><body>'
  sed -e 's/&/\&amp;/g' -e 's/</\&lt;/g' -e 's/>/\&gt;/g' | awk '
    function bold(t) { while (match(t, /\*\*[^*]+\*\*/)) t = substr(t, 1, RSTART - 1) "<b>" substr(t, RSTART + 2, RLENGTH - 4) "</b>" substr(t, RSTART + RLENGTH); return t }
    /^### / { if (list) { print "</ul>"; list = 0 } print "<h3>" substr($0, 5) "</h3>"; next }
    /^- / { if (!list) { print "<ul>"; list = 1 } print "<li>" bold(substr($0, 3)) "</li>"; next }
    /^[[:space:]]*$/ { next }
    { if (list) { print "</ul>"; list = 0 } print "<p>" bold($0) "</p>" }
    END { if (list) print "</ul>" }'
  printf '%s\n' '</body></html>'
}

# Signs windows/appcast.xml into windows/appcast.xml.signature, the detached EdDSA signature the app checks before it
# trusts the feed. sign_update would embed a signature in a file ending in .xml, so it signs a byte-for-byte copy.
sign_appcast() {
  local copy
  copy=$(mktemp)
  cp appcast.xml "$copy"
  "$(sparkle_dir)/bin/sign_update" --account "$(cfg update.keyAccount)" -p "$copy" > appcast.xml.signature
  rm -f "$copy"
  [[ -s appcast.xml.signature ]] || { echo "Signing appcast.xml failed." >&2; exit 1; }
}

# Checks that windows/appcast.xml.signature belongs to windows/appcast.xml as it is now.
verify_appcast() {
  local copy ok=0
  copy=$(mktemp)
  cp appcast.xml "$copy"
  "$(sparkle_dir)/bin/sign_update" --account "$(cfg update.keyAccount)" --verify "$copy" "$(cat appcast.xml.signature)" >/dev/null 2>&1 || ok=1
  rm -f "$copy"
  return $ok
}
