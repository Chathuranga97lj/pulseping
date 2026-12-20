#!/bin/sh
# Builds pulseping for macOS: one self-contained file per CPU type, so users need no .NET.
# Must run on a Mac (it signs the program with codesign). Needs the .NET 8 SDK (https://dot.net).
# Output: dist/macos/pulseping-osx-arm64.tar.gz (Apple Silicon) and, if asked, -osx-x64 (Intel).
# Usage: ./build-macos.sh                       (Apple Silicon only)
#        ./build-macos.sh osx-arm64 osx-x64     (both)
#        OUT=/Volumes/MACSSD/pulseping-dist ./build-macos.sh   (put the output somewhere else)
set -eu
cd "$(dirname "$0")"

if [ "$(uname)" != "Darwin" ]; then
  echo "build-macos.sh: run this on a Mac (codesign is needed). Use build-linux.sh on Linux." >&2
  exit 1
fi
if ! command -v dotnet >/dev/null 2>&1; then
  echo "build-macos.sh: dotnet not found. Install the .NET 8 SDK first (https://dot.net)." >&2
  exit 1
fi

rids="${*:-osx-arm64}"
out="${OUT:-dist/macos}"
# Keep macOS from adding ._ files to the tarballs (common on exFAT external drives).
export COPYFILE_DISABLE=1
export DOTNET_CLI_TELEMETRY_OPTOUT=1
rm -rf "$out"
mkdir -p "$out"

for rid in $rids; do
  echo "Building $rid ..."
  dotnet publish src/PulsePing.Linux -c Release -r "$rid" --self-contained -o "$out/$rid" -nologo -v quiet

  # Apple Silicon refuses to run unsigned programs: sign ad hoc (no Apple account needed).
  # Clear extended attributes first: on exFAT drives they make codesign fail ("detritus").
  xattr -c "$out/$rid/pulseping" 2>/dev/null || true
  codesign --force --sign - "$out/$rid/pulseping"
  codesign --verify "$out/$rid/pulseping"

  pkg="$out/pulseping-$rid"
  mkdir -p "$pkg"
  cp "$out/$rid/pulseping" "$pkg/pulseping"
  cp macos/install.sh macos/com.pulseping.agent.plist macos/README.txt LICENSE "$pkg/"
  chmod 755 "$pkg/pulseping" "$pkg/install.sh"
  tar -C "$out" -czf "$out/pulseping-$rid.tar.gz" "pulseping-$rid"
  echo "  $(du -h "$pkg/pulseping" | cut -f1)  $out/pulseping-$rid.tar.gz"

  # Smoke test when the build matches this Mac's CPU.
  case "$(uname -m):$rid" in
    arm64:osx-arm64|x86_64:osx-x64)
      "$pkg/pulseping" --version
      "$pkg/pulseping" 1.1.1.1 -m icmp -c 2 -i 1 --no-color || echo "  (probe test failed: check the network)"
      ;;
  esac
done
