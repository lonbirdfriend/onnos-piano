#!/bin/bash
# emulator.sh neu|alt: startet den Emulator ohne Fenster, installiert die Probe-APK und lässt pruefe.mjs laufen. Nur für GitHub (app-android.yml) gedacht
set -u; cd "$(dirname "$0")/../../.."; art=$1; aus="$PWD/ergebnis/$art"; mkdir -p "$aus"; export PATH="$ANDROID_HOME/platform-tools:$ANDROID_HOME/emulator:$PATH"
emulator -avd "$art" -no-window -no-boot-anim -no-snapshot -gpu swiftshader_indirect -memory 4096 -cores 4 -camera-back none -camera-front none > "$aus/emulator.txt" 2>&1 & e=$!
timeout 120 adb wait-for-device || { tail -20 "$aus/emulator.txt"; kill $e; exit 1; }; for _ in $(seq 1 120); do [ "$(adb shell getprop sys.boot_completed 2>/dev/null | tr -d '\r')" = 1 ] && break; sleep 2; done
adb root > /dev/null; sleep 2; adb wait-for-device; adb shell settings put global window_animation_scale 0; adb shell settings put global transition_animation_scale 0; adb shell settings put global animator_duration_scale 1; adb shell settings put secure immersive_mode_confirmations confirmed; adb shell settings put global hide_error_dialogs 1; adb logcat -G 8M
# Nach dem ersten Start richtet sich Android minutenlang ein. Was dabei stört, bleibt aus, dann warten, bis es ruhig ist
for p in com.google.android.googlequicksearchbox com.google.android.youtube com.google.android.apps.photos com.google.android.apps.maps com.google.android.apps.messaging com.google.android.gm; do adb shell pm disable-user --user 0 $p > /dev/null 2>&1; done
adb shell 'echo "chrome --disable-fre --no-default-browser-check --no-first-run" > /data/local/tmp/chrome-command-line'; adb shell am set-debug-app --persistent com.android.chrome
for _ in $(seq 1 30); do l=$(adb shell cat /proc/loadavg | cut -d. -f1); [ "${l:-9}" -lt 4 ] && break; sleep 5; done; echo "Last: $(adb shell cat /proc/loadavg)"
adb install -r app/android/app/build/outputs/apk/probe/app-probe.apk || exit 1
node app/android/pruefung/pruefe.mjs "$art" "$aus"; c=$?
adb logcat -d > "$aus/logcat.txt"; grep -E 'OnnoSeite|Onno  |AndroidRuntime|chromium|onnosklavier' "$aus/logcat.txt" | grep -v 'D/\|V/' | tail -300 > "$aus/app.txt"; adb emu kill > /dev/null 2>&1; wait $e; exit $c
