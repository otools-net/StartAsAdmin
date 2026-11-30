# Panel

El panel muestra cuánto tardó el inicio, de forma parecida al Administrador de tareas.

## Mosaicos

| Mosaico | Significado |
|---|---|
| **Último arranque** | Tiempo total de arranque que Windows midió en el último inicio (y cuándo apareció el escritorio). |
| **Todos los programas listos** | Tiempo desde su último inicio de sesión hasta que el último programa administrado estuvo listo. |
| **Tareas activadas** | Tareas administradas que se inician en cada inicio de sesión. |
| **Errores (7 días)** | Inicios que no tuvieron éxito en la última semana. |

## Programas tras el último inicio de sesión

Una barra por programa administrado: cuánto tiempo después de iniciar sesión estuvo **listo** (su ventana podía responder).
Los programas sin ventana cuentan como listos cuando se inician. La barra más larga es el programa más lento.

Consejo: si el inicio de sesión se nota lento, aumente el retraso de los programas que no necesita de inmediato.

## Historial de duración del arranque

Los últimos arranques que registró Windows. Estas cifras proceden del propio registro *Diagnostics-Performance* de Windows
(evento 100). Windows no registra todos los arranques (por ejemplo, tras un inicio rápido), así que es normal que falten algunos.

## Inicios recientes

Cada inicio de una tarea administrada, incluidas las **pruebas**: cuándo ocurrió, cuánto tardó el programa en
estar listo (*Tiempo de inicio*), cuánto tiempo después de iniciar sesión estuvo listo y el resultado. Cuando un inicio falla, la
columna *Resultado* le indica por qué (por ejemplo, una contraseña incorrecta o un programa bloqueado por seguridad).
