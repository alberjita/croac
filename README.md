<p align="center"><img src="imagenes/portada.png" alt="Croac: control de segundas pantallas recicladas"></p>

<p align="center">
  <img src="https://img.shields.io/badge/Windows-11-6FD361?style=flat-square&labelColor=1B211C" alt="Windows 11">
  <img src="https://img.shields.io/badge/Android-11-6FD361?style=flat-square&labelColor=1B211C" alt="Android 11">
  <img src="https://img.shields.io/badge/conexi%C3%B3n-USB-6FD361?style=flat-square&labelColor=1B211C" alt="Conexión USB">
  <img src="https://img.shields.io/badge/hecho%20con-C%23%20y%20Java-6FD361?style=flat-square&labelColor=1B211C" alt="Hecho con C# y Java">
</p>

**Croac convierte una tablet vieja, incluso con la pantalla rota, en un segundo monitor de Windows por cable USB.**

Nació para rescatar una tablet con un cuarto de la pantalla dañado. En vez de tirarla, Croac apaga esa parte, usa la que está a su lado para mostrar los datos de la PC y convierte la mitad sana en un monitor táctil de verdad. Windows solo ve el trozo que funciona, así que ninguna ventana se pierde en la zona rota.

<p align="center"><img src="imagenes/croac.gif" alt="Los diez estilos del panel, uno tras otro" width="330"></p>

## Qué hace

- 🖥️ **Monitor extra por USB.** 60 imágenes por segundo, táctil, sin wifi y sin cuentas.
- 🐸 **Panel de la PC.** CPU, GPU, RAM, temperaturas, FPS, música, internet con electrocardiograma y batería de la tablet.
- 🎨 **10 estilos.** Se cambian con un toque.
- 🔄 **4 posiciones.** Al girar la tablet, la zona rota queda siempre apagada y tus ventanas no se encogen.
- 🎧 **Sonido en los audífonos de la tablet.** Bluetooth o de cable, cada uno con su volumen, y todos siguen al volumen de Windows.
- 🎚️ **Video a tu gusto.** Resolución de 600 × 480 a 1200 × 960, 30, 60 o 120 cuadros, y un modo que ahorra batería.
- 🌙 **Se duerme con la PC** y despierta sola al encenderla.

## Los 10 estilos

<p align="center"><img src="imagenes/estilos.png" alt="Minimalista, Anillos, Terminal, Reloj, Ecualizador, Gráficas, Mosaico, Segmentos, Tablero y 8 bits"></p>

## Todo se controla desde la rana

Croac vive junto al reloj de Windows. Un clic en la rana abre su ventana, y cada cambio se aplica al momento.

<p align="center"><img src="imagenes/pantalla.png" alt="Página Pantalla: posición de la tablet, brillo y calidad" width="820"></p>

| Video | Audífonos |
|---|---|
| <img src="imagenes/video.png" alt="Página Video: modo, resolución, cuadros por segundo y calidad"> | <img src="imagenes/audifonos.png" alt="Página Audífonos"> |

## Cuánto tarda

Medido en una i5-10400F con GTX 1660 Super y una Lenovo TB-8505X:

| | Retraso |
|---|---|
| Ida y vuelta por el cable | 1 a 4 ms |
| Decodificar cada imagen en la tablet | 4 a 5 ms |
| Sonido por audífonos de cable | unos 50 ms |
| Sonido por Bluetooth | unos 200 ms, de los que 120 son de los propios audífonos |

El dato de Bluetooth es con unos Redmi Buds 4 Active en modo de baja latencia. Otros audífonos darán otra cifra.

## Cuánta batería gasta

Medido con la corriente real de la batería de la tablet, sobre la misma animación a pantalla completa:

| Modo | Frente a «Rápido» |
|---|---|
| **Rápido:** 120 cuadros, 24 Mb/s | referencia |
| **Equilibrado:** 60 cuadros, 16 Mb/s | unos 95 mA menos |
| **Ahorro:** 30 cuadros, 8 Mb/s, 600 × 480 | unos 125 mA menos |
| Imagen quieta, en cualquier modo | unos 135 mA menos |

La tablet solo muestra 60 imágenes por segundo, así que «Rápido» apenas gana 2 ms. Puedes repetir la prueba con [`consumo.py`](codigo/pruebas/consumo.py).

## Qué necesitas

