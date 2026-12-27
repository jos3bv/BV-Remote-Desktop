BV Remote Desktop para probar en una LAN privada. Usa **BV-Host-0.1-alpha-Setup.exe** en Windows x64 y **BV-Client-0.1-alpha.apk** en Android. El instalador carece de firma Authenticode y el APK usa un certificado temporal de pruebas. No abrir puertos a Internet.

[Instalación y limitaciones](https://github.com/jos3bv/BV-Remote-Desktop/blob/v0.1-alpha/README.md) · [Auditoría](https://github.com/jos3bv/BV-Remote-Desktop/blob/v0.1-alpha/docs/AUDITORIA.md) · [Protocolo de validación física](https://github.com/jos3bv/BV-Remote-Desktop/blob/v0.1-alpha/docs/VALIDACION.md)

### Evidencia de compilación

- [Windows, 7b66d2a](https://github.com/jos3bv/BV-Remote-Desktop/actions/runs/52051525000). Instalación y desinstalación silenciosas, perfil de escritorio y solicitudes de código por API autenticada. Un ensayo separado en loopback utilizó el PairingManager original de Moonlight con transporte JVM de prueba, Sunshine y el código del host. Verificó emparejamiento, TLS mutuo, listado de BV Desktop y respuesta de revocación.
- [Android, daae39d](https://github.com/jos3bv/BV-Remote-Desktop/actions/runs/52051288861). Compilación release nonRoot, comprobación de firma v1/v2/v3 y presencia del núcleo nativo ARMv7 y ARM64. La prueba JVM no ejecuta el APK.
- No se ha verificado la sesión audiovisual completa, la inyección de entrada, la latencia ni el S Pen en hardware. Acceso remoto por Internet y selección gráfica de monitor pendientes.

### Fuentes y licencias

La descarga BV-Source-0.1-alpha.tar.gz incluye BV, los scripts, el cliente adaptado y el árbol principal de Sunshine. Las dependencias externas de Sunshine se obtienen con sus revisiones fijadas mediante git submodule update --init --recursive desde [el repositorio del motor](https://github.com/SunshineStream/Sunshine/tree/63d35f702ee9e362e43263742981836ec0710384). [Compilar Sunshine en Windows](https://github.com/SunshineStream/Sunshine/blob/63d35f702ee9e362e43263742981836ec0710384/.github/workflows/ci-windows.yml) · [Código original del cliente](https://github.com/moonlight-stream/moonlight-android/tree/b48494cb96bff23d8886c4775cc4f39a1075495d) · [Dependencias móviles](https://github.com/cgutman/moonlight-mobile-deps) · [Avisos](https://github.com/jos3bv/BV-Remote-Desktop/tree/v0.1-alpha/licenses).
