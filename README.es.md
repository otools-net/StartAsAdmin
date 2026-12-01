<div align="center">

<img src="src/App/Assets/StartAsAdmin.svg" width="96" height="96" alt="Logotipo de StartAsAdmin">

# StartAsAdmin

### Sus herramientas de administración se inician con Windows. Con privilegios elevados. Sin pedir contraseña.

[![CI](https://github.com/otools-net/StartAsAdmin/actions/workflows/ci.yml/badge.svg)](https://github.com/otools-net/StartAsAdmin/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/otools-net/StartAsAdmin?include_prereleases&sort=semver&label=release)](https://github.com/otools-net/StartAsAdmin/releases)
![Windows 10 | 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![Offline](https://img.shields.io/badge/telemetry-none-10893E)

[English](README.md) · **Español** · [Русский](README.ru.md)

[**Descargar**](https://github.com/otools-net/StartAsAdmin/releases/latest) ·
[Guía del usuario](docs/user-guide/es/01-getting-started.md) ·
[Cómo funciona](#cómo-funciona) ·
[Seguridad](#seguridad)

<br>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/es/managed-tasks-dark.png">
  <img src="docs/images/es/managed-tasks-light.png" width="860" alt="Tareas administradas de StartAsAdmin: programas que se inician con privilegios elevados con la cuenta de administrador al iniciar sesión">
</picture>

</div>

---

## El problema

Hace lo sensato: el trabajo diario en una **cuenta estándar** y una **cuenta de administrador** aparte para los
cambios. Pero algunos programas que quiere tener siempre en marcha (monitores de hardware, controladores de
ventiladores, herramientas RGB y de periféricos) necesitan derechos de administrador. Así que **cada inicio de sesión**
empieza así:

> 🛑 *Control de cuentas de usuario: ¿Quiere permitir que esta aplicación haga cambios en el dispositivo?*
> *Escriba la contraseña de administrador…* (una vez por cada uno de esos programas)

Las soluciones habituales tienen todas un precio:

| Solución | Sin aviso al iniciar sesión | Ventana e icono de bandeja visibles | UAC sigue activado | Se inicia con privilegios elevados |
|---|:---:|:---:|:---:|:---:|
| Clave Run / carpeta de inicio | ❌ | ✅ | ✅ | ✅ tras el aviso |
| Programador de tareas con "privilegios más altos" como administrador | ✅ | ❌ se ejecuta oculto | ✅ | ✅ |
| Desactivar UAC / trabajar como administrador | ✅ | ✅ | ❌ | ✅ |
| **StartAsAdmin** | ✅ | ✅ | ✅ | ✅ |

## La solución

StartAsAdmin instala una sola vez un pequeño servicio de Windows. En cada inicio de sesión inicia los programas que haya
elegido **con su cuenta de administrador, ya con privilegios elevados, en su propio escritorio**: las ventanas y los iconos
de la bandeja aparecen como siempre, y el aviso de UAC nunca se muestra, porque al programa nunca se le pide que eleve
sus privilegios. Usted mantiene UAC activado y sigue trabajando como usuario estándar.

Windows pide la contraseña de administrador **solo mientras configura StartAsAdmin**, nunca más al iniciar sesión.

## Características

<table>
<tr>
<td width="50%" valign="top">

### 🛡️ Tareas administradas
Programas que se inician con privilegios elevados al iniciar sesión con su cuenta de administrador, **sin aviso de UAC**.
Retraso y orden por programa (arrastrando las tarjetas), interruptor para activar o desactivar y un botón **Prueba** que inicia el programa ahora
mismo, exactamente como al iniciar sesión.

</td>
<td width="50%" valign="top">

### 🧭 Todos los elementos de inicio en una lista
Claves de registro Run y RunOnce, carpetas de inicio y tareas de inicio de sesión, para usted y para todos los usuarios.
Desactive elementos (compatible con el Administrador de tareas), elimínelos con copia de seguridad automática o
**muévalos a StartAsAdmin** con un clic.

</td>
</tr>
<tr>
<td valign="top">

### 📊 Panel de inicio
Cuánto tardó Windows en arrancar, cuándo estuvo listo cada programa tras iniciar sesión, los tiempos por programa
y los errores, para que vea qué ralentiza de verdad su inicio de sesión. Una notificación le indica que StartAsAdmin
está en ejecución al iniciar sesión (puede desactivarla) y le avisa de cualquier programa que no se pueda iniciar.

</td>
<td valign="top">

### 🪄 Guiado por asistentes
Un asistente de configuración instala el servicio, guarda la contraseña de administrador (verificada con Windows,
cifrada) y pasa a StartAsAdmin los programas que ahora piden la contraseña. Un asistente de tareas comprueba cada dato
según avanza.

</td>
</tr>
<tr>
<td valign="top">

### 🔒 Seguro por diseño
Solo los administradores con privilegios elevados pueden cambiar tareas. Solo SYSTEM puede leer las contraseñas. Los
programas que un usuario estándar podría sustituir se bloquean. La aplicación se niega a comunicarse con un servicio
falso.

</td>
<td valign="top">

### 🎨 Como en casa en Windows 11
Diseño Fluent con Mica, temas claro y oscuro, inglés, español y ruso (aplicación y guía del usuario), una guía del
usuario integrada y una descarga portátil de un solo archivo.
Funciona totalmente sin conexión: sin telemetría, sin anuncios, sin cuenta.

</td>
</tr>
</table>

## Capturas de pantalla

<table>
<tr>
<td width="50%">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/es/dashboard-dark.png">
  <img src="docs/images/es/dashboard-light.png" alt="Panel con el historial de duración del arranque y el tiempo hasta que cada programa estuvo listo">
</picture>
<p align="center"><b>Panel</b>: tiempo de arranque y cuándo estuvo listo cada programa</p>
</td>
<td width="50%">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/es/startup-entries-dark.png">
  <img src="docs/images/es/startup-entries-light.png" alt="Todos los elementos de inicio del registro, las carpetas de inicio y las tareas programadas">
</picture>
<p align="center"><b>Elementos de inicio</b>: todo lo que se inicia con Windows</p>
</td>
</tr>
<tr>
<td>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/es/wizard-setup-6-dark.png">
  <img src="docs/images/es/wizard-setup-6-light.png" alt="Asistente de configuración: mover programas de inicio existentes a StartAsAdmin">
</picture>
<p align="center"><b>Asistente de configuración</b>: pase los programas que piden la contraseña</p>
</td>
<td>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/es/wizard-task-5-dark.png">
  <img src="docs/images/es/wizard-task-5-light.png" alt="Paso de revisión del asistente de tareas con la opción de prueba">
</picture>
<p align="center"><b>Asistente de tareas</b>: revisar, guardar y probar</p>
</td>
</tr>
<tr>
<td>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/es/wizard-setup-2-dark.png">
  <img src="docs/images/es/wizard-setup-2-light.png" alt="El asistente de configuración explica cómo funciona StartAsAdmin">
</picture>
<p align="center"><b>Cómo funciona</b>, explicado antes de instalar nada</p>
</td>
<td>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/es/settings-dark.png">
  <img src="docs/images/es/settings-light.png" alt="Configuración: tema, idioma, servicio, cuentas guardadas y acerca de">
</picture>
<p align="center"><b>Configuración</b>: tema, idioma, servicio y cuentas guardadas</p>
</td>
</tr>
</table>

## Primeros pasos

1. **[Descargue](https://github.com/otools-net/StartAsAdmin/releases/latest)** `StartAsAdmin-<versión>-portable.exe`
   (necesita el [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)) o
   `-portable-selfcontained.exe` (no necesita el runtime) y ejecútelo.
2. Se abre el **asistente de configuración**:
   1. **Reiniciar como administrador**: Windows pide la contraseña de administrador *una vez*, porque está configurando StartAsAdmin.
   2. **Instalar el servicio**: copia StartAsAdmin en `C:\Program Files\Otools.net\StartAsAdmin` e inicia el servicio.
   3. **Cuenta de administrador**: p. ej. `.\Admin` y su contraseña (verificada, guardada cifrada).
   4. **Mover programas**: marque los que piden la contraseña al iniciar sesión.
3. Cierre la sesión y vuelva a iniciarla. Sus programas se inician **sin ningún aviso**.

La guía del usuario completa está en [docs/user-guide/es](docs/user-guide/es/01-getting-started.md) y dentro de la
aplicación (**Ayuda**). El idioma se elige en **Configuración → Idioma**.

**Requisitos:** Windows 10 u 11 (x64), una cuenta de administrador y su contraseña, y el .NET 10 Desktop Runtime,
salvo que use la descarga autocontenida.

## Cómo funciona

```
 Inicio de sesión ─► servicio de StartAsAdmin (LocalSystem)
                       │  espera el retraso de cada tarea
                       │  LogonUser(Admin) → token vinculado elevado → sesión del usuario que inició sesión
                       ▼
                     CreateProcessAsUser(winsta0\default)  ─►  su programa se ejecuta elevado en su escritorio
```

El proceso se crea **ya con privilegios elevados**, así que el aviso de consentimiento de Windows (`consent.exe`) nunca
interviene. Las tareas también pueden usar el **Programador de tareas** ("ejecutar con los privilegios más altos"), que
también evita UAC pero no puede mostrar una interfaz para otra cuenta, así que solo sirve para herramientas en segundo plano.

Detalles (en inglés): [agents/architecture/service-launch.md](agents/architecture/service-launch.md).

## Seguridad

El servicio puede iniciar programas como administrador, así que está protegido:

- **Solo los administradores con privilegios elevados** pueden añadir, cambiar o probar tareas y guardar contraseñas
  (se comprueba suplantando al cliente de la canalización).
- **Las contraseñas** se verifican con Windows, se cifran con DPAPI como SYSTEM, se guardan en una carpeta a la que solo
  accede SYSTEM y nunca se devuelven a la aplicación.
- **Los programas sustituibles se bloquean**: si un usuario estándar pudiera modificar el programa o su carpeta, el
  inicio se rechaza salvo que un administrador lo haya permitido expresamente.
- **El ejecutable del servicio está en Program Files**, donde los usuarios estándar no pueden escribir.
- **Sin servicios falsos**: la aplicación solo se comunica con una canalización cuyo propietario es SYSTEM/Administradores;
  el servicio crea su canalización con `FirstPipeInstance` y rechaza los clientes de red.

Más (en inglés): [agents/architecture/security.md](agents/architecture/security.md).

## Versiones

StartAsAdmin usa [versionado semántico](https://semver.org/lang/es/). Cada [versión](https://github.com/otools-net/StartAsAdmin/releases)
incluye:

| Archivo | Para |
|---|---|
| `StartAsAdmin-<versión>-portable.exe` | Un archivo, necesita el .NET 10 Desktop Runtime (~17 MB) |
| `StartAsAdmin-<versión>-portable-selfcontained.exe` | Un archivo, no hay que instalar nada más (~185 MB) |
| `StartAsAdmin-<versión>-win-x64.zip` | La carpeta tal cual: aplicación, `service\` y `Help\` |
| `SHA256SUMS.txt` | Sumas de comprobación de todos los archivos |

Para actualizar, ejecute la nueva versión y elija **Configuración → Instalar / actualizar**.

<details>
<summary><b>Compilar desde el código fuente</b></summary>

<br>

Necesita el SDK de .NET 10 y git (la versión se calcula a partir de las etiquetas de git).

```powershell
dotnet build Otools.Net.StartAsAdmin.slnx                 # Debug
dotnet build Otools.Net.StartAsAdmin.slnx -c Release      # sin advertencias (las advertencias son errores)
dotnet test  --solution Otools.Net.StartAsAdmin.slnx      # pruebas unitarias y de integración
./build/smoke-test.ps1                                    # muestra cada página/paso del asistente en en, es y ru e informa de errores de enlace
./build/publish.ps1 [-SelfContained]                      # artifacts/publish/StartAsAdmin (carpeta)
./build/publish.ps1 -Portable [-SelfContained]            # artifacts/publish/StartAsAdmin-portable/StartAsAdmin.exe (un archivo)
./build/package-release.ps1                               # artifacts/release: los archivos de versión de arriba
```

**Compilación portátil**: un único `StartAsAdmin.exe` que se ejecuta desde cualquier lugar (memoria USB, Descargas).
Incluye la estructura de carpetas normal como zip; **Instalar el servicio** la extrae en
`C:\Program Files\Otools.net\StartAsAdmin`, así que la copia instalada es una carpeta normal.

**Las versiones** salen de las etiquetas de git mediante [MinVer](https://github.com/adamralph/minver): la etiqueta `v1.2.0`
genera `1.2.0`, los commits posteriores generan `1.2.1-alpha.0.N`. Al subir una etiqueta `v*.*.*` se ejecuta el
[flujo de publicación](.github/workflows/release.yml), que compila, prueba y publica la versión en GitHub.
Cada push y cada pull request ejecutan la [CI](.github/workflows/ci.yml). Detalles (en inglés):
[agents/conventions/versioning.md](agents/conventions/versioning.md).

La solución usa la gestión central de paquetes (`Directory.Packages.props`), SonarAnalyzer.CSharp y los
analizadores de .NET con `TreatWarningsAsErrors` en Release. Los textos de la interfaz están en archivos `.resx`
(inglés, español y ruso): vea [agents/conventions/localization.md](agents/conventions/localization.md) (en inglés).

| Ruta | Contenido |
|---|---|
| `src/Core` | Modelos, abstracciones, protocolo de canalización, validación, cálculos del panel |
| `src/Infrastructure` | Proveedores de registro / carpeta de inicio / Programador de tareas, almacenamiento, almacén DPAPI, código de inicio Win32, cliente/servidor de canalización |
| `src/Service` | El servicio de Windows (Generic Host) |
| `src/App` | Aplicación WPF (WPF-UI, MVVM), asistentes, páginas |
| `tests/<Proyecto>.Tests` | Pruebas xUnit v3 para cada proyecto |
| `docs/` | Guía del usuario (`docs/user-guide`, `es/`, `ru/`), capturas de pantalla y el plan de implementación ([docs/PLAN.md](docs/PLAN.md)) |
| `agents/` | Base de conocimiento para agentes de IA: empiece por [AGENTS.md](AGENTS.md) |

</details>

## Solución de problemas

Vea [docs/user-guide/es/07-troubleshooting.md](docs/user-guide/es/07-troubleshooting.md). Los mensajes del servicio están en
*Visor de eventos → Aplicación* (origen **Otools.net.StartAsAdmin**, en inglés).

## Acerca de

StartAsAdmin forma parte de **Otools.net**, una familia de pequeñas herramientas que respetan su privacidad. Funciona
completamente sin conexión. No recopila datos, no muestra anuncios ni necesita una cuenta en línea. Todo lo que guarda
se queda en su equipo. Las contraseñas guardadas están cifradas y solo el servicio de StartAsAdmin puede leerlas.

## Licencia

StartAsAdmin es software libre bajo la [licencia MIT](LICENSE).
