# Descarga lo necesario para compilar y ejecutar Croac (unos 500 MB) en codigo\tools y programa.
# Uso: powershell -ExecutionPolicy Bypass -File codigo\preparar.ps1
param([switch]$Comprobar)     # solo mira si las direcciones siguen vivas
$ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol = 'Tls12'
$t = "$PSScriptRoot\tools"; $p = "$PSScriptRoot\..\programa"; $g = 'https://dl.google.com/dl/android/maven2/com/android/tools'
$lista = @(
    @('aapt2.jar', "$g/build/aapt2/8.5.2-11315950/aapt2-8.5.2-11315950-windows.jar", 'dd8fadbaf4e9fd349e8f783da51d3d1139fe2ca65e18ce4bad7d8c792724d721'),
    @('r8.jar', "$g/r8/8.5.35/r8-8.5.35.jar", '4733945987ee0a840fafc34080b135259e01678412e07212b23f706334290294'),
    @('apksig.jar', "$g/build/apksig/8.5.2/apksig-8.5.2.jar", 'c4f6fdf2148490296f422a7eb37647ea11d1c3b02f1f2349c33ce257f3c29b1f'),
    @('android-all.jar', 'https://repo1.maven.org/maven2/org/robolectric/android-all/11-robolectric-6757853/android-all-11-robolectric-6757853.jar', '62f577ca49f62f0da5d6a2a839d80ef377054b9ccd14811035593bf351295b31'),
    @('jdk.zip', 'https://aka.ms/download-jdk/microsoft-jdk-17-windows-x64.zip', ''),
    @('dl\lhm.zip', 'https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/releases/download/v0.9.6/LibreHardwareMonitor.zip', '086d9f1b5a99e643edc2cfaaac16051685b551e4c5ac0b32a57c58c0e529c001'),
    @('dl\PresentMon.exe', 'https://github.com/GameTechDev/PresentMon/releases/download/v2.6.1/PresentMon-2.6.1-x64.exe', '809c339627136cb618b1c702a330045614d90bed42a9a4c74f0d817d8142845a'),
    @('dl\PawnIO_setup.exe', 'https://github.com/namazso/PawnIO.Setup/releases/download/2.2.0/PawnIO_setup.exe', '1f519a22e47187f70a1379a48ca604981c4fcf694f4e65b734aaa74a9fba3032'),
    @('ffmpeg.zip', 'https://github.com/GyanD/codexffmpeg/releases/download/7.0.2/ffmpeg-7.0.2-essentials_build.zip', ''),
    @('adb.zip', 'https://dl.google.com/android/repository/platform-tools_r37.0.4-win.zip', '')
)
if ($Comprobar) {
    foreach ($x in $lista) { try { $r = Invoke-WebRequest $x[1] -Method Head -UseBasicParsing; '{0,-20} {1} {2:0.0} MB' -f $x[0], $r.StatusCode, ($r.Headers.'Content-Length' / 1MB) } catch { "$($x[0]) FALLA: $($_.Exception.Message)" } }
    return
}
New-Item -ItemType Directory -Force "$t\dl", $p | Out-Null
foreach ($x in $lista) {
    $f = "$t\$($x[0])"
    if (-not (Test-Path $f)) { "Descargando $($x[0])"; Invoke-WebRequest $x[1] -OutFile $f -UseBasicParsing }
    if ($x[2] -and (Get-FileHash $f).Hash -ne $x[2]) { Remove-Item $f; throw "$($x[0]) no coincide con el archivo esperado. Vuelve a intentarlo." }
}
function Expand-Sola($zip, $a) { if (Test-Path "$t\$a") { Remove-Item "$t\$a" -Recurse -Force }; Expand-Archive "$t\$zip" "$t\$a" }
Expand-Sola 'jdk.zip' 'jdk-zip'; if (Test-Path "$t\jdk") { Remove-Item "$t\jdk" -Recurse -Force }
Move-Item (Get-ChildItem "$t\jdk-zip" -Directory | Select-Object -First 1).FullName "$t\jdk"; Remove-Item "$t\jdk-zip" -Recurse -Force
Expand-Sola 'dl\lhm.zip' 'lhm'
Copy-Item "$t\aapt2.jar" "$t\aapt2.zip" -Force; Expand-Sola 'aapt2.zip' 'aapt2-zip'; Copy-Item "$t\aapt2-zip\aapt2.exe" $t -Force; Remove-Item "$t\aapt2-zip", "$t\aapt2.zip" -Recurse -Force
Expand-Sola 'ffmpeg.zip' 'ff'; Copy-Item (Get-ChildItem "$t\ff" -Recurse -Filter ffmpeg.exe).FullName $p -Force; Remove-Item "$t\ff" -Recurse -Force
Expand-Sola 'adb.zip' 'adb'; Copy-Item "$t\adb\platform-tools\adb.exe", "$t\adb\platform-tools\AdbWinApi.dll", "$t\adb\platform-tools\AdbWinUsbApi.dll" $p -Force; Remove-Item "$t\adb" -Recurse -Force
'Listo.'
