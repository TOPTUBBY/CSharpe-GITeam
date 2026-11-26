#!/usr/bin/env bash
set -euo pipefail

# Rebuild the macOS icon from the GITeam artwork on a Mac with Xcode tools.
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
source="$root/app/static/common/giteam-logo.png"
tmpdir="$(mktemp -d)"
trap 'rm -rf "$tmpdir"' EXIT
iconset="$tmpdir/GITeam.iconset"
mkdir "$iconset"

for size in 16 32 128 256 512; do
  sips -z "$size" "$size" "$source" --out "$iconset/icon_${size}x${size}.png" >/dev/null
  doubled=$((size * 2))
  sips -z "$doubled" "$doubled" "$source" --out "$iconset/icon_${size}x${size}@2x.png" >/dev/null
done

iconutil -c icns "$iconset" -o "$tmpdir/icon-logo-legacy.icns"
for channel in dev prod; do
  cp "$tmpdir/icon-logo-legacy.icns" "$root/app/static/logos/$channel/icon-logo-legacy.icns"
done
