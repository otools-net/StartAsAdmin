# Preguntas frecuentes

**¿Es seguro guardar la contraseña de administrador?**
Se guarda cifrada con DPAPI de Windows bajo la cuenta SYSTEM, en una carpeta que solo SYSTEM puede leer. Solo
el servicio de StartAsAdmin puede descifrarla, y la aplicación nunca la muestra. Cualquiera que ya sea
administrador del equipo podría, en teoría, extraerla, pero ya tiene derechos de administrador.

**¿Puede un usuario estándar abusar de StartAsAdmin para convertirse en administrador?**
Eso es lo que impiden las reglas de seguridad:
solo un administrador con privilegios elevados puede añadir o cambiar tareas; los programas que un usuario estándar podría sustituir se
bloquean; el propio servicio está en Program Files, donde los usuarios estándar no pueden escribir; y la aplicación se niega
a comunicarse con un servicio falso.

**¿Por qué la aplicación pide la contraseña de administrador cuando la configuro?**
Cambiar lo que se ejecuta como administrador debe exigir, a su vez, derechos de administrador. Ese aviso aparece solo
mientras configura StartAsAdmin, nunca cuando se inician sus programas.

**¿Funciona con el "inicio rápido" de Windows?**
Sí. Las tareas se inician en cada **inicio de sesión**, sea cual sea el tipo de arranque anterior.

**¿Funciona cuando varias personas usan el equipo?**
Las tareas se inician en cada inicio de sesión interactivo en la consola. Cada persona que inicia sesión recibe las tareas activadas
iniciadas en su propio escritorio.

**¿Desactivar un elemento aquí afecta al Administrador de tareas?**
Sí. Ambos usan la misma configuración de Windows, así que el cambio aparece en *Aplicaciones de arranque* del Administrador de tareas y viceversa.

**¿Qué pasa si desinstalo un programa que es una tarea administrada?**
El inicio falla con "Windows no pudo iniciar…" y aparece como error en el panel. Elimine o edite
la tarea.

**¿Puedo cambiar el idioma?**
Sí: **Configuración → Idioma**. StartAsAdmin está disponible en inglés, español y ruso.
