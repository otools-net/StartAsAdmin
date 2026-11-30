# Primeros pasos

StartAsAdmin inicia sus herramientas de administración cuando inicia sesión: **con privilegios elevados y sin el aviso de UAC que pide la contraseña**.

## El problema que resuelve

Muchas personas trabajan con dos cuentas de Windows:

- una **cuenta estándar** para el uso diario, y
- una **cuenta de administrador** para los cambios que necesitan derechos de administrador.

Algunos programas (por ejemplo, monitores de hardware, controladores de ventiladores o herramientas RGB) necesitan derechos de administrador.
Si se inician con Windows, la cuenta estándar recibe **un aviso de UAC que pide la contraseña de administrador en cada inicio de sesión**.

StartAsAdmin elimina ese aviso. Un pequeño servicio en segundo plano, que se instala una sola vez, inicia esos programas por usted
con la cuenta de administrador, ya con privilegios elevados, en su escritorio. Sus ventanas e iconos de la bandeja aparecen como siempre.

## Qué necesita

- Windows 10 u 11
- El .NET 10 Desktop Runtime, salvo que use la descarga autocontenida (lo incluye)
- La contraseña de su cuenta de administrador (se pide una vez, durante la configuración)

StartAsAdmin es un único archivo, `StartAsAdmin.exe`, que puede ejecutar desde cualquier lugar. No se instala
nada hasta que hace clic en **Instalar el servicio** en el asistente de configuración.

## Configuración en cinco minutos

1. Inicie **StartAsAdmin**. La primera vez se abre automáticamente el **asistente de configuración**.
2. Haga clic en **Reiniciar como administrador** y escriba la contraseña de administrador en el aviso de Windows. Es la única
   vez que Windows la pide: está configurando StartAsAdmin, no iniciando sus programas.
3. Haga clic en **Instalar el servicio**. StartAsAdmin se copia en `C:\Program Files\Otools.net\StartAsAdmin` y el
   servicio se inicia.
4. Escriba su **cuenta de administrador** (por ejemplo `Admin`) y su contraseña. Windows la comprueba antes de guardarla.
5. Marque los programas que ahora piden la contraseña de administrador al iniciar sesión. Pasan a
   StartAsAdmin y su antiguo elemento de inicio se desactiva.
6. Finalice. Cierre la sesión y vuelva a iniciarla: sus programas se inician y **no aparece ningún aviso de UAC**.

## Las páginas principales

| Página | Para qué sirve |
|---|---|
| **Panel** | Cuánto tardaron en iniciarse Windows y cada programa administrado. |
| **Tareas administradas** | Los programas que StartAsAdmin inicia por usted. Añadir, editar, probar, reordenar. |
| **Elementos de inicio** | Todo lo demás que Windows inicia al iniciar sesión. Desactive elementos, elimínelos o muévalos a StartAsAdmin. |
| **Configuración** | Tema, idioma (English, Español, Русский), el servicio en segundo plano, las cuentas guardadas. |
| **Ayuda** | Esta guía. |

## Modo de solo lectura y modo administrador

StartAsAdmin se abre en **solo lectura** cuando lo inicia desde su cuenta estándar: puede verlo todo.
Para cambiar algo, haga clic en **Reiniciar como administrador** en el aviso azul. Windows pide la contraseña de
administrador una vez y la aplicación se vuelve a abrir con la edición activada.
