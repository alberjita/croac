#!/bin/bash
# Compila la app de la tablet sin Android Studio. Uso: bash android/build.sh
set -e
cd "$(dirname "$0")/.."
T=tools; J=$T/jdk/bin; B=build/apk; rm -rf $B; mkdir -p $B/cls $B/dex $B/sign
$J/javac -nowarn -encoding UTF-8 --release 8 -cp $T/android-all.jar -d $B/cls android/src/local/monitortablet/*.java 2>&1 | grep -v 'warning' || true
$J/java -cp $T/r8.jar com.android.tools.r8.D8 --release --min-api 26 --lib $T/android-all.jar --lib $T/jdk --output $B/dex $(find $B/cls -name '*.class')
$T/aapt2.exe link -I $T/android-all.jar --manifest android/AndroidManifest.xml -o $B/base.apk
(cd $B/dex && ../../../$J/jar uf ../base.apk classes.dex)
[ -f build/clave.p12 ] || $J/keytool -genkeypair -keystore build/clave.p12 -storetype PKCS12 -storepass monitor -alias monitor -keyalg RSA -keysize 2048 -validity 10000 -dname CN=MonitorTablet 2>/dev/null
$J/javac -cp $T/apksig.jar -d $B/sign android/Sign.java
$J/java -cp "$T/apksig.jar;$B/sign" Sign build/clave.p12 monitor $B/base.apk build/MonitorTablet.apk
ls -l build/MonitorTablet.apk
