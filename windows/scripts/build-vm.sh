#!/usr/bin/env bash
# Builds the installers for x64 and ARM64 in a Parallels Windows VM, into artifacts/installer. Normally GitHub
# builds them (.github/workflows/release.yml); this is for test builds, or when GitHub cannot. Sign them afterwards
# with scripts/release.sh --local.
#
#   NIDA_VM="<Parallels VM name>" scripts/build-vm.sh
#
# The shared config.json and windows/ are mirrored to a folder Windows can read: NIDA_SHARE_LOCAL on the Mac (default
# ~/Desktop/Nida-Connect) is NIDA_SHARE_UNC in Windows (default \\Mac\Home\Desktop\Nida-Connect); from there it
# is copied to NIDA_VM_DIR (default C:\dev\Nida-Connect), because the Windows build tools do not work on network
# paths.
set -euo pipefail
cd "$(dirname "$0")/.."
source scripts/lib.sh

: "${NIDA_VM:?Set NIDA_VM to the name of the Parallels Windows VM}"
prlctl status "$NIDA_VM" 2>/dev/null | grep -q " running" || { echo "The VM \"$NIDA_VM\" is not running: start it first." >&2; exit 1; }
NIDA_SHARE_LOCAL=${NIDA_SHARE_LOCAL:-$HOME/Desktop/Nida-Connect}
NIDA_SHARE_UNC=${NIDA_SHARE_UNC:-'\\Mac\Home\Desktop\Nida-Connect'}
NIDA_VM_DIR=${NIDA_VM_DIR:-'C:\dev\Nida-Connect'}
ISCC=${ISCC:-'%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe'}

DISPLAY_NAME=$(cfg displayName)
APP_NAME=$(cfg appName)
EXE=$(cfg executableName)
VERSION=$(cfg version)
APP_ID=$(cfg appId)
REPOSITORY=$(cfg repository)

echo "Mirroring the shared config and windows/ to the VM…"
mkdir -p artifacts "$NIDA_SHARE_LOCAL"
(cd .. && git ls-files -co --exclude-standard -- config.json windows) > artifacts/files.tmp
rsync -a --files-from=artifacts/files.tmp ../ "$NIDA_SHARE_LOCAL/"
rm -f artifacts/files.tmp
vm_run "robocopy \"$NIDA_SHARE_UNC\" \"$NIDA_VM_DIR\" /MIR /XD bin obj .vm artifacts /XF .DS_Store /NJH /NJS /NFL /NDL" >/dev/null || true

mkdir -p artifacts/installer "$NIDA_SHARE_LOCAL/windows/artifacts/installer"
for ARCH in x64 arm64; do
  PLATFORM=$([[ $ARCH == arm64 ]] && echo ARM64 || echo x64)
  echo "Building $APP_NAME $VERSION for $ARCH…"
  OUT=$(vm_run "cd /d \"$NIDA_VM_DIR\\windows\" && dotnet publish src\\NidaConnect.App -c Release -p:Platform=$PLATFORM -r win-$ARCH --self-contained -o artifacts\\publish\\$ARCH -nologo -v:q")
  if grep -q " error " <<<"$OUT"; then echo "$OUT" | grep " error " | head -20; exit 1; fi
  OUT=$(vm_run "cd /d \"$NIDA_VM_DIR\\windows\" && \"$ISCC\" /Q /DDisplayName=\"$DISPLAY_NAME\" /DAppName=\"$APP_NAME\" /DAppId=\"$APP_ID\" /DExeName=$EXE /DVersion=$VERSION /DArch=$ARCH /DRepository=$REPOSITORY /DSource=\"$NIDA_VM_DIR\\windows\\artifacts\\publish\\$ARCH\" /DOutputDir=\"$NIDA_SHARE_UNC\\windows\\artifacts\\installer\" /DIconFile=\"$NIDA_VM_DIR\\windows\\src\\NidaConnect.App\\Assets\\AppIcon.ico\" installer\\NidaConnect.iss")
  [[ -z "$OUT" ]] || echo "$OUT"
  INSTALLER="$EXE-$VERSION-setup-$ARCH.exe"
  [[ -f "$NIDA_SHARE_LOCAL/windows/artifacts/installer/$INSTALLER" ]] || { echo "Installer missing: $INSTALLER" >&2; exit 1; }
  mv "$NIDA_SHARE_LOCAL/windows/artifacts/installer/$INSTALLER" artifacts/installer/
  echo "Installer: artifacts/installer/$INSTALLER ($(du -h "artifacts/installer/$INSTALLER" | cut -f1))"
done
