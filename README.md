<p align="center"><img src="imagenes/portada.png" alt="Croac: control de segundas pantallas recicladas"></p>

<p align="center">
  <img src="https://img.shields.io/badge/Windows-11-6FD361?style=flat-square&labelColor=1B211C" alt="Windows 11">
  <img src="https://img.shields.io/badge/Android-8%20o%20superior-6FD361?style=flat-square&labelColor=1B211C" alt="Android 8 o superior">
  <img src="https://img.shields.io/badge/conexi%C3%B3n-USB-6FD361?style=flat-square&labelColor=1B211C" alt="Conexión USB">
  <img src="https://img.shields.io/badge/hecho%20con-C%23%20y%20Java-6FD361?style=flat-square&labelColor=1B211C" alt="Hecho con C# y Java">
</p>

**Croac convierte una tablet vieja, incluso con la pantalla rota, en un segundo monitor de Windows por cable USB.**

Nació para rescatar una tablet con un cuarto de la pantalla dañado. En vez de tirarla, Croac apaga esa parte, usa la que está a su lado para mostrar los datos de la PC y convierte la mitad sana en un monitor táctil de verdad. Windows solo ve el trozo que funciona, así que ninguna ventana se pierde en la zona rota.

Sirve para otras tablets y teléfonos: **[sigue la guía](#guía-recicla-tu-pantalla)**.

<p align="center"><img src="imagenes/croac.gif" alt="Los diez estilos del panel, uno tras otro" width="330"></p>

## Qué hace

- 🖥️ **Monitor extra por USB.** 60 imágenes por segundo, táctil, sin wifi y sin cuentas.
- 🩹 **Para cualquier pantalla.** Marcas lo que está roto y Croac reparte el resto.
- 🐸 **Panel de la PC.** CPU, GPU, RAM, temperaturas, FPS, música, internet con electrocardiograma y batería de la tablet.
- 🎨 **10 estilos.** Se cambian con un toque.
- 🔄 **4 posiciones.** Al girar la tablet, la zona rota queda siempre apagada y tus ventanas no se encogen.
- 🎧 **Sonido en los audífonos de la tablet.** Bluetooth o de cable, cada uno con su volumen, y todos siguen al volumen de Windows.
- 🎚️ **Video a tu gusto.** Resolución, 30, 60 o 120 cuadros por segundo, y un modo que ahorra batería.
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
| **Ahorro:** 30 cuadros, 8 Mb/s | unos 125 mA menos |
| Imagen quieta, en cualquier modo | unos 135 mA menos |

La tablet solo muestra 60 imágenes por segundo, así que «Rápido» apenas gana 2 ms. Puedes repetir la prueba con [`consumo.py`](codigo/pruebas/consumo.py).

## Guía: recicla tu pantalla

### 1. Prepara lo que no es Croac

- Usa una tablet o un teléfono con **Android 8 o superior**, depuración USB y un cable que transmita datos. No sirve para iPad ni iPhone.
- Cambiarle el sistema es opcional: Croac se instala igual en el Android de fábrica. Uno limpio, como LineageOS, ayuda si el equipo va lento o su Android es muy viejo, pero cada modelo tiene su propio método y algunos no lo permiten.
- Activa la depuración USB en sus opciones de desarrollador.
- Instala [Apollo](https://github.com/ClassicOldSong/Apollo) en tu PC con Windows 11: trae el controlador del monitor virtual.
- Instala [Git para Windows](https://git-scm.com/download/win).

### 2. Compila Croac

Descarga este repositorio y abre **Git Bash** en su carpeta.

1. Baja las herramientas. Son unos 500 MB, cada una de su página oficial, y solo se hace una vez:

   ```bash
   powershell -ExecutionPolicy Bypass -File codigo/preparar.ps1
   ```

2. Compila la app de la tablet y el programa de Windows:

   ```bash
   bash codigo/android/build.sh
   cmd //c "codigo\pc\build.cmd"
   ```

3. Junta todo en la carpeta `programa`:

   ```bash
   cp codigo/build/pc/Croac.exe programa/
   cp codigo/build/MonitorTablet.apk programa/Croac.apk
   ```

Esa carpeta es todo lo que Croac necesita. Puedes moverla a donde quieras.

### 3. Conecta la tablet

1. Abre `programa\Croac.exe`. Aparece una rana junto al reloj: haz clic en ella.
2. Conecta la tablet por USB y acepta en ella el permiso de depuración. Marca «Permitir siempre».
3. En la página **Mi tablet**, Croac dirá qué equipo encontró. Pulsa **Instalar en la tablet**.

En unos segundos la tablet se enciende como segundo monitor. Croac lee su resolución: no hay que escribir medidas en ningún sitio.

### 4. Marca la parte rota

Si la pantalla está sana, salta este paso.

<table><tr>
<td><img src="imagenes/cuadricula.png" alt="Cuadrícula numerada del 1 al 96 en la pantalla de la tablet" width="230"></td>
<td><img src="imagenes/mi-tablet.png" alt="Página Mi tablet: cuadros rotos en negro, Windows en azul y datos en verde"></td>
</tr></table>

1. En **Mi tablet**, pulsa **Ver los números en la tablet**. Toda la pantalla se llena de cuadros numerados.
2. Mira qué números no se ven bien y haz clic en esos mismos cuadros en la PC. Puedes arrastrar para marcar varios.
3. Croac enseña al momento cómo quedaría: **azul** para el monitor de Windows, **verde** para los datos y **negro** para lo roto, que no se usa nunca.
4. Pulsa **Aplicar**.

Croac prueba todos los rectángulos sanos y se queda con la mejor pareja: el mayor sitio posible para Windows y uno legible para los datos. Si solo quieres un monitor, apaga **Mostrar los datos de la PC** y Windows ocupará toda la parte sana.

Las marcas se guardan para cada tamaño de pantalla, así que puedes alternar entre equipos distintos.

### 5. Colócala a tu gusto

- **Girar:** en **Pantalla**, o con la flecha de la tablet. Hay cuatro posiciones y la parte rota queda siempre apagada.
- **Sitio del monitor:** ponlo donde quieras en *Configuración de Windows > Pantalla*. Croac no lo mueve.
- **Estilo del panel:** en **Estilos**, o con los cuatro cuadritos de la tablet.
- **Tamaño de letra:** en **Panel de datos**, del 80 % al máximo que cabe. La tablet mide ese máximo con los datos más anchos: va del 140 al 200 %, según el estilo y la posición. Con letra grande, los nombres largos se recortan antes.

### 6. Ajusta el video

En **Video** elige un modo:

| Modo | Cuándo usarlo |
|---|---|
| **Equilibrado** | Para casi todo |
| **Ahorro** | Si la batería de la tablet baja estando enchufada, o si va justa de potencia |
| **Rápido** | Si quieres rascar los últimos 2 ms |

La **resolución** cambia el tamaño del escritorio: más baja, la letra se ve más grande; más alta, caben más cosas. Algunos navegadores no se encogen lo suficiente (Opera GX pide 660 puntos de ancho) y se salen por la derecha. Por eso una de las opciones es siempre la más baja en la que caben. Los modos no cambian la resolución.

**Alta nitidez** define más las letras y los videos sin cambiarles el tamaño. En pantallas grandes sube a la vez los puntos y la escala de Windows. Si el espacio de trabajo es menor de 800 × 600, Windows no admite esa escala: entonces la PC amplía la imagen y la enfoca antes de enviarla.

Croac comprime el video con la tarjeta gráfica (NVIDIA, AMD o Intel). Si no hay ninguna compatible, usa el procesador.

### 7. Sonido en los audífonos (opcional)

En **Audífonos**, enciende el Bluetooth de la tablet, pulsa **Buscar audífonos** y conéctalos. Los de cable funcionan al enchufarlos. El volumen de Windows manda sobre todo, y cada aparato tiene además el suyo.

### 8. FPS y temperatura del procesador (opcional)

En una consola de PowerShell **como administrador**:

```powershell
powershell -ExecutionPolicy Bypass -File codigo\instalar-sensores.ps1 -User "$env:USERDOMAIN\$env:USERNAME"
```

Instala el controlador PawnIO y un lector aparte, para que Croac no necesite permisos de administrador.

### 9. Al apagar la PC

En **Pantalla** decides qué hace la tablet cuando la PC se va:

- **Suspender la tablet con la PC** (activado): al apagar, reiniciar o suspender la PC, la tablet apaga su pantalla, como si pulsaras una vez su botón. Despierta sola cuando vuelve la PC.
- **Apagar la tablet del todo** (desactivado): si la PC se apaga dentro del horario que elijas, de 19:00 a 6:00 si no lo cambias, la tablet también se apaga. Un reinicio solo la suspende. Para encenderla hay que usar su botón, salvo que instales [este añadido](codigo/android/encendido), que la enciende con la PC en algunas tablets MediaTek.

### Si algo falla

| Qué pasa | Qué hacer |
|---|---|
| Croac no ve la tablet | Usa un cable que transmita datos y revisa la depuración USB |
| Pide aceptar el permiso | Desbloquea la tablet: el aviso sale en su pantalla |
| No se instala la app | Desbloquea la tablet. En algunas marcas hay que activar también «Instalar por USB» |
| La imagen se congela | **Video > Reconectar imagen** |
| Quieres usar otro equipo | **Mi tablet > Usar otra tablet**, y conéctalo |
| Apagada y cargando, no enciende con su botón o queda iluminada en negro | Le pasa a algunas tablets MediaTek con LineageOS genérico. Mira [`codigo/android/encendido`](codigo/android/encendido) |
| El cursor salta a la tablet aunque no esté encima de ella | **Configuración > Sistema > Pantalla > Varias pantallas**: desmarca «Facilitar el movimiento del cursor entre pantallas» |
| El video o la página se corta por la derecha | Maximiza la ventana o ponla a pantalla completa: Croac la ajusta al ancho de la tablet |
| Otra cosa | Mira `programa\registro.txt` |

> [!NOTE]
> **Qué está probado:** una Lenovo TB-8505X (800 × 1280, Android 11) con tarjeta NVIDIA, y en esa misma tablet, pantallas simuladas de 1200 × 2000 y 1280 × 800 y la compresión con el procesador. Con AMD, Intel y otras versiones de Android debería funcionar, pero aún no se ha probado. Si lo intentas, cuéntalo en un *issue*.

## Cómo funciona

```mermaid
flowchart LR
  A[Monitor virtual<br>SudoVDA] --> B[Captura<br>DXGI] --> C[H.264<br>tarjeta gráfica] -->|USB| D[Decodificador<br>de la tablet]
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
- El arreglo de [`codigo/android/encendido`](codigo/android/encendido) es solo para tablets MediaTek con LineageOS genérico. Lo demás no depende del modelo.
- Todo pasa por el cable. Croac solo sale a internet para medir el ping del panel.
- Si la tablet no reconoce audífonos de cable en un Android genérico (GSI): *Phh Treble Settings > Misc features > Use alternate way to detect headsets*, y reiníciala.

## Gracias a

[Apollo y SudoVDA](https://github.com/ClassicOldSong/Apollo) · [FFmpeg](https://ffmpeg.org) · [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) · [PresentMon](https://github.com/GameTechDev/PresentMon) · [PawnIO](https://pawnio.eu) · [LineageOS](https://lineageos.org)

<p align="center"><img src="codigo/icono/croac.png" width="72" alt=""><br><sub>Ninguna tablet debería acabar en un cajón. 🐸</sub></p>
