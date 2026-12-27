Actualización para **BV Client en Android**. Compatible con [BV Host 0.1.1](https://github.com/jos3bv/BV-Remote-Desktop/releases/tag/v0.1.1-alpha). No requiere cambiar el servidor.

## Probar el clic del S Pen

1. Finaliza la transmisión anterior. Instala el APK y abre **BV Client 0.1.2**. Usa un identificador separado para que la firma temporal de esta prueba no te obligue a borrar la versión anterior. El emparejamiento y los ajustes son independientes. Vincula de nuevo tu PC una vez.
2. En el engranaje, entra en **Opciones de Entrada**. Deja activado **S Pen · Clic derecho en el aire**.
3. Abre el escritorio. Sitúa la punta sobre un archivo del Explorador, lo bastante cerca para ver el puntero pero sin tocar la pantalla. Presiona el botón lateral. El menú contextual debería abrirse en la posición del puntero. Mantén el botón y mueve la punta para comprobar que el menú no vuelve a abrirse. Suelta el botón y prueba otra vez.
4. En Photoshop, apoya la punta y comprueba un trazo con presión y otro con inclinación. El atajo solo se activa si la pulsación empieza en el aire. Si necesitas el comportamiento original del botón como modificador del lápiz, desactiva la opción antes de iniciar la sesión.

Si al pulsar aparece un menú de Samsung, revisa en la tablet **Ajustes → Funciones avanzadas → S Pen → Air command** y desactiva la apertura de ese menú mediante el botón si esa opción está disponible. Conserva la detección de proximidad. Los nombres varían según la versión de One UI. El cliente solo puede responder a eventos entregados por Android.

## Administrador de tareas en Windows

BV Host se inicia como usuario normal. [Windows restringe la entrada sintética](https://learn.microsoft.com/es-es/windows/win32/api/winuser/nf-winuser-sendinput) hacia ventanas con un nivel de integridad superior. Si el resto del escritorio responde y solo falla el Administrador de tareas, comprueba desde el PC si **Detalles → Seleccionar columnas → Elevado** muestra niveles distintos para Taskmgr.exe y sunshine.exe.

Para probar una sesión con permisos de administrador, usa un PC y dispositivos de confianza en una LAN privada. Cierra la transmisión y selecciona **Salir y detener el escritorio** en la bandeja. En Inicio, busca BV Host, elige **Ejecutar como administrador** y acepta el aviso en el PC. Vuelve a conectar la tablet y prueba un cambio de pestaña. Este permiso afecta a toda la sesión remota. Al terminar sal desde la bandeja y vuelve a abrir BV Host normalmente. No desactives UAC. La pantalla segura puede seguir requiriendo presencia local.

Esta versión no cambia los permisos del host. La respuesta en la Tab S6 Lite, el lápiz físico y el control de ventanas elevadas requieren comprobación en tu equipo. [Código y licencias](https://github.com/jos3bv/BV-Remote-Desktop/tree/v0.1.2-alpha).

## Verificación

La [compilación](https://github.com/jos3bv/BV-Remote-Desktop/actions/runs/52057890018) verificó la firma, el contenido del APK y las bibliotecas ARM. La [prueba en Android 14](https://github.com/jos3bv/BV-Remote-Desktop/actions/runs/52058335707) instaló las dos versiones simultáneamente, comprobó la opción activada por defecto, la desactivó y volvió a activarla. También abrió la lista de equipos y la conexión manual. En el mismo emulador se probaron por separado los eventos simulados de proximidad, pulsación, repetición, contacto y cancelación en PenShortcut. Estas pruebas no incluyen una transmisión a Windows.

SHA-256 del APK `056ebe7be1ad8beea8ea60cbee0540f7af7b7cfd2e65e477431e57e9fc124291`
