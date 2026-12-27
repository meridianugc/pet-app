#!/bin/bash
# Films the loading screen in the iPhone simulator, three launches in a row: the first has no times to go by, the
# later ones have. Used by .github/workflows/loading.yml; the films land in $1.
set -e
cd "$(dirname "$0")/../.."
OUT=$1; mkdir -p "$OUT"; W=$(mktemp -d); APP=$W/Loading.app; ID=com.meridianugc.loadingtest
mkdir -p "$APP/Data/Raw"; cp -R Assets/StreamingAssets/Loading "$APP/Data/Raw/"
xcrun -sdk iphonesimulator clang++ -arch arm64 -mios-simulator-version-min=17.0 -std=c++17 -fobjc-arc -Wno-undeclared-selector -ObjC \
  -framework UIKit -framework QuartzCore -framework Foundation -framework CoreGraphics Assets/Plugins/iOS/PocketPetLoading.mm Tools/loading/host.mm -o "$APP/Loading"
cat > "$APP/Info.plist" <<P
<?xml version="1.0" encoding="UTF-8"?><!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict><key>CFBundleIdentifier</key><string>$ID</string><key>CFBundleExecutable</key><string>Loading</string><key>CFBundleName</key><string>Loading</string>
<key>CFBundlePackageType</key><string>APPL</string><key>CFBundleVersion</key><string>1</string><key>CFBundleShortVersionString</key><string>1.0</string><key>MinimumOSVersion</key><string>17.0</string>
<key>CFBundleSupportedPlatforms</key><array><string>iPhoneSimulator</string></array><key>UIDeviceFamily</key><array><integer>1</integer></array><key>UILaunchScreen</key><dict/><key>UIRequiresFullScreen</key><true/>
<key>UISupportedInterfaceOrientations</key><array><string>UIInterfaceOrientationLandscapeRight</string><string>UIInterfaceOrientationLandscapeLeft</string></array>
<key>UIApplicationSceneManifest</key><dict><key>UIApplicationSupportsMultipleScenes</key><false/><key>UISceneConfigurations</key><dict><key>UIWindowSceneSessionRoleApplication</key><array><dict>
<key>UISceneConfigurationName</key><string>Default Configuration</string><key>UISceneDelegateClassName</key><string>UnityScene</string></dict></array></dict></dict></dict></plist>
P
codesign --force --sign - "$APP"
PHONE=$(xcrun simctl list devices available | grep -E "iPhone 1[67] Pro \(" | head -1 | grep -oE "[0-9A-F-]{36}")
xcrun simctl list devices available | grep "$PHONE"
xcrun simctl bootstatus "$PHONE" -b > /dev/null
xcrun simctl install "$PHONE" "$APP"
xcrun simctl launch "$PHONE" $ID > /dev/null; sleep 16; xcrun simctl terminate "$PHONE" $ID; xcrun simctl spawn "$PHONE" defaults delete $ID 2>/dev/null || true   # one to warm the simulator up
for n in 1 2 3; do
  xcrun simctl io "$PHONE" recordVideo --codec h264 --force "$OUT/launch-$n.mov" & REC=$!
  sleep 3; xcrun simctl launch --console-pty "$PHONE" $ID > "$OUT/launch-$n.txt" 2>&1 & 
  sleep 17; kill -INT $REC; wait $REC || true
  xcrun simctl terminate "$PHONE" $ID || true; sleep 1
done
grep -h HOST "$OUT"/launch-*.txt || true
ls -la "$OUT"
