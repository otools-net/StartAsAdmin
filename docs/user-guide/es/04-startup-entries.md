# Elementos de inicio

Esta página muestra todo lo que Windows inicia al iniciar sesión, desde todos los lugares habituales:

| Origen | Dónde lo guarda Windows |
|---|---|
| Registro | claves `Run` y `RunOnce`, para su usuario y para todos los usuarios (64 y 32 bits) |
| Carpeta de inicio | su carpeta de inicio y la carpeta de inicio de todos los usuarios |
| Programador de tareas | tareas que se ejecutan al iniciar sesión o al arrancar (las tareas propias de Windows se ocultan) |

## Qué puede hacer

- **Activar/desactivar**: activa o desactiva el elemento **igual que el Administrador de tareas**, así que el cambio también
  aparece en *Administrador de tareas → Aplicaciones de arranque*. Los elementos *RunOnce* no se pueden desactivar, solo eliminar.
- **Mover a StartAsAdmin** (icono de escudo): abre el asistente de tareas con este programa ya rellenado, para ejecutarse con
  su cuenta de administrador, con privilegios elevados, sin UAC. Tras guardar, el elemento original se desactiva.
  Úselo para los programas que piden la contraseña de administrador al iniciar sesión.
- **Mostrar en el Explorador** (icono de carpeta): abre la carpeta del acceso directo o la ubicación del archivo.
- **Eliminar**: quita el elemento. Se guarda una copia de seguridad (un pequeño archivo `.json` y una copia del acceso directo) en
  `%LOCALAPPDATA%\Otools.net\StartAsAdmin\Backups` para que pueda restaurarlo a mano.

Use la **búsqueda** y el **filtro de origen** para encontrar elementos rápidamente.

## ¿Qué elementos puedo cambiar?

- Los elementos de **este usuario** también se pueden cambiar en modo de solo lectura.
- Los elementos de **todos los usuarios** y las **tareas programadas** necesitan el modo administrador. Haga clic en
  **Reiniciar como administrador** en el aviso.

Cuando StartAsAdmin se ejecuta como administrador, sigue mostrando **sus** elementos (no los de la cuenta de administrador):
recuerda quién es usted cuando se reinicia con privilegios elevados.
