#!/usr/bin/env bash
set -euo pipefail
mkdir -p work/pen
platform="$ANDROID_HOME/platforms/android-37.0/android.jar"
javac --release 8 -cp "$platform" -d work/pen client/PenShortcut.java tests/ui/CheckPen.java
"$ANDROID_HOME/build-tools/37.0.0/d8" --lib "$platform" --min-api 34 --output work/pen.jar work/pen/com/limelight/*.class
adb push work/pen.jar /data/local/tmp/bv-pen.jar
adb shell chmod 444 /data/local/tmp/bv-pen.jar
adb shell 'CLASSPATH=/data/local/tmp/bv-pen.jar app_process /system/bin com.limelight.CheckPen' | tee work/pen.log
grep '^PASS:' work/pen.log
