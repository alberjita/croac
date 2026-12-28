# Encender la tablet mientras carga

**Qué pasa:** con la tablet apagada y el cable puesto se ve el símbolo de carga, pero el botón no la enciende. Hay que quitar el cable.

La pantalla, además, se queda iluminada en negro.

**Por qué:** en ese momento corre un programa pequeño que atiende el botón. Las versiones genéricas de LineageOS 18.1 (GSI de phh) lo arrancan en los equipos MediaTek sin el permiso `SYS_BOOT`, así que no puede reiniciar la tablet para encenderla, ni apagarla cuando quitas el cable.

**Qué hace este arreglo:** lo arranca con ese permiso y añade un vigilante que solo trabaja con la tablet apagada y cargando:

- La enciende con una pulsación corta.
- La enciende cuando se enciende la PC. Hace falta que la PC siga dando corriente por el USB estando apagada. Con un cargador de pared no se enciende sola.
- Apaga la luz de la pantalla a los pocos segundos.

Si no quieres que se encienda con la PC, quita de `croac-boton.sh` el bloque que empieza en «Con la PC apagada».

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
