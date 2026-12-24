#!/bin/bash
# Signs an archive the way TestFlight will, and stops if the signed app doesn't ask for the higher memory limit.
# Usage: sign_and_check.sh <archive>, with TEAM, KEY, ISSUER, ASC_KEY_PATH and RUNNER_TEMP set.
set -euo pipefail
ARCHIVE="$1"; OUT="$RUNNER_TEMP/check"; rm -rf "$OUT" "$RUNNER_TEMP/ipa"
sed -e "s/TEAM_ID_PLACEHOLDER/$TEAM/" -e "s#<string>upload</string>#<string>export</string>#" Config/ExportOptions.plist > "$RUNNER_TEMP/CheckOptions.plist"
xcodebuild -exportArchive -archivePath "$ARCHIVE" -exportOptionsPlist "$RUNNER_TEMP/CheckOptions.plist" -exportPath "$OUT" \
  -allowProvisioningUpdates -authenticationKeyPath "$ASC_KEY_PATH" -authenticationKeyID "$KEY" -authenticationKeyIssuerID "$ISSUER" 2>&1 | tail -30
mkdir "$RUNNER_TEMP/ipa" && unzip -q "$OUT"/*.ipa -d "$RUNNER_TEMP/ipa"
SIGNED=$(ls -d "$RUNNER_TEMP"/ipa/Payload/*.app | head -1)
codesign -d --entitlements - --xml "$SIGNED" 2>/dev/null | plutil -convert xml1 -o "$RUNNER_TEMP/signed.plist" -
echo "The signed app asks for:"; grep "<key>" "$RUNNER_TEMP/signed.plist"
if security cms -D -i "$SIGNED/embedded.mobileprovision" 2>/dev/null | grep -q "increased-memory-limit"; then echo "Apple's profile allows the higher limit."; else echo "Apple's profile does NOT allow the higher limit."; fi
if ! grep -A1 "increased-memory-limit" "$RUNNER_TEMP/signed.plist" | grep -q "<true/>"; then
  echo "::error::The signed app does not ask for the higher memory limit, so it was not uploaded"; exit 1
fi
echo "The signed app asks for the higher memory limit."
