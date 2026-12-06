# Configuración

## Tema

Seguir a Windows (**Igual que Windows**) o usar siempre **Claro** u **Oscuro**.

## Idioma

StartAsAdmin y esta guía están disponibles en **English**, **Español** y **Русский**. **Igual que Windows** usa
el idioma de presentación de Windows, o inglés si StartAsAdmin no está traducido a él. Después de elegir un idioma,
StartAsAdmin ofrece reiniciarse, porque el nuevo idioma se usa a partir del siguiente inicio. Los mensajes del servicio
(por ejemplo, por qué se bloqueó una tarea) siguen el idioma de la aplicación.

## Notificación al iniciar sesión

Cuando el servicio inicia sus programas al iniciar sesión, Windows muestra la notificación **StartAsAdmin está en
ejecución** con el número de programas que inicia, para que sepa que StartAsAdmin funciona. Desactive **Notificación
al iniciar sesión** si no la quiere. Si un programa **no se puede iniciar**, siempre se le notifica (*No se pudo
iniciar …* con el motivo), sea cual sea esta opción. Haga clic en una notificación para abrir StartAsAdmin. La opción
es de su cuenta de Windows.

## Área de notificación

StartAsAdmin puede esperar en el área de notificación, junto al reloj, en lugar de en la barra de tareas:

- **Minimizar al área de notificación**: al minimizar la ventana, desaparece de la barra de tareas y el icono de
  StartAsAdmin aparece en el área de notificación.
- **Cerrar al área de notificación**: al cerrar la ventana, StartAsAdmin sigue en ejecución en el área de
  notificación. La primera vez, una notificación se lo indica.

Haga clic en el icono para volver a abrir la ventana. Para salir de StartAsAdmin, haga clic con el botón derecho en
el icono y elija **Salir**. Las dos opciones están activadas al empezar a usar StartAsAdmin. Desactívelas si quiere
que los botones de la ventana la minimicen y la cierren como siempre. Si vuelve a iniciar StartAsAdmin mientras está
en ejecución, se muestra la ventana abierta en lugar de abrirse una segunda. Sus programas se inician al iniciar sesión
aunque StartAsAdmin no esté abierto, porque los inicia el servicio. Estas opciones son de su cuenta de Windows.

## Servicio de StartAsAdmin

Muestra si el servicio está instalado y en ejecución. En modo administrador puede:

- **Instalar / actualizar**: copia la versión actual en `C:\Program Files\Otools.net\StartAsAdmin` y
  (vuelve a) registrar el servicio. Úselo después de descargar una versión nueva.
- **Iniciar / Detener**: detenido significa que sus tareas **no** se iniciarán al iniciar sesión.
- **Desinstalar**: quita el servicio, sus tareas del Programador de tareas, el acceso directo del menú Inicio y la carpeta del
  programa en Program Files (si desinstala desde esa copia, la carpeta se elimina al cerrar StartAsAdmin).
  El cuadro de diálogo ofrece dos opciones:
  - **Volver a activar los elementos de inicio originales** (marcada): los programas que movió a StartAsAdmin vuelven a
    iniciarse con Windows como antes (con su aviso de contraseña habitual). Los elementos que ya volvió a activar usted, o que
    ya no existen, no se tocan.
  - **Eliminar también la lista de tareas, el historial de inicios y las contraseñas guardadas** (sin marcar): déjela sin marcar para
    conservarlo todo para una reinstalación.
- **Ejecutar el asistente de configuración**: de nuevo la configuración guiada.

## Cuentas

Cuentas cuya contraseña ha guardado el servicio. Las contraseñas:

- se verifican con Windows antes de guardarse (un error de escritura se indica enseguida);
- se cifran para que solo el servicio (SYSTEM) pueda leerlas;
- nunca se vuelven a mostrar.

Haga clic en **Añadir cuenta** para guardar la contraseña de otra cuenta. Para una cuenta de este equipo basta con el
nombre de usuario (`Admin`); una cuenta de dominio necesita `DOMINIO\usuario` o `usuario@dominio`. Las cuentas de este
equipo se muestran solo con su nombre.

**¿Cambió la contraseña de administrador?** Haga clic en el botón de la llave junto a la cuenta, escriba la nueva
contraseña y haga clic en **Verificar y guardar**.
Las tareas, incluidas las del Programador de tareas, usan la nueva contraseña a partir del siguiente inicio de sesión.

Si quita una cuenta, las tareas que la usan fallarán hasta que se vuelva a añadir.

## Acerca de

Muestra la versión que está usando y una breve descripción de StartAsAdmin. La barra de título de la ventana
también muestra la versión. StartAsAdmin forma parte de
Otools.net. Nunca se conecta a internet.
