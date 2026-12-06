#!/usr/bin/env bash
# Installs the simulator build and captures a screenshot per screen into docs/screens.
set -uo pipefail
APP=$(find build/Build/Products -name 'PocketPet.app' -type d | head -1)
BUNDLE=$(/usr/libexec/PlistBuddy -c "Print CFBundleIdentifier" "$APP/Info.plist")
OUT=docs/screens
rm -rf "$OUT"; mkdir -p "$OUT"

shot() {
  local file="$1"; shift
  xcrun simctl terminate booted "$BUNDLE" >/dev/null 2>&1 || true
  xcrun simctl launch booted "$BUNDLE" "$@" >/dev/null 2>&1 || true
  sleep "${WAIT:-7}"
  xcrun simctl io booted screenshot "$OUT/$file.png" >/dev/null 2>&1 || true
  sips -Z 900 "$OUT/$file.png" >/dev/null 2>&1 || true
}

# Fresh install: the first screen a new player sees.
xcrun simctl uninstall booted "$BUNDLE" >/dev/null 2>&1 || true
xcrun simctl install booted "$APP"
shot 01-first-launch

# Screens the app opens straight from a launch argument.
while IFS='|' read -r file args; do
  [ -z "$file" ] && continue
  case "$file" in \#*) continue;; esac
  # shellcheck disable=SC2086
  shot "$file" $args
done < scripts/screens.txt
ls -l "$OUT"
