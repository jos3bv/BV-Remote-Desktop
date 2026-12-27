## BV Host 0.2.0 Alpha · Conexión directa entre redes

Actualización solo para Windows x64. Conserva [BV Client 0.1.2](https://github.com/jos3bv/BV-Remote-Desktop/releases/download/v0.1.2-alpha/BV-Client-0.1.2-alpha.apk), el S Pen y la configuración de vídeo. El instalador de prueba carece de firma Authenticode. El acceso remoto viene apagado y la red local sigue funcionando sin Internet.

### Conectar

1. En el PC elige **Salir y detener el escritorio** en la bandeja, instala BV Host sobre la versión anterior y ábrelo normalmente, sin permisos de administrador. Mantén el PC encendido, con la sesión iniciada y sin suspensión.
2. Comprueba el escritorio desde la tablet en la Wi-Fi de casa. Si no reconoces todos los dispositivos vinculados, usa **Desvincular todos** y vincula solo la tablet en casa. Cierra la transmisión antes de la prueba.
3. En BV Host, selecciona **Activar conexión remota** y acepta el aviso únicamente en un router propio y de confianza. Anota en privado la dirección IPv4 que aparece. Cerrar la ventana envía la aplicación a la bandeja.
4. Conecta la tablet a otra red, por ejemplo al punto de acceso de un teléfono con datos móviles. En el mismo BV Client vinculado pulsa **+**, introduce la IPv4 mostrada y abre el PC. No aceptes un nuevo emparejamiento desde fuera. Si pide un PIN o cambia la identidad del PC, vuelve a comprobarlo en casa. Si cambia la IPv4 pública, deberás introducir la nueva.
5. Comprueba vídeo, audio y entrada. Al terminar pulsa **Desactivar conexión remota** en el PC o sal desde la bandeja. La desactivación puede interrumpir la transmisión actual. Comprueba que deja de conectar desde fuera y que sigue conectando en la red de casa.

### Seguridad y alcance

- Todos los clientes vinculados y habilitados pueden acceder. BV suspende el emparejamiento desde la ventana mientras el acceso remoto está activo. Sunshine exige cifrado de la sesión, incluido el audio y vídeo. La identificación inicial por HTTP sigue siendo pública y los servicios expuestos reciben tráfico de Internet. Hay riesgo de identificación del equipo, denegación de servicio y vulnerabilidades del motor.
- El router debe admitir UPnP IGD con permisos temporales, informar de la IPv4 pública y conservar la etiqueta de cada permiso. Se usan TCP 47984, 47989 y 48010 y UDP 47998, 47999 y 48000. La administración TCP 47990 queda restringida al PC. BV no modifica el firewall ni habilita UPnP en el router.
- Solo se solicitan permisos de cinco minutos, renovados cada dos minutos mientras BV esté activo, con un límite de ocho horas por activación. El programa comprueba que los permisos sigan siendo suyos antes de retirarlos. Si falla la retirada, se intenta detener el motor. Ante un cierre abrupto hay que esperar la caducidad y revisar el router si este incumple la duración. Para revocar un dispositivo usa **Desvincular todos**.
- Una dirección visible indica que el router confirmó los permisos. La conectividad real depende también del firewall y del proveedor de Internet. No hay relé. CGNAT, doble NAT, filtros UDP o routers incompatibles pueden impedir la conexión. No uses DMZ ni desactives el firewall.

### Pruebas

[GitHub Actions para Windows](https://github.com/jos3bv/BV-Remote-Desktop/actions/runs/52162607881) comprueba instalación, actualización, API local, política de cifrado, emparejamiento y revocación. La prueba de router usa un simulador para altas, renovaciones, conflictos y retiradas. El transporte HTTP y SOAP se prueba en bucle local. No se ha validado una transmisión entre dos proveedores reales ni el router del usuario.

[Código y licencias](https://github.com/jos3bv/BV-Remote-Desktop/tree/v0.2.0-alpha).

SHA-256 del instalador Windows `717d59bdc7672f329b6525ac5ccf90efbe24435c903430ad66fd6a84217845a6`
