# BV Remote Desktop · Host 0.2.0 y Client 0.1.2

[Actualizar BV Host para Windows](docs/ALPHA-0.2.0.md) · [BV Client para Android](https://github.com/jos3bv/BV-Remote-Desktop/releases/tag/v0.1.2-alpha) · [Botón del S Pen y Administrador de tareas](docs/ALPHA-0.1.2.md)

Control de un escritorio Windows x64 desde Android por LAN o por [conexión directa desde otra red](docs/ALPHA-0.2.0.md). Esta versión experimental conserva los motores originales. La transmisión completa y la experiencia con S Pen requieren validación en dispositivos reales.

[Auditoría técnica](docs/AUDITORIA.md) · [Pruebas físicas](docs/VALIDACION.md) · [Compilaciones](https://github.com/jos3bv/BV-Remote-Desktop/actions)

## Primera conexión

1. Cierra Sunshine y otros servidores GameStream. En Windows 10/11 x64, instala BV Host en tu cuenta y ábrelo desde Inicio. Si Windows pide permiso de red para Sunshine, limita el acceso a tu red privada de confianza. El EXE carece de firma Authenticode.
2. Instala el APK BV Client en la tablet. Es una compilación nonRoot firmada para pruebas. El certificado cambia al reconstruirla. La versión 0.1.2 puede coexistir con la 0.1 y Moonlight. El primer inicio requiere un nuevo emparejamiento.
3. En la misma LAN, toca tu PC. Si no aparece, usa + y su IPv4 local. En BV Host comprueba la dirección de la tablet y escribe los cuatro dígitos que muestra. Si no aparece la solicitud, pulsa **Buscar**. Si cerraste la ventana, haz doble clic en el icono de bandeja.
4. Abre **BV Desktop** si no se inicia directamente. Configura resolución, FPS, bitrate, códec, audio y modo de puntero desde el engranaje. Para salir por completo, usa **Salir y detener el escritorio** en la bandeja. Cerrar la ventana mantiene el host activo.

Mantén la sesión de Windows abierta. El host funciona como usuario, sin servicio privilegiado ni arranque automático. El escritorio seguro de Windows, UAC y aplicaciones ejecutadas con privilegios superiores pueden bloquear el control. La opción **Desvincular todos** revoca los equipos vinculados.

## Límites de esta entrega

- El modo local es el predeterminado. El acceso remoto opcional requiere un router de confianza con IPv4 pública y UPnP temporal. Activarlo expone los servicios de transmisión y la identificación del PC a Internet. Se exige cifrado de audio y vídeo. Los anuncios y la identificación inicial por HTTP son visibles en la red. El panel original sigue embebido en Sunshine, con origen de administración restringido al PC. La interfaz de BV no abre un navegador.
- No incluye relé, ajuste continuo de bitrate, reconexión automática propia ni selector gráfico de monitor. Se usa la salida elegida por el motor. No se instalan controladores comerciales ni de mandos.
- La presión, proximidad, inclinación y posición dependen de Android, la negociación del lápiz y Windows Ink. El botón principal ofrece clic derecho en proximidad o comportamiento nativo. Quedan pendientes la calibración, el rechazo de palma propio y los gestos Windows multitáctiles. Hay pantallas y textos heredados de Moonlight, especialmente en otros idiomas.

## Construir desde el código fuente

Desde una copia limpia en main, las tareas de GitHub Actions se activan al cambiar los archivos de la plataforma correspondiente. También admiten ejecución manual. Los resultados de trabajo se guardan en work y los binarios en out.

- **Windows** · En PowerShell 7 sobre Windows x64 con .NET Framework 4.8 e Inno Setup 6, ejecutar `./scripts/host.ps1`. Verifica el SHA-256 del ZIP lite AMD64, compila la bandeja y crea el instalador sin descargar dependencias en la PC del usuario. Para reconstruir Sunshine desde su fuente, consultar el flujo ci-windows.yml de la revisión auditada, MSYS2 UCRT64 y sus submódulos. El instalador de esta alpha usa el motor publicado sin modificaciones.
- **Android** · Con Bash, Python 3, JDK 21, SDK 37.0, Build Tools 37.0.0, NDK 29.0.14206865 y ANDROID_HOME configurado, ejecutar `bash scripts/client.sh`. Se aplica client/bv.patch sobre la revisión verificada y se genera el recurso vectorial desde SVG. La clave de prueba se crea en work y no debe distribuirse.
- Las pruebas scripts/test-host.ps1 y scripts/pair.ps1 son exclusivas de ejecutores desechables. El adaptador JVM usa el PairingManager original con un transporte local de prueba y un certificado efímero. Estas pruebas no ejercitan MediaCodec, la pantalla de la tablet ni la GPU de referencia.

## Licencias

GPLv3. Ver [LICENSE](LICENSE), [avisos y fuentes de los motores](NOTICE.md) y los avisos de cada dependencia. Los repositorios originales no reciben cambios. BV Remote Desktop es independiente de Sunshine y Moonlight.
