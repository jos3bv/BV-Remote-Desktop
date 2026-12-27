# Prueba de aceptación de la LAN

Usar Windows 10 22H2 o Windows 11 x64, una sesión local iniciada, monitor encendido y controlador NVIDIA al día. Evitar conectar simultáneamente otro servidor GameStream. Registrar versión de Windows y del controlador, modelo exacto de Tab S6 Lite, versión de Android y One UI, red, perfil real del codificador y decodificador, pantalla y escala. Usar un documento de prueba sin trabajo pendiente.

## Criterios antes de dar por validada la base

|Prueba|Procedimiento y resultado que debe observarse|
|---|---|
|LAN independiente|Desconectar Internet del router dejando la LAN activa. Comprobar detección por nombre y acceso por dirección local. La tablet y el PC deben poder comunicarse entre sí.|
|Autorización|Rechazar solicitudes desconocidas dejando que expiren. Introducir el código mostrado por la tablet para la IP correcta. Comprobar que se abre BV Desktop, que el vínculo persiste tras salir de ambos programas y que al desvincular se corta el acceso y hace falta un código nuevo.|
|Aceleración|Probar H.264 y luego HEVC en el mismo proyecto. Verificar NVENC en el registro del servidor y el decodificador en las estadísticas de la tablet. Registrar si se usa software.|
|Imagen y sonido|Probar 1280×720 a 60 Hz y después 1920×1080 a 60 Hz si ambos dispositivos lo soportan. Usar 10 y 20 Mb/s respectivamente como puntos de partida. Revisar texto pequeño, sincronía de voz, ruido y continuidad durante 30 minutos de Premiere o After Effects.|
|Control|Comprobar clic, desplazamiento, arrastre, modificadores, teclado español, cambio de foco y pantalla completa. Repetir con modo trackpad y directo. No debe quedarse una tecla o un botón pulsado al desconectar.|
|Trazos|Con Windows Ink y un pincel sensible a presión en Photoshop, dibujar líneas de presión creciente y decreciente. Confirmar recepción de WM_POINTER con PT_PEN, presión e inclinación mediante un inspector local de eventos de lápiz. Comprobar ángulo con un pincel que responda a inclinación. Una línea de ratón de grosor constante no acredita presión.|
|Precisión|Tocar esquinas y centro al 100 % y 150 % de escala. Repetir en formato 16:10 y con barras. Mover sin tocar, retirar la punta, usar botón lateral y apoyar la palma antes y después del contacto. Registrar desviación en píxeles y contactos involuntarios.|
|Gestos|Separar dos dedos, desplazar, alternar S Pen y mano, probar en Cinema 4D y Photoshop. Registrar qué gestos Android intercepta y cuáles llegan a Windows.|
|Recuperación|Suspender la tablet, cambiar de aplicación, cortar la WLAN 10 segundos y volver. Verificar que se puede reabrir la sesión, incluso si se requiere selección manual. Probar también salida desde la bandeja y cierre del proceso Sunshine.|
|Rendimiento|Comparar con las mismas revisiones sin personalizar y con igual cifrado, red y formato. Registrar FPS recibidos y renderizados, pérdidas, tiempo de decodificación, CPU/GPU y temperatura. Filmar la punta y ambas pantallas a alta velocidad, contar intervalos hasta la marca remota y anotar mediana y p95 de 30 trazos. El tiempo de red aislado no mide latencia de extremo a extremo.|

## Ficha por ejecución

- Fecha, equipo, versiones, códec, resolución, frecuencia, bitrate y cifrado
- Proyecto y acción, estado observado, resultado esperado, repetibilidad
- Mediciones, incluida la referencia sin personalizar, y decisiones posteriores

No compartir PIN, certificados privados, credenciales, documentos del usuario ni el directorio de configuración completo. El registro del motor se encuentra en `%LOCALAPPDATA%\Programs\BV Host\Sunshine\config\sunshine.log`. Revisarlo y ocultar identificadores antes de compartir extractos.
