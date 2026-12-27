Actualización de **BV Host para Windows x64**. Conserva el APK [BV Client 0.1](https://github.com/jos3bv/BV-Remote-Desktop/releases/download/v0.1-alpha/BV-Client-0.1-alpha.apk) ya instalado en la tablet.

1. Cancela el PIN anterior en la tablet.
2. En la bandeja de Windows, haz clic derecho sobre BV Host y elige **Salir y detener el escritorio**. Si usas Sunshine por separado, ciérralo también.
3. Ejecuta **BV-Host-0.1.1-alpha-Setup.exe** sobre la instalación actual con el mismo usuario. Evita desinstalar antes, ya que la desinstalación elimina las credenciales. El EXE de pruebas no tiene firma Authenticode.
4. Abre BV Host y espera a que indique «Abre BV Client». Toca el PC en la tablet, comprueba que la dirección de la solicitud corresponde a la tablet e introduce su código nuevo en Windows.

### Cambios

- Las consultas locales al motor usan TLS 1.2 con validación del certificado de Sunshine. La elección no depende de la configuración heredada de .NET ni cambia las preferencias de seguridad de Windows.
- El host sigue buscando solicitudes desde la bandeja. Si el sistema silencia los avisos, haz doble clic en el icono. La actualización de la lista conserva el código solo si la solicitud sigue siendo la misma.
- Las esperas prolongadas muestran un diagnóstico. Si persiste, comparte el texto exacto del estado, sin el código ni los archivos de credenciales.

Sigue siendo una versión experimental para redes privadas. Esta actualización se ocupa del emparejamiento. No modifica el motor de vídeo ni el APK. [Guía y limitaciones](https://github.com/jos3bv/BV-Remote-Desktop/tree/v0.1.1-alpha) · [Fuentes del motor Sunshine](https://github.com/SunshineStream/Sunshine/tree/63d35f702ee9e362e43263742981836ec0710384) · [Licencias](https://github.com/jos3bv/BV-Remote-Desktop/tree/v0.1.1-alpha/licenses).

### Comprobaciones

La [prueba en Windows](https://github.com/jos3bv/BV-Remote-Desktop/actions/runs/52055271412) reprodujo la espera de 0.1 al simular una aplicación con valores TLS heredados. Tras instalar 0.1.1 encima, verificó que el certificado del PC se mantiene y que los controles de la ventana reciben una solicitud desde la bandeja, conservan el PIN mientras se escribe y completan el enlace. El cliente de prueba usó PairingManager de Moonlight en la misma máquina. La prueba no incluye vídeo ni una tablet física.
