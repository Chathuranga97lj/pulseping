#!/bin/sh
# Builds the PulsePing window app for macOS: PulsePing.app, as a .dmg and a .zip per CPU type.
# Must run on a Mac (it uses sips, iconutil, codesign and hdiutil). Needs the .NET 8 SDK.
# The app is signed ad hoc (no Apple account needed). It isn't notarized, so the first time people
# open a downloaded copy they allow it in System Settings > Privacy & Security > Open Anyway
# (macOS 15+), or right-click it and choose Open (macOS 12-14).
# Usage: ./build-macos-app.sh                       (Apple Silicon only)
#        ./build-macos-app.sh osx-arm64 osx-x64     (both)
#        OUT=/Volumes/MACSSD/pulseping-dist ./build-macos-app.sh
set -eu
cd "$(dirname "$0")"

if [ "$(uname)" != "Darwin" ]; then
  echo "build-macos-app.sh: run this on a Mac." >&2
  exit 1
fi
if ! command -v dotnet >/dev/null 2>&1; then
  echo "build-macos-app.sh: dotnet not found. Install the .NET 8 SDK first (https://dot.net)." >&2
  exit 1
fi

rids="${*:-osx-arm64}"
out="${OUT:-dist/macos-app}"
version=$(sed -n 's/.*AssemblyInformationalVersion("\([^"]*\)").*/\1/p' src/PulsePing/Properties/AssemblyInfo.cs)
export COPYFILE_DISABLE=1
export DOTNET_CLI_TELEMETRY_OPTOUT=1

# The bundle is put together on the internal disk: codesign and Finder metadata don't
# get along with exFAT external drives. Only the finished .dmg and .zip go to $out.
work=$(mktemp -d -t pulseping-app)
trap 'rm -rf "$work"' EXIT
rm -rf "$out"
mkdir -p "$out"

echo "Making the icon ..."
iconset="$work/PulsePing.iconset"
mkdir -p "$iconset"
src_icon=src/PulsePing.Mac/Assets/app-icon-1024.png
for s in 16 32 128 256 512; do
  sips -z "$s" "$s" "$src_icon" --out "$iconset/icon_${s}x${s}.png" >/dev/null
  d=$((s * 2))
  sips -z "$d" "$d" "$src_icon" --out "$iconset/icon_${s}x${s}@2x.png" >/dev/null
done
iconutil -c icns "$iconset" -o "$work/PulsePing.icns"

for rid in $rids; do
  arch="${rid#osx-}"
  echo "Building PulsePing.app for $rid ..."
  pub="$work/publish-$rid"
  dotnet publish src/PulsePing.Mac -c Release -r "$rid" --self-contained -o "$pub" -nologo -v quiet

  app="$work/$rid/PulsePing.app"
  mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
  cp -R "$pub/." "$app/Contents/MacOS/"
  cp "$work/PulsePing.icns" "$app/Contents/Resources/PulsePing.icns"
  cat > "$app/Contents/Info.plist" <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleName</key><string>PulsePing</string>
  <key>CFBundleDisplayName</key><string>PulsePing</string>
  <key>CFBundleIdentifier</key><string>com.pulseping.mac</string>
  <key>CFBundleExecutable</key><string>PulsePing</string>
  <key>CFBundleIconFile</key><string>PulsePing</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>CFBundleShortVersionString</key><string>$version</string>
  <key>CFBundleVersion</key><string>$version</string>
  <key>LSMinimumSystemVersion</key><string>12.0</string>
  <key>LSApplicationCategoryType</key><string>public.app-category.utilities</string>
  <key>NSHighResolutionCapable</key><true/>
  <key>NSHumanReadableCopyright</key><string>Copyright (c) 2026 PulsePing contributors. MIT License.</string>
</dict>
</plist>
EOF
  chmod 755 "$app/Contents/MacOS/PulsePing"

  # Sign every file inside (programs, libraries and the .NET .dll files, which macOS treats
  # as code because they sit in Contents/MacOS), then the bundle. Ad hoc: no Apple account needed.
  xattr -cr "$app"
  echo "  signing $(find "$app/Contents/MacOS" -type f | wc -l | tr -d ' ') files ..."
  find "$app/Contents/MacOS" -type f ! -name PulsePing -print0 | xargs -0 codesign --force --sign - 2>/dev/null
  codesign --force --sign - "$app/Contents/MacOS/PulsePing" 2>/dev/null
  codesign --force --sign - "$app" 2>/dev/null
  codesign --verify --deep --strict "$app"

  # .zip (keeps the signature) and a .dmg with an Applications shortcut
  ditto -c -k --keepParent "$app" "$out/PulsePing-$version-macOS-$arch.zip"
  dmgdir="$work/dmg-$rid"
  mkdir -p "$dmgdir"
  cp -R "$app" "$dmgdir/"
  ln -s /Applications "$dmgdir/Applications"
  hdiutil create -quiet -volname "PulsePing" -srcfolder "$dmgdir" -ov -format UDZO "$out/PulsePing-$version-macOS-$arch.dmg"

  # Keep an unpacked copy to try it right away (only for this Mac's CPU)
  case "$(uname -m):$rid" in
    arm64:osx-arm64|x86_64:osx-x64) rm -rf "$out/PulsePing.app"; ditto --norsrc --noextattr "$app" "$out/PulsePing.app" ;;
  esac
  echo "  $(du -h "$out/PulsePing-$version-macOS-$arch.dmg" | cut -f1)  $out/PulsePing-$version-macOS-$arch.dmg"
done

echo "Done. Try it: open \"$out/PulsePing.app\""
