#!/usr/bin/env bash
# Run from the root of a clean BV checkout.
set -euo pipefail
mkdir -p work out
src=work/moonlight
git clone --quiet --depth 1 --branch v12.2 --recurse-submodules --shallow-submodules \
    https://github.com/moonlight-stream/moonlight-android.git "$src"
test "$(git -C "$src" rev-parse HEAD)" = b48494cb96bff23d8886c4775cc4f39a1075495d
git -C "$src" apply --check "$PWD/client/bv.patch"
git -C "$src" apply "$PWD/client/bv.patch"
mkdir -p "$src/app/src/main/assets" "$src/app/src/main/res/drawable"
cp "$src/LICENSE.txt" "$src/app/src/main/assets/GPL-3.0.txt"
cp client/PenShortcut.java "$src/app/src/main/java/com/limelight/"
cp NOTICE.md "$src/app/src/main/assets/"
python3 scripts/icon.py "$src/app/src/main/res/drawable/bv_display.xml"
(cd "$src" && ./gradlew --no-daemon :app:assembleNonRootRelease)
sdk="${ANDROID_SDK_ROOT:-$ANDROID_HOME}/build-tools/37.0.0"
apk=out/BV-Client-0.1.2-alpha.apk
# A disposable signing key for alpha trials. Never publish the private key.
keytool -genkeypair -keystore work/test.p12 -storepass changeit -alias bvalpha \
    -keyalg RSA -keysize 3072 -validity 3650 -dname "CN=BV Client Alpha"
"$sdk/apksigner" sign --ks work/test.p12 --ks-pass pass:changeit --out "$apk" \
    "$src/app/build/outputs/apk/nonRoot/release/app-nonRoot-release-unsigned.apk"
"$sdk/apksigner" verify --verbose --print-certs "$apk"
"$sdk/aapt" dump badging "$apk" > work/package.txt
grep "name='io.github.jos3bv.client.alpha2'.*versionName='0.1.2-alpha'" work/package.txt
unzip -tq "$apk"
unzip -Z1 "$apk" > work/files.txt
grep '^lib/arm64-v8a/libmoonlight-core.so$' work/files.txt
grep '^lib/armeabi-v7a/libmoonlight-core.so$' work/files.txt
sha256sum "$apk"