- **Windows 11** y una tarjeta **NVIDIA** (el video se comprime con NVENC).
- **[Apollo](https://github.com/ClassicOldSong/Apollo)** instalado: Croac usa su controlador de monitor virtual, SudoVDA.
- Una tablet **Android** con la **depuración USB** activada.
- **[Git para Windows](https://git-scm.com/download/win)**, para compilar la app de la tablet.

> [!IMPORTANT]
> Solo está probado en una **Lenovo TB-8505X** (800 × 1280) con LineageOS 18.1. Las medidas de las zonas son fijas: para otra tablet, u otra zona dañada, cambia [`Position.java`](codigo/android/src/local/monitortablet/Position.java), y en la PC, las de [`Display.cs`](codigo/pc/Display.cs) y [`Program.cs`](codigo/pc/Program.cs).

## Instalación

1. Descarga las herramientas (unos 500 MB, cada una de su página oficial):

   ```powershell
   powershell -ExecutionPolicy Bypass -File codigo\preparar.ps1
   ```

2. Compila la app de la tablet, desde Git Bash:

   ```bash
   bash codigo/android/build.sh
   ```

3. Compila Croac y cópialo a su carpeta:

   ```powershell
   codigo\pc\build.cmd
   copy codigo\build\pc\Croac.exe programa\
   ```

4. Conecta la tablet por USB, acepta el permiso de depuración e instala la app:

   ```powershell
   programa\adb.exe install codigo\build\MonitorTablet.apk
   ```

5. Abre `programa\Croac.exe`. La tablet se enciende y aparece como monitor en unos segundos.

**Opcional, para ver FPS y temperatura del procesador:** en una consola de administrador,

```powershell
powershell -ExecutionPolicy Bypass -File codigo\instalar-sensores.ps1 -User "$env:USERDOMAIN\$env:USERNAME"
```

Instala el controlador PawnIO y un lector que corre como administrador. Está separado de Croac para que el programa principal no necesite esos permisos.

## Cómo funciona

```mermaid
flowchart LR
  A[Monitor virtual<br>SudoVDA] --> B[Captura<br>DXGI] --> C[H.264<br>NVENC] -->|USB| D[Decodificador<br>de la tablet]
  E[Sonido de<br>los programas] -->|USB, sin comprimir| F[Audífonos]
  G[Sensores] -->|USB| H[Panel de datos]
  D -.->|toques| A
```

- **Imagen:** se envía solo cuando algo cambia de verdad, y la tablet confirma cada cuadro para que nunca se forme cola. Con la imagen quieta, el decodificador descansa.
- **Cursor:** viaja aparte del video y se dibuja como una capa propia, así que se siente pegado al ratón.
- **Giro:** el monitor virtual se rota en lugar de quitarse y volver a crearse. Por eso Windows no reacomoda tus ventanas.
- **Sonido:** se toma de los programas antes de los efectos de la salida de Windows. El volumen de Windows viaja aparte y se aplica al final, sin perder calidad. La velocidad se corrige menos de un 0.05 % para que los relojes de la PC y la tablet no se separen.

## Carpetas

| Carpeta | Contenido |
|---|---|
| [`codigo/pc`](codigo/pc) | Programa de Windows, en C# |
| [`codigo/android`](codigo/android) | App de la tablet, en Java y sin Android Studio |
| [`codigo/sensores`](codigo/sensores) | Lector de FPS y temperatura |
| [`codigo/pruebas`](codigo/pruebas) | Pruebas de retraso, consumo, giro, táctil y sonido |
| `programa` | Aquí queda Croac listo para usar |

## Bueno saberlo

- El contenido protegido, como Netflix, se ve en negro: es su protección contra capturas, y Croac no la toca.
- Todo pasa por el cable. Croac solo sale a internet para medir el ping del panel.
- Si la tablet no reconoce audífonos de cable en un Android genérico (GSI): *Phh Treble Settings > Misc features > Use alternate way to detect headsets*, y reiníciala.

## Gracias a

[Apollo y SudoVDA](https://github.com/ClassicOldSong/Apollo) · [FFmpeg](https://ffmpeg.org) · [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) · [PresentMon](https://github.com/GameTechDev/PresentMon) · [PawnIO](https://pawnio.eu) · [LineageOS](https://lineageos.org)

<p align="center"><img src="codigo/icono/croac.png" width="72" alt=""><br><sub>Ninguna tablet debería acabar en un cajón. 🐸</sub></p>
