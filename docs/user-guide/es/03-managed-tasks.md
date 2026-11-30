# Tareas administradas

Una **tarea administrada** es un programa que StartAsAdmin inicia por usted al iniciar sesión. Cada tarea tiene:

| Opción | Significado |
|---|---|
| Programa | Ruta completa del programa, más argumentos y carpeta de trabajo opcionales. |
| Cuenta | Con qué cuenta se ejecuta: su cuenta de administrador (recomendado), el usuario que inicia sesión o SYSTEM. |
| Ejecutar con privilegios elevados | Lo inicia con derechos de administrador, **sin aviso de UAC**. |
| Modo de inicio | *Servicio* (visible en su escritorio) o *Programador de tareas* (solo en segundo plano). |
| Retraso | Segundos de espera tras iniciar sesión antes de iniciarlo. |
| Activada | Las tareas desactivadas se conservan pero no se inician. |

Para editar se necesitan el **modo administrador** y el servicio en ejecución.

## Añadir una tarea (asistente)

Haga clic en **Añadir tarea**. El asistente tiene cinco pasos:

1. **Programa**: haga clic en **Examinar…** y elija el programa (p. ej. `C:\Program Files\Hardware Monitor\Monitor.exe`).
   El nombre se rellena solo. Añada argumentos como `/min` si el programa los admite.
2. **Cuenta**: deje **Una cuenta concreta** y elija su cuenta de administrador. Si su contraseña aún no está guardada,
   escríbala aquí; se verifica con Windows. Deje marcada la opción **Ejecutar con privilegios elevados**.
3. **Modo de inicio**: deje **Servicio de StartAsAdmin** para todo lo que tenga ventana o icono en la bandeja.
   Elija **Programador de tareas de Windows** solo para herramientas en segundo plano (vea más abajo).
4. **Tiempo**: el retraso tras iniciar sesión. El valor predeterminado 0 inicia el programa enseguida; añada unos segundos para los programas que no necesita de inmediato.
5. **Revisión**: compruebe el resumen. Deje marcada **Iniciarla ahora para probar** para probarla al momento.
   Haga clic en **Guardar tarea**.

## Prueba

**Prueba** inicia la tarea ahora mismo, en su sesión, exactamente como se iniciaría al iniciar sesión. Si no aparece ningún
aviso de UAC y el programa se abre, el inicio de sesión también funcionará. El resultado aparece en la parte inferior de la
ventana y en *Inicios recientes* del Panel.

## Orden y retrasos

Las tareas se inician cuando ha pasado su retraso, contado desde el inicio de sesión. Cuando dos tareas tienen el mismo
retraso, el orden de la lista decide cuál se inicia primero. Para cambiarlo, arrastre una tarea por su tarjeta (el
asa **⋮⋮** de la izquierda) y suéltela donde aparece la línea, o use las flechas (**↑ / ↓**).

## Modo Servicio frente a modo Programador de tareas

| | Servicio (recomendado) | Programador de tareas |
|---|---|---|
| Aviso de UAC | ninguno | ninguno |
| Ventanas e iconos de la bandeja | **visibles** | **no visibles** cuando se ejecuta con otra cuenta |
| Se ejecuta como el usuario que inicia sesión | sí | no |
| Tiempos en el panel | inicio + tiempo hasta estar listo | solo el inicio |

El Programador de tareas ejecuta los programas de otra cuenta en una sesión oculta, así que una aplicación de bandeja
se ejecutaría pero nunca la vería. Úselo solo para herramientas sin interfaz de usuario.

## Comprobación de seguridad: "un usuario estándar puede cambiar lo que ejecuta esta tarea"

El servicio inicia los programas como administrador. Si un usuario estándar pudiera cambiar lo que se ejecuta, cualquiera
podría cambiarlo por otra cosa y obtener derechos de administrador. Por eso StartAsAdmin **rechaza** una tarea cuando
un usuario estándar puede cambiar:

- el **archivo del programa** o su carpeta (por ejemplo, porque está en *Descargas* o en el *Escritorio*);
- un **script o biblioteca indicado en los argumentos**, como `cmd.exe /c C:\Users\usted\start.bat`,
  `powershell -File …\script.ps1` o `rundll32 …\plugin.dll,Start`, aunque el propio programa sea una
  herramienta de Windows de confianza. Esto incluye un script que aún no existe en una carpeta en la que un usuario puede escribir;
- una **carpeta de trabajo** indicada expresamente (Windows también busca DLL ahí);
- cualquier cosa en un **recurso compartido de red** (`\\servidor\…`), o una dirección web pasada a un intérprete de scripts como `mshta`.

La comprobación se hace al revisar la tarea y de nuevo antes de **cada** inicio, así que también se detecta un script que
más tarde pase a poder modificarse.

La mejor solución: instale el programa y sus scripts en `C:\Program Files`. Si de verdad es necesario, marque **"Entiendo
el riesgo: iniciarla de todos modos"** en el paso Revisión.

Cuando permite una tarea así, StartAsAdmin recuerda una huella (hash SHA-256) del programa y de cualquier
script que ejecute. Antes de cada inicio comprueba la huella y mantiene los archivos bloqueados mientras el programa
se inicia, para que nadie pueda sustituirlos entretanto.

Si el programa tiene **firma digital**, StartAsAdmin también recuerda el editor. Una actualización firmada
correctamente por el mismo editor, para el mismo programa, se acepta sin que usted haga nada. En los programas sin
firma, una actualización no supera la comprobación (*ha cambiado desde que un administrador lo permitió*): abra la tarea en el
asistente y guárdela de nuevo para aceptar la nueva versión.

El paso Revisión también muestra **notas** que no bloquean la tarea: el programa es un intérprete de scripts (cmd,
PowerShell, rundll32…) que ejecuta lo que diga su comando; un archivo de datos en los argumentos (un registro o un archivo
de configuración) puede modificarlo un usuario estándar; o la tarea procede de un elemento de inicio **por usuario**, que cualquier
programa que ejecute podría haber añadido. El asistente de configuración muestra las mismas notas junto a cada programa que
ofrece mover. Mantenga esas tareas solo si reconoce el comando.

## Editar, desactivar, eliminar

- **Editar** (lápiz) vuelve a abrir el asistente con la configuración actual.
- El **interruptor** de la izquierda activa o desactiva una tarea sin eliminarla.
- **Eliminar** quita la tarea (y su entrada del Programador de tareas, si la tiene).

Cada tarea muestra **Cambiada por** con la cuenta de administrador y la hora del último guardado. Cada guardado y cada
eliminación también se registran en *Visor de eventos → Registros de Windows → Aplicación*, origen **Otools.net.StartAsAdmin**
(eventos 2001 y 2002), con lo que cambió (este texto del registro está en inglés). Un cambio que usted no hizo es motivo para investigar.
