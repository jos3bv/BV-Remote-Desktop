#!/usr/bin/env bash
set -euo pipefail
mkdir -p work/source/BV out
git archive HEAD | tar -x -C work/source/BV
git clone -q --depth 1 --branch v2026.914.233613 https://github.com/SunshineStream/Sunshine.git work/source/Sunshine
git clone -q --depth 1 --branch v12.2 --recurse-submodules --shallow-submodules https://github.com/moonlight-stream/moonlight-android.git work/source/Moonlight
test "$(git -C work/source/Sunshine rev-parse HEAD)" = 63d35f702ee9e362e43263742981836ec0710384
test "$(git -C work/source/Moonlight rev-parse HEAD)" = b48494cb96bff23d8886c4775cc4f39a1075495d
git -C work/source/Sunshine submodule status > work/source/Sunshine-modules.txt
git -C work/source/Moonlight submodule status --recursive > work/source/Moonlight-modules.txt
git -C work/source/Moonlight apply "$PWD/client/bv.patch"
app=work/source/Moonlight/app/src/main
mkdir -p "$app/assets" "$app/res/drawable"
cp work/source/Moonlight/LICENSE.txt "$app/assets/GPL-3.0.txt"
cp client/PenShortcut.java "$app/java/com/limelight/"
cp NOTICE.md "$app/assets/"
python3 scripts/icon.py "$app/res/drawable/bv_display.xml"
tar -czf out/BV-Source-0.2.0-alpha.tar.gz --exclude=.git -C work/source .
tar -tzf out/BV-Source-0.2.0-alpha.tar.gz > work/contents.txt
grep -Fx './BV/host/Engine.cs' work/contents.txt
grep -Fx './Sunshine/src/stream.cpp' work/contents.txt
grep -Fx './Moonlight/app/src/main/jni/moonlight-core/moonlight-common-c/src/InputStream.c' work/contents.txt
