#!/bin/sh
# Builds pulseping for Linux: one self-contained file per CPU type, so users need no .NET or Mono.
# Needs the .NET 8 SDK (https://dot.net). Output: dist/linux/pulseping-linux-x64.tar.gz and -arm64.
# Usage: ./build-linux.sh            (both CPU types)
#        ./build-linux.sh linux-x64  (just one)
set -eu
cd "$(dirname "$0")"

rids="${*:-linux-x64 linux-arm64}"
rm -rf dist/linux
mkdir -p dist/linux

for rid in $rids; do
  echo "Building $rid ..."
  dotnet publish src/PulsePing.Linux -c Release -r "$rid" --self-contained -o "dist/linux/$rid" -nologo -v quiet

  # The package: the program plus the installer and the systemd service.
  pkg="dist/linux/pulseping-$rid"
  mkdir -p "$pkg"
  cp "dist/linux/$rid/pulseping" "$pkg/pulseping"
  cp linux/install.sh linux/pulseping.service linux/README.txt LICENSE "$pkg/"
  chmod 755 "$pkg/pulseping" "$pkg/install.sh"
  tar -C dist/linux -czf "dist/linux/pulseping-$rid.tar.gz" "pulseping-$rid"
  echo "  $(du -h "$pkg/pulseping" | cut -f1)  dist/linux/pulseping-$rid.tar.gz"
done
