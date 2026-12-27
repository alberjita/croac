# El botón no enciende la tablet mientras carga

**Qué pasa:** con la tablet apagada y el cable puesto se ve el símbolo de carga, pero el botón no la enciende. Hay que quitar el cable.

**Por qué:** en ese momento corre un programa pequeño que atiende el botón. Las versiones genéricas de LineageOS 18.1 (GSI de phh) lo arrancan en los equipos MediaTek sin el permiso `SYS_BOOT`, así que no puede reiniciar la tablet para encenderla, ni apagarla cuando quitas el cable.

**Qué hace este arreglo:** lo arranca con ese permiso y añade un vigilante para que baste una pulsación corta. Solo actúa con la tablet apagada y cargando.

Probado en una Lenovo TB-8505X con LineageOS 18.1. En otros equipos revisa antes que exista el servicio `gsicharger` en `/system/etc/init/hw/init.rc`.

## Instalar

Activa **Opciones de desarrollador > Rooted debugging** en la tablet y, desde esta carpeta:

```
adb root
adb shell mount -o remount,rw /vendor
adb push croac-encendido.rc /vendor/etc/init/croac-encendido.rc
adb push croac-boton.sh /vendor/etc/croac-boton.sh
adb shell chmod 644 /vendor/etc/init/croac-encendido.rc /vendor/etc/croac-boton.sh
adb shell restorecon /vendor/etc/init/croac-encendido.rc /vendor/etc/croac-boton.sh
adb shell mount -o remount,ro /vendor
```

Al terminar, desactiva **Rooted debugging**.

## Quitar

Con el mismo acceso, monta `/vendor` igual y borra esos dos archivos.
