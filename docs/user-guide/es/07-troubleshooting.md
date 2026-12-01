# Solución de problemas

## "El servicio de StartAsAdmin no está en ejecución"

Abra **Configuración → Servicio de StartAsAdmin**. Si indica *No instalado*, ejecute el asistente de configuración. Si indica
*Detenido*, reinicie StartAsAdmin como administrador y haga clic en **Iniciar**. También puede comprobarlo en
*services.msc → Otools.net StartAsAdmin*.

## Un programa no se inició al iniciar sesión

Una notificación *No se pudo iniciar …* se lo indica en el momento, con el motivo.

1. Abra **Panel → Inicios recientes** y lea la columna *Resultado*.
2. Use **Prueba** en la tarea: inicia el programa exactamente como al iniciar sesión y muestra cualquier error.

| Mensaje | Qué hacer |
|---|---|
| *Windows rechazó las credenciales…* / *el nombre de usuario o la contraseña no son correctos* | La contraseña de administrador cambió. Actualícela en **Configuración → Cuentas**. |
| *No hay ninguna contraseña guardada para…* | Añada la cuenta en **Configuración → Cuentas**. |
| *Bloqueado por seguridad: un usuario estándar podría cambiar lo que ejecuta esta tarea* | El resto del mensaje indica el archivo o la carpeta. Mueva el programa, el script de sus argumentos o la carpeta de trabajo a `C:\Program Files`, o permítalo expresamente en el paso Revisión del asistente de tareas. |
| *Bloqueado por seguridad: '…' ha cambiado desde que un administrador lo permitió* | La tarea se permitió desde una ubicación no segura y su programa o script cambió. Si lo actualizó usted, abra la tarea y guárdela de nuevo; si no, trátelo como un ataque. |
| *Bloqueado por seguridad: … guárdela de nuevo para confirmar el programa* | La tarea se permitió desde una ubicación no segura en una versión anterior. Ábrala en el asistente y guárdela una vez. |
| *La lista de tareas se modificó fuera de StartAsAdmin* | Reinicie el servicio (**Configuración → Detener / Iniciar**): aparta la lista y el Panel explica qué hacer. |
| *…no es administrador, así que … no puede ejecutarse con privilegios elevados* | Elija su cuenta de administrador para esta tarea en lugar del usuario que inicia sesión. |
| *Windows no pudo iniciar…* | Compruebe la ruta del programa; puede que se haya movido o desinstalado. |

Los mensajes de los inicios al iniciar sesión se escriben en el idioma de presentación de Windows; los de **Prueba**, en el idioma de la aplicación.

## El Panel indica "Lista de tareas en cuarentena"

Cuando el servicio se inicia, comprueba que solo Windows y los administradores pueden cambiar su carpeta de datos
(`C:\ProgramData\Otools.net\StartAsAdmin`) y que la lista de tareas sigue coincidiendo con la huella que el servicio
guardó con ella. Si un usuario estándar pudo cambiar la lista (por ejemplo, porque un programa creó esa
carpeta antes de instalar StartAsAdmin), o alguien editó el archivo a mano, el servicio aparta la lista
a `tasks.json.quarantined-<fecha>`, no inicia nada de ella y repara los permisos de la carpeta.
Cambie siempre las tareas mediante la aplicación: editar o restaurar `tasks.json` a mano también provoca esto.

1. Abra **Tareas administradas** y vuelva a crear las tareas que quiera. Si quiere ver qué contenía, mire primero el
   archivo en cuarentena (como administrador) y desconfíe de las entradas que no reconozca.
2. Elimine el archivo en cuarentena como administrador para quitar la advertencia.
3. Considere analizar el equipo en busca de malware: puede que algo haya intentado obtener derechos de administrador.

## Aviso rojo: "Variables de entorno sospechosas"

StartAsAdmin encontró variables como `COR_PROFILER_PATH`, `CORECLR_PROFILER_PATH` o `DOTNET_STARTUP_HOOKS`.
Cuando un programa se inicia como administrador, Windows le pasa el entorno de su perfil de usuario, que cualquier
programa que ejecute puede cambiar; estas variables hacen que .NET cargue código adicional en él. Salvo que las haya definido usted
(los desarrolladores a veces lo hacen, para herramientas de perfilado), elimínelas en *Propiedades del sistema → Variables de entorno*,
cierre StartAsAdmin y analice el equipo en busca de malware antes de cambiar cualquier tarea.

## El aviso de administrador muestra otro StartAsAdmin.exe

Una vez instalado StartAsAdmin, **Reiniciar como administrador** inicia la copia instalada en
`C:\Program Files\Otools.net\StartAsAdmin` en lugar de una copia en Descargas o en el Escritorio, porque otro programa podría
haber sustituido una copia que esté ahí. Una copia de la misma versión o más reciente, como una que acaba de descargar,
sí se inicia a sí misma, para poder actualizar o reparar la instalación.

## Sigo recibiendo un aviso de UAC al iniciar sesión

Probablemente el elemento de inicio original sigue activado. Abra **Elementos de inicio**, busque el programa y
**desactívelo** (o elimínelo). Las tareas administradas nunca provocan por sí mismas un aviso de UAC.

## El programa se ejecuta pero no lo veo

Compruebe el modo de inicio de la tarea. En el modo **Programador de tareas**, los programas que se ejecutan con otra cuenta son invisibles.
Edite la tarea y elija **Servicio de StartAsAdmin**.

## ¿Dónde están los registros?

| Qué | Dónde |
|---|---|
| Mensajes del servicio (en inglés) | *Visor de eventos → Registros de Windows → Aplicación*, origen **Otools.net.StartAsAdmin** |
| Errores de la aplicación | `%LOCALAPPDATA%\Otools.net\StartAsAdmin\logs\app-errors.log` |
| Elementos de inicio eliminados (copias de seguridad) | `%LOCALAPPDATA%\Otools.net\StartAsAdmin\Backups` |
| Lista de tareas e historial de inicios (solo administradores) | `C:\ProgramData\Otools.net\StartAsAdmin` |

## Desinstalar por completo

1. **Configuración → Desinstalar** (modo administrador).
2. Deje marcada **Volver a activar los elementos de inicio originales** y marque **Eliminar también la lista de tareas, el historial
   de inicios y las contraseñas guardadas**.
3. Cierre StartAsAdmin. Lo único que queda son su propia configuración de la aplicación y las copias de seguridad de los elementos
   de inicio eliminados en `%LOCALAPPDATA%\Otools.net\StartAsAdmin`; elimine esa carpeta a mano si no los necesita.

**"Windows aún no ha terminado de quitar el servicio anterior"** al instalar justo después de desinstalar:
cierre la consola Servicios, el Visor de eventos y el Administrador de tareas (mantienen abierto el servicio antiguo) e
inténtelo de nuevo, o reinicie Windows.
