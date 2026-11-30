# El asistente de configuración, paso a paso

El asistente de configuración se abre la primera vez que inicia StartAsAdmin. Puede volver a ejecutarlo desde **Configuración → Ejecutar el asistente de configuración**.
Use **Atrás** para volver a un paso anterior; **Cancelar** lo deja todo como estaba.

## Paso 1 — Bienvenido

Explica qué hace StartAsAdmin y le permite elegir el **Idioma** (English, Español, Русский o el mismo que
Windows). Al elegir uno, StartAsAdmin se reinicia en ese idioma y vuelve a este paso. Puede cambiarlo más adelante en
**Configuración → Idioma**. Haga clic en **Siguiente**.

## Paso 2 — Cómo funciona

Un breve resumen de lo que ocurre en cada inicio de sesión y de lo que se le pedirá:

- el servicio se ejecuta en segundo plano como SYSTEM, desde Program Files;
- guarda cifrada la contraseña de administrador, y solo SYSTEM puede leerla;
- al iniciar sesión, espera el retraso de cada programa y lo inicia con la cuenta de administrador, con privilegios elevados, en su escritorio;
- Windows pide la contraseña de administrador solo mientras configura StartAsAdmin, nunca al iniciar sesión.

## Paso 3 — Derechos de administrador

Para instalar un servicio se necesitan derechos de administrador.

- Si el paso muestra **"StartAsAdmin se está ejecutando como administrador"**, haga clic en **Siguiente**.
- Si no, haga clic en **Reiniciar como administrador**. Windows muestra un aviso de UAC: elija o escriba su cuenta
  de administrador y su contraseña. StartAsAdmin se cierra y se vuelve a abrir **en este mismo paso**.

Si cancela el aviso, no cambia nada; vuelva a hacer clic en el botón cuando esté listo.

## Paso 4 — Instalar el servicio

Haga clic en **Instalar el servicio**. StartAsAdmin entonces:

1. se copia en `C:\Program Files\Otools.net\StartAsAdmin` (solo los administradores pueden cambiar archivos ahí,
   lo que impide que alguien sustituya el servicio);
2. registra el servicio **Otools.net StartAsAdmin** para que se inicie automáticamente y se reinicie si alguna vez falla;
3. añade un acceso directo **StartAsAdmin** al menú Inicio;
4. inicia el servicio.

Cuando el paso indique **"El servicio está instalado y en ejecución"**, haga clic en **Siguiente**.
A partir de ahora, abra StartAsAdmin desde el acceso directo del menú Inicio.

## Paso 5 — Cuenta de administrador

Escriba la cuenta con la que deben ejecutarse sus herramientas:

| Escribe | Significado |
|---|---|
| `Admin` | la cuenta local *Admin* de este equipo |
| `.\Admin` o `MIPC\Admin` | lo mismo, escrito completo |
| `CONTOSO\ana` | una cuenta de dominio |

Escriba su contraseña y haga clic en **Siguiente**. StartAsAdmin pide a Windows que la verifique; un error de escritura se
indica enseguida. La contraseña se guarda cifrada y nunca se vuelve a mostrar. Si ya hay una contraseña guardada para esa
cuenta, puede dejar el campo vacío.

## Paso 6 — Mover programas (opcional)

La lista muestra los programas que ya se inician con Windows. Marque los que piden la contraseña de administrador al
iniciar sesión. Para cada programa marcado, StartAsAdmin:

- crea una tarea administrada que se ejecuta con su cuenta de administrador, con privilegios elevados, a través del servicio;
- los escalona (0 s, 5 s, 10 s… tras iniciar sesión) para que no se inicien todos a la vez;
- **desactiva** el elemento de inicio original (no se elimina; puede volver a activarlo).

No marque nada para omitir este paso.

## Paso 7 — Listo

Cierre la sesión y vuelva a iniciarla. Sus programas aparecen sin aviso de UAC. Consulte el **Panel** para ver cuánto
tardó en iniciarse cada uno.
