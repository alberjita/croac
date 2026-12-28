#!/system/bin/sh
# Trabaja solo con la tablet apagada y cargando. Va en /vendor/etc/
# 1) la enciende con una pulsacion corta  2) la enciende cuando se enciende la PC  3) apaga la luz de la pantalla
di() { echo "croac: $1" > /dev/kmsg; }
encender() { di "encender por $1"; /system/bin/reboot; sleep 30; }

# El programa de carga pone la pantalla en negro, pero nadie apaga su luz: se queda como la dejo el arranque.
luz=/sys/class/leds/lcd-backlight/brightness
( echo 60 > $luz; sleep 15; echo 0 > $luz; di "luz $(cat $luz)" ) &

# Con la PC apagada el puerto da corriente pero nadie saluda; al encenderla, el USB se configura otra vez.
# Se espera un poco para no confundirlo con el saludo de una PC que ya estaba encendida.
(
    sleep 15
    while :; do
        m="espera PC $(cat /proc/uptime)"
        ( sleep 1; di "$m" ) &
        [ "$(cat /dev/kmsg 2>/dev/null | awk -v m="$m" 'index($0, m) { f = 1; next } f && /USB_STATE=CONFIGURED/ { print "si"; exit }')" = si ] && encender PC
        sleep 1
    done
) &

g=/system/bin/getevent
d=
for e in /dev/input/event*; do case "$($g -pl $e 2>/dev/null)" in *kpd*KEY_POWER*|*pwrkey*|*gpio*KEY_POWER*) d=$e; break;; esac; done
di "boton en ${d:-todos}"
while :; do
    # De uno en uno: getevent guarda lo que escribe y con una tuberia el aviso llegaria tarde.
    case "$($g -lqc 1 $d 2>/dev/null)" in
        *KEY_POWER*DOWN*) encender boton;;
        "") sleep 1;;
    esac
done
