#!/system/bin/sh
# Enciende la tablet con una pulsacion corta cuando esta apagada y cargando. Va en /vendor/etc/
g=/system/bin/getevent
d=
for e in /dev/input/event*; do case "$($g -pl $e 2>/dev/null)" in *kpd*KEY_POWER*|*pwrkey*|*gpio*KEY_POWER*) d=$e; break;; esac; done
echo "croac: boton en ${d:-todos}" > /dev/kmsg
while :; do
    # De uno en uno: getevent guarda lo que escribe y con una tuberia el aviso llegaria tarde.
    case "$($g -lqc 1 $d 2>/dev/null)" in
        *KEY_POWER*DOWN*) echo "croac: encender" > /dev/kmsg; /system/bin/reboot; sleep 30;;
        "") sleep 1;;
    esac
done
