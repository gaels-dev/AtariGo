# Arquitectura de Atari Go

## Propósito y alcance

Este documento describe la estructura actual y los ajustes puntuales propuestos para
separar responsabilidades dentro de los proyectos existentes. La arquitectura del servidor
es un monolito organizado por capas y áreas funcionales. No se adopta una migración a Clean
Architecture estricta, arquitectura hexagonal ni microservicios. La estructura propuesta
es una guía para cambios futuros, no una afirmación de que ya están implementados.

Antes de modificar archivos, el agente debe explicar qué piensa cambiar, por qué y cómo
lo verificará. Si hay una duda que pueda alterar el alcance, el comportamiento o una decisión
de diseño, debe preguntar antes de editar los archivos afectados. No necesita pedir de nuevo
permiso para trabajo ya solicitado ni detenerse por decisiones rutinarias.

## Estructura actual

La migración por funcionalidades está aplicada en `Matchmaking`, `Rooms`, `Authentication`,
`Sessions`, `Social`, `Games`, `Profiles`, `Leaderboard` y `Moderation`. Estas áreas
reúnen aplicación y transporte en el servidor, y presentación y servicios en el cliente.
Los componentes técnicos compartidos del servidor están en `Infrastructure` y los del cliente
en `Shared`. La ventana principal y su ViewModel están en `Client/Shell`; los lobbies
generales de jugadores registrados e invitados están en `Client/Features/Lobby`.

```text
AtariGo.Client/Shell/
  Services/     Composición del arranque principal, búsqueda pública y tableros
  ViewModels/   MainViewModel: pantalla activa, diálogos y ciclo de vida de sesión
  Views/        MainWindow: ventana contenedora y plantillas de pantallas y diálogos

AtariGo.Client/Features/Lobby/
  Models/       Contexto de composición del lobby registrado
  ViewModels/   Acciones y estado de los lobbies registrado e invitado
  Views/        Pantallas principales de ambos tipos de jugador

AtariGo.Server/Features/Moderation/
  Application/
    Reports/    Validación de reportes y sanciones de 24 horas por grupos de tres denunciantes
    Sanctions/  Consulta de suspensiones activas y rechazo de acceso a partidas
  Transport/    Endpoint gRPC de reportes y conversión de resultados

AtariGo.Client/Features/Moderation/
  Models/       Categorías, datos y resultados de reporte
  Services/     Cliente gRPC de reportes y presentación del aviso de suspensión
  ViewModels/   Estado y comandos del diálogo de reporte
  Views/        Diálogo para reportar al oponente

AtariGo.Server/Features/Profiles/
  Application/  Consulta y actualización de nombre, avatar y datos del perfil
  Transport/    Endpoint gRPC de perfil y conversión de resultados

AtariGo.Client/Features/Profiles/
  Services/     Cliente gRPC de perfil e interfaz
  ViewModels/   Edición del perfil y opciones de avatar
  Views/        Pantalla de personalización

AtariGo.Server/Features/Leaderboard/
  Application/  Clasificación global por victorias y datos de sus entradas
  Transport/    Endpoint gRPC de clasificación

AtariGo.Client/Features/Leaderboard/
  Services/     Cliente gRPC de clasificación e interfaz

AtariGo.Server/Features/Games/
  Application/  Inicio, coordinación y procesamiento de partidas
    Sessions/   Conexiones, progreso en memoria y eventos de partida
    Persistence/ Lectura, escritura y reconstrucción de partidas
    Transitions/ Inicio, reloj, conexión y confirmación de turnos
    History/    Consulta del historial de partidas
  Transport/    Endpoints gRPC de inicio, dúplex de partida e historial y sus mapeos

AtariGo.Client/Features/Games/
  Services/     Sesión de partida, clientes y stream gRPC, relojes, snapshots e historial
  Models/       Estado de presentación, datos de navegación y recursos visuales del tablero
  ViewModels/   Tablero, casillas, chat, resultado e historial
  Views/        Tablero, resultado e historial

AtariGo.Server/Features/Social/
  Application/  Coordinación compartida de operaciones sociales
    Friends/    Búsqueda de jugadores, solicitudes recibidas y enviadas y sus decisiones
    Friendships/ Eliminación de amistades
  Transport/    Endpoints gRPC sociales para solicitudes y amistades

AtariGo.Client/Features/Social/
  Services/     Clientes gRPC de solicitudes y amistades e interfaces correspondientes
  ViewModels/   Búsqueda, solicitudes, eliminación de amigos y elementos de sus listas
  Views/        Pantallas de búsqueda y solicitudes de amistad

AtariGo.Server/Features/Sessions/
  Application/  Validación y cierre de sesión, conexiones activas y distribución de presencia
  Transport/    Endpoint de conexión dúplex y cierre de sesión

AtariGo.Client/Features/Sessions/
  Services/     Cliente gRPC de sesión e interfaz y callbacks de presencia

AtariGo.Server/Features/Authentication/
  Application/  Acceso, verificación de correo y registro de cuentas
    Email/      Contenido de correos de acceso y recuperación
    Credentials/ Cambio de contraseña
    PasswordRecovery/ Solicitud de código, restablecimiento y revocación de sesiones
  Transport/    Endpoints gRPC de acceso, registro, recuperación y contraseñas

AtariGo.Client/Features/Authentication/
  Views/        Inicio de sesión y diálogos de registro, invitados, verificación y contraseñas
  ViewModels/   Estado y comandos de la pantalla de acceso y sus diálogos
  Services/     Clientes gRPC, mensajes y fábrica de diálogos de acceso
  Models/       Datos y resultados de acceso, registro y contraseñas

AtariGo.Server/Features/Matchmaking/
  Application/  Cola, coordinación, notificaciones, reglas públicas e identidad invitada
  Transport/    Endpoint gRPC de búsqueda y credenciales de invitado

AtariGo.Client/Features/Matchmaking/
  Views/        Pantalla de búsqueda de rival
  ViewModels/   Estado, cuenta regresiva y coordinación de la búsqueda
  Services/     Cliente gRPC de búsqueda e interfaces de búsqueda e identidad invitada
  Models/       Contexto de entrada a la búsqueda pública

AtariGo.Server/Features/Rooms/
  Application/  Estado de salas, configuración, observación y reservas de inicio
    Invitations/ Invitaciones, validación de amistad, contenido y entrega de correo
  Transport/    Endpoints gRPC de salas e invitaciones y mapeador de salas

AtariGo.Client/Features/Rooms/
  Views/        Creación, entrada, lobby privado y panel de invitaciones
  ViewModels/   Estado y comandos de esas pantallas y elementos de invitación
  Services/     Clientes gRPC y sesión de observación e inicio de sala privada
  Models/       Contextos de navegación y actualizaciones de la sesión de sala
```

En moderación, cada grupo se cuenta por jugador y categoría, con reportes de los últimos
30 días y un solo aporte por denunciante. El mayor `TriggeringReportId` de sus sanciones
cierra el tramo ya evaluado, aunque la sanción haya vencido o sido revocada. Otro grupo puede
incluir al mismo denunciante mediante otra partida. Chat genera silencio; inactividad y
manipulación generan suspensión de cuenta. Las sanciones nuevas usan `Threshold = 3` y
vencen 24 horas después del nuevo grupo, conservando cualquier vencimiento activo posterior
del mismo tipo. El reporte y su posible sanción se guardan juntos en la transacción
existente, sin cambiar el esquema de la BD.

La consulta de suspensión también devuelve su categoría y vencimiento. Al denegar el acceso
del jugador sancionado, el servidor envía esos datos en metadatos gRPC y el cliente muestra
el aviso localizado con la fecha y hora locales, reutilizando el diálogo existente. Los
datos de suspensión de otro participante conservan el aviso general. Aceptar invitaciones
privadas exige comprobar primero la suspensión, antes de aceptar o incorporar al jugador
a la sala; rechazar una invitación sigue permitido. Un intento de aceptación bloqueado deja
la invitación pendiente y muestra el aviso de suspensión únicamente al destinatario que
intenta aceptarla; el remitente no recibe un aviso por ese intento.
El rechazo por suspensión al iniciar una privada libera la reserva y publica un aviso de
sala para el otro participante; no activa la recuperación de conexión ni guarda una partida.

Si la suspensión aparece durante la cuenta regresiva pública, la creación identifica al
jugador suspendido antes de guardar. La cola cierra únicamente su búsqueda y conserva el
stream del jugador habilitado, al que coloca al frente para el siguiente emparejamiento.
La cancelación indica el motivo general para no presentarlo como una desconexión del rival.

`Transport` convierte contratos gRPC a tipos de `Application`; la cola y el servicio de
emparejamiento conservan sus responsabilidades. La creación persistente y las confirmaciones
de partida siguen en `Features/Games/Application`. El acceso a invitados conserva su agrupación
actual porque comparte el cliente y el endpoint de emparejamiento. La pantalla de registro
de invitados permanece en acceso y consume `IGuestIdentityClient` de esta funcionalidad.
`PublicMatchNavigationContext`, utilizado para abrir el tablero, pertenece a los modelos
de `Features/Games` del cliente. No se añaden proyectos ni interfaces por este movimiento.

Las pruebas de `Matchmaking` y `Rooms` están agrupadas en `Features` dentro de ambos
proyectos de pruebas. El servidor distingue `Application`, `Transport` y `Support`;
las pruebas de aplicación de invitaciones están en `Rooms/Application/Invitations`.
El cliente distingue `Services` y `ViewModels`; los clientes simulados de salas están
en `Rooms/Support`. Las pruebas de acceso siguen en `Features/Authentication`.
Los movimientos conservan escenarios, aserciones y cuerpos de métodos.

```text
AtariGo.Server.Tests/Features/
  Matchmaking/
    Application/  Cola, emparejamiento e identidad invitada
    Transport/    Endpoint gRPC de emparejamiento
    Support/      Ciclo de partida controlado y reloj de emparejamiento
  Rooms/
    Application/  Estado de salas e inicio privado
      Invitations/ Invitaciones y límites y contenido del correo
    Transport/    Endpoints gRPC de salas e invitaciones
    Support/      Contexto de inicio privado, confirmación fallida y dobles de entrega

AtariGo.Client.Tests/Features/
  Matchmaking/
    Services/     Cliente gRPC de emparejamiento
    ViewModels/   Pantalla de búsqueda de rival
  Rooms/
    Services/     Clientes gRPC y sesión de sala privada
    ViewModels/   Creación, entrada, lobby privado e invitaciones
    Support/      Clientes simulados de salas e invitaciones
```

`ManualTimeProvider` y `TestRoomSessionService` están en `Server.Tests/Support`
porque también los utilizan acceso, partidas, Social o reportes. Los auxiliares de inicio
privado permanecen en `Features/Rooms/Support`, aunque los consuman pruebas de Games.
Las carpetas generales de pruebas `Rooms`, `RoomInvitations`, `Matchmaking`, `Services`
y `ViewModels` que contenían estos archivos ya no son necesarias. Las pruebas existentes
de integración y validación compartida conservan sus carpetas; no se crean proyectos nuevos.

`Shell/Views/MainWindow.xaml` asocia la ViewModel con la vista mediante sus namespaces de
`Features/Matchmaking`; la composición y los contratos Protobuf mantienen su comportamiento.

En `Rooms`, `RoomsService` conserva el bloqueo que coordina ocupar una plaza e invalidar
invitaciones. `RoomInvitationsService` conserva la validación de amistad y la coordinación
de la entrega; el transporte SMTP está en `Infrastructure/Email` y los recursos siguen en
`Properties`. El contenido de invitación pertenece a `Application/Invitations`.
La persistencia e inicio de partidas siguen en `Features/Games/Application`, que consume las reservas
de `Features/Rooms/Application`. `LobbyConfiguration` conserva una única definición en esa
carpeta y sigue siendo utilizada por `Matchmaking`. No se añaden proyectos ni modelos
duplicados para eliminar estas dependencias entre funcionalidades.

`Moderation` reúne reportes y sanciones. `ReportService` conserva la transacción que guarda
el reporte y crea la sanción cuando corresponde; `AccountSanctionService` consulta las
suspensiones activas que comprueba el inicio de partidas. La política, los umbrales, las
categorías y los resultados se mantienen. Las entidades y su configuración permanecen en
`Data` y el contrato Protobuf conserva su definición.

El diálogo, sus modelos y su cliente gRPC pertenecen a `Features/Moderation` en el cliente.
El tablero los consume con los imports actualizados y `MainWindow.xaml` utiliza la plantilla
del diálogo en su nuevo namespace. Los textos siguen en los recursos compartidos.
Las pruebas directas siguen `Application/Reports` y `Transport` en el servidor y
`ViewModels` y `Services` en el cliente. El doble de sanciones compartido está en
`Server.Tests/Features/Moderation/Support`. Se conservan los casos y sus aserciones.

`Profiles` agrupa la consulta y la edición del perfil con su pantalla de personalización.
La actualización del nombre conserva la notificación a `Sessions`. Los recursos de avatar y
`AvatarIdToImageConverter` siguen compartidos porque también los usa el lobby.
Si falla la carga o el guardado, personalización muestra el error en rojo y habilita
«Volver al lobby», independiente de la carga del perfil. El retorno libera la pantalla
y cancela su vida local sin enviar otro guardado. El aviso y esa salida se limpian al
reintentar la operación; se conserva el plazo gRPC existente.
`Leaderboard` conserva su consulta independiente; el lobby utiliza su cliente gRPC sin
cambiar de ubicación. No se crean pantallas ni modelos adicionales para uniformar carpetas.

Las pruebas directas de perfil están en `Features/Profiles`. Conservan sus escenarios,
incluida la consulta de clasificación que verifica el avatar actualizado; las pruebas del
lobby y de la política gRPC mantienen la verificación del cliente de clasificación.

En `Games` se conserva la separación entre coordinación, persistencia, conexiones de
partida y transiciones. El historial se agrupa en `Application/History` por consultar las
partidas terminadas; el transporte mantiene su endpoint independiente. `GameLogic` conserva
las reglas del tablero y su independencia de cliente, servidor y contratos.

El cliente reúne la sesión de juego, sus relojes y snapshots con las pantallas de tablero,
resultado e historial. `GameBoardVisuals.xaml` permanece en `Models` dentro de la funcionalidad;
la vista del tablero conserva la referencia relativa `../Models/GameBoardVisuals.xaml`.
La navegación, el audio y la presencia de cuenta conservan sus componentes compartidos.
Las partidas consumen los servicios y modelos de reportes de `Moderation`.

Las pruebas de partidas se agrupan en `Features/Games`. Las del servidor distinguen
`Application`, `Transport` y `Support`; las del cliente, `Services` y `ViewModels`.
`GameLifecycleServiceTests` pertenece ahora al bloque de aplicación de Games.
`SqlServerTestDatabase` y `GameStreamLogProvider` están en `Server.Tests/Support` porque
los utilizan varias funcionalidades. Se conservan los escenarios y las comprobaciones.

En `Social`, `FriendService` conserva la búsqueda y las solicitudes y `FriendshipsService`
conserva la eliminación de amistades. `FriendMutationCoordinator` está en la raíz de
`Features/Social/Application` porque coordina ambas operaciones; los mecanismos generales
permanecen en `Infrastructure/Concurrency`. La presencia continúa en `Sessions`. Los elementos de amigos
pertenecen a las ViewModels de Social aunque los consuman el lobby y las invitaciones de sala.
Esos consumidores actualizan imports sin cambiar su lógica. `MainWindow.xaml` referencia
las dos pantallas sociales mediante los namespaces de la funcionalidad.

Las pruebas de Social se agrupan en `Features/Social` de ambos proyectos. En el servidor,
`Application` y `Transport` distinguen servicios y endpoints; `Support` contiene la base
SQLite y la excepción de prueba compartidas. El host gRPC conserva el transporte local real.
En el cliente se distinguen `Services` y `ViewModels`. Se conservan casos y aserciones.

La sesión y la presencia están agrupadas en `Features/Sessions/Application` y
`Features/Sessions/Transport` del servidor y `Features/Sessions/Services` del cliente.
`SessionService` valida y cierra sesiones persistidas; `SessionConnectionRegistry` mantiene
las conexiones activas y distribuye eventos de presencia y cambios sociales. El endpoint
`SessionGrpcService` abre el dúplex y coordina sus streams. La funcionalidad es compartida
por acceso, salas y Social, sin pertenecer a una sola de ellas. La autenticación de cabeceras
`SessionRequestAuthentication` está en `Server/Infrastructure/Grpc`, utilizada por varios endpoints.
Las sesiones de partida conservan su ubicación en `Features/Games/Application/Sessions`.

Las pruebas directas de sesiones siguen la misma distribución en `Features/Sessions`:
`Application` y `Transport` en el servidor, y `Services` en el cliente. Conservan sus casos
y aserciones. `MainViewModel` actualiza sus imports y su namespace; el protocolo, la reconexión,
los callbacks y la interpretación de los eventos conservan su comportamiento.

En `Authentication`, el contenido de correo está en `Application/Email`; el envío SMTP
compartido está en `Infrastructure/Email`. Sus recursos permanecen en `Properties`.
La protección de tokens y códigos está en `Infrastructure/Security`, y las reglas de entrada
compartidas permanecen en `Contracts/Validation`. `App.xaml` inicia `Features/Authentication/Views/LoginView.xaml`;
`LoginView` conserva la composición de sus clientes y `MainWindow.xaml` referencia el diálogo
de cambio de contraseña mediante los namespaces de la funcionalidad. El registro de invitados
consume el cliente de `Matchmaking` sin separar su endpoint ni duplicar sus interfaces.

`MainWindow.xaml` usa los namespaces de `Features/Rooms` para sus plantillas. El lobby privado
incluye la vista de invitaciones mediante ese mismo namespace de vistas. Las interfaces de
navegación y los consumidores de presencia actualizan sus imports; conservan su responsabilidad.

`Shell` es el contenedor de la aplicación después del acceso. `MainWindow` presenta
la pantalla y el diálogo activos, y `MainViewModel` conserva la coordinación de sesión,
presencia, navegación y cierre que ya tenía. Ambos mantienen sus nombres y su comportamiento.
Su constructor recibe explícitamente `ClientSessionContext`, navegación e
`IMainWindowComponentFactory`. `Shell/Services/MainWindowComponentFactory` construye el controlador
de conexión de sesión y el panel de invitaciones recibidas para registrados con token, y el cliente de
identidad para invitados con credencial. La fábrica no retiene esos componentes ni crea una
identidad invitada nueva. El controlador de sesión sigue siendo obligatorio para registrados con
token. `NavigationService.CreateMainViewModel` entrega la fábrica y los datos; lo utilizan la
apertura tras el acceso, la ventana predeterminada y su reconstrucción al cambiar de idioma.
`MainViewModel` conserva la propiedad del panel y lo libera si falla la inicialización o se
destruye la ViewModel. `Dispose` no revoca la identidad invitada: la revocación explícita se
mantiene en los flujos actuales de salida y cierre. El orden de apertura del lobby e inicio
de presencia se conserva.

Después de `Dispose`, `CurrentViewModel` conserva la última pantalla y libera cualquier
pantalla distinta que reciba si implementa `IDisposable`, sin publicar un cambio ni volver
a liberar la última pantalla. `NavigateToMainMenu` descarta llamadas posteriores a la
liberación antes de crear un lobby. Navegación solo inicia la carga de perfil, la observación
de sala y la consulta de historial si la pantalla asignada quedó activa.

`MainViewModel` conserva un único manejador propio para el cierre del diálogo activo y lo
retira al cerrar, sustituir o liberar ese diálogo. El manejador identifica el diálogo de
origen y descarta eventos de diálogos anteriores. Opciones utiliza ese mismo manejador,
sin una suscripción adicional; el cierre se completa antes de aplicar audio e idioma.
Tras `Dispose` no se abren diálogos y cualquier diálogo recibido que implemente
`IDisposable` se libera. `ConfirmActionDialogViewModel` resuelve una única respuesta;
al liberarse sin respuesta, notifica `false` y descarta comandos y respuestas posteriores,
incluso mediante una referencia a `DialogViewModelBase`. La implementación base de cierre
permanece igual para los demás diálogos. Si el descarte abre otro diálogo desde un callback,
se conserva ese diálogo sin sobrescribir su suscripción.

Eliminar una amistad y confirmar la salida de la aplicación terminan sus esperas cuando
se descarta la confirmación. Sus consumidores conservan la referencia a su propio diálogo
y solo cierran ese diálogo durante la limpieza. Una partida terminada puede seguir
autorizando el cierre pendiente mediante su regla existente; un descarte no lo autoriza.

La salida explícita del invitado intenta revocar la credencial una sola vez y conserva el
plazo de la política gRPC. Los fallos de transporte se registran mediante capturas de
`RpcException`, `ClientRequestException` y `OperationCanceledException`. Antes de volver
al acceso, `MainViewModel` libera sus componentes; si ya se cerró durante la espera,
descarta la navegación tardía. La revocación sigue permitida después de `Dispose`, porque
el cierre de ventana también la solicita. No se vincula al token de vida ya cancelado ni
se reintenta automáticamente cuando falla.

`Features/Sessions/Services/SessionConnectionController` recibe `ISessionClient` y posee una
sola ejecución del dúplex, su cancelación y su supervisión. `Cancel` invalida los callbacks
pendientes y solicita cancelación; `StopAsync` espera la terminación local y la liberación
de recursos. Los inicios repetidos durante una ejecución o su parada no abren otro stream.
Cada ejecución identifica sus callbacks para descartar actualizaciones anteriores, incluso
si ya comenzó otra ejecución. La aplicación de eventos sigue realizándose en el hilo WPF.

`Dispose` impide nuevos inicios y solicita parada sin bloquear WPF; la supervisión continúa
hasta terminar y liberar la cancelación. Por eso el cambio de idioma y el cierre de ventana
siguen sin esperar síncronamente al transporte. La parada local no confirma que el servidor
ya haya procesado la desconexión. `LogoutAsync` espera la parada antes de ejecutar el logout
remoto; un fallo ya observado del dúplex no impide solicitarlo. Al cerrar sesión explícitamente,
`MainViewModel` impide nuevos inicios del dúplex, intenta el logout con el plazo finito de la
política gRPC y libera sus componentes antes de volver al acceso, aunque falle la comunicación.
El fallo se registra sin mostrar un aviso en el lobby ni reiniciar la conexión. Si la ventana
ya se cerró durante la espera, no abre otra pantalla. El fin del stream permite al servidor
retirar la presencia cuando detecta la desconexión; no confirma la revocación del token si
el logout remoto no se procesó.

La supervisión observa expresamente los fallos de las tareas antes de liberar sus recursos.
Los fallos inesperados se registran sin contenido privado y notifican `RequestFailed`;
no se convierten en expiración ni generan reintentos desde el controlador. Una sesión
expirada notifica una sola vez e impide reiniciar ese controlador. `GrpcSessionClient`
conserva el protocolo dúplex y su reconexión con esperas de 1, 2, 4 y hasta 5 segundos.
Las esperas de transporte no requieren volver al hilo WPF para terminar; los callbacks
de presentación se despachan explícitamente. Un `RpcException` originado al aplicar un
callback conserva su causa como fallo de procesamiento, evitando clasificarlo como una
desconexión de red que deba reintentarse.
Las reglas de presencia, actualización de amigos e invitaciones permanecen en sus
componentes actuales; no se incorpora heartbeat de aplicación.

`GameplaySession` limita cada episodio de recuperación a 30 segundos desde el primer
fallo detectado. Los reintentos no renuevan el plazo; solo un snapshot válido y aceptado
lo limpia. Al vencer, detiene los intentos, descarta acciones pendientes y notifica
`ConnectionRecoveryTimeout`. El tablero libera su sesión y vuelve al lobby con un aviso,
sin enviar una rendición ni decidir el resultado. Una cancelación confirmada por
`ServerRestart` también vuelve al lobby y muestra el texto localizado de partida cancelada
sin ganador. Se conserva la decisión del servidor para cualquier resultado de partida.

`MainViewModel` calcula el mensaje de presencia con prioridad para el fallo de conexión,
seguido de la carga inicial y de la lista confirmada vacía. Solo un snapshot nuevo limpia
el fallo vigente. Observa `Friends.CollectionChanged` para mantener el mensaje también
cuando la pantalla elimina una amistad tras confirmación del servidor, y retira esa
suscripción al liberarse. Los cambios de amigos no prueban por sí solos que se recuperó
la conexión. El error del comando de logout del lobby conserva su tratamiento actual.

`Shell/Services/GameScreenFactory` compone la búsqueda pública y los tableros privado y
público. Recibe la navegación y los datos del jugador mediante `ClientSessionContext`,
sin depender de `MainViewModel`. Crea los clientes de emparejamiento, juego y reportes
que necesita cada pantalla y devuelve su ViewModel inicializada. No posee ni destruye
el canal gRPC compartido.

`Shared/Behaviors/ModalFocusScope` gestiona el foco de las superposiciones dentro de cada
ventana. Las vistas delimitan su recorrido con `KeyboardNavigation.TabNavigation` y
`ControlTabNavigation` en modo `Cycle`. Al abrirse una capa, el comportamiento conserva
una referencia débil al foco anterior y solicita el foco de su contenido después de la
carga visual. La capa visible superior se determina por el árbol visual y `Panel.ZIndex`;
los intentos de enfocar controles ajenos a ella se rechazan. Al cerrar, se restaura el
control anterior si sigue visible, habilitado y pertenece a la capa permitida; en otro
caso se busca un destino válido. Los eventos se retiran al cerrar la ventana. Esta lógica
permanece en WPF, sin trasladar navegación de teclado a los ViewModels. El contorno azul
y halo de foco se definen globalmente en `App.xaml`.

La búsqueda transfiere su sesión de juego mediante `PreparedSession`. La fábrica la
reutiliza para el tablero público y solo crea una nueva cuando falta esa preparación.
El tablero devuelto es propietario de la sesión; si su inicialización falla, la fábrica
libera el tablero o la sesión adquirida y propaga el error. La pantalla anterior no se
sustituye hasta que la creación termina correctamente.

`NavigationService` conserva el despacho al hilo de interfaz, la selección de pantalla y
la asignación a `MainViewModel.CurrentViewModel`. Si ya no existe la ventana principal,
libera la sesión preparada recibida sin llamar a la fábrica. El setter de la pantalla
activa conserva la liberación de su predecesora. Estos ajustes no modifican presencia,
confirmaciones de emparejamiento ni reconexión. Las pruebas específicas de la fábrica
están en `Client.Tests/Shell/Services`.

`Features/Lobby` contiene el menú principal registrado y el invitado. El lobby registrado
reúne las acciones de juego, perfil y Social, además de la clasificación. Esos servicios
permanecen en sus funcionalidades; el lobby consume sus contratos. El lobby invitado
expone las acciones disponibles para ese tipo de jugador. `RegisteredLobbyContext` está
en `Models` porque transporta los datos y dependencias existentes de esa composición.
`NavigationService.CreateRegisteredLobby` completa los clientes del lobby. Conserva el
`IProfileClient` recibido en el contexto y crea `GrpcProfileClient` solo si falta ese cliente
y hay un token de sesión. `MainViewModel` entrega los amigos, avatar, invitaciones y callbacks
compartidos sin construir el adaptador de perfil. La copia del contexto conserva esas referencias.
El lobby privado sigue en Rooms: representa una sala concreta y su preparación de partida.
Su salida no depende de confirmar el cierre remoto: si falla, libera la sesión local y
regresa al lobby con un aviso. Cuando ya perdió sincronización, ofrece «Volver al lobby»
sin enviar otra salida remota. `PrivateRoomSession` mantiene un único plazo de recuperación
de 30 segundos desde la primera interrupción detectada; cancela los intentos pendientes al
vencer y solicita volver al lobby. El plazo no se reinicia con cada reintento. Las respuestas
tardías se descartan mediante cancelación y liberación del propietario. La salida remota
conserva el plazo gRPC existente y no se presenta como confirmada cuando falla.

`Shared/Services/Navigation` conserva la navegación y consume tanto Shell como Lobby.
Las plantillas XAML de la ventana apuntan a `Features/Lobby`; el cierre, el audio y los
bindings conservan sus conexiones. Las pruebas directas de `MainViewModel` están en
`Client.Tests/Shell/ViewModels`, y las del lobby registrado en
`Client.Tests/Features/Lobby/ViewModels`. Se conservan escenarios y aserciones existentes.

Los componentes compartidos quedan organizados así:

```text
AtariGo.Server/Infrastructure/
  Concurrency/  Bloqueos y arrendamientos de operaciones compartidos
  Configuration/ Configuración de conexión a SQL Server y endpoints de red
  Diagnostics/  Bitácora de servidor e interceptor de errores gRPC
  Email/        Mensaje de correo, entrega, cliente SMTP y configuración
  Grpc/         Autenticación de cabeceras compartida por los endpoints
  Security/     Protección y representación de tokens y códigos

AtariGo.Client/Shared/
  Commands/     Comandos síncronos y asíncronos de presentación
  Converters/   Conversión de avatar compartida entre perfil y lobby
  Models/       Contexto de sesión y representación común de fallos
  Services/
    Audio/      Música y efectos de sonido
    Diagnostics/ Bitácora local
    Navigation/ Navegación y composición de pantallas
    Transport/  Canal gRPC, política de llamadas y diagnóstico de streams
  ViewModels/
    Dialogs/    Base de diálogos, confirmación y opciones
  Views/
    Dialogs/    Vistas de confirmación y opciones
```

`ViewModelBase` está en `Shared/ViewModels`; `ClientFailureMessages` está en
`Shared/Services`. La navegación sigue componiendo pantallas de varias funcionalidades.
Su ubicación compartida describe ese alcance y no implica independencia de `Features`.
`Infrastructure/Grpc` también consume los servicios de sesión para autenticar cabeceras.
No se añaden proyectos ni se exige que todas las funcionalidades tengan las mismas carpetas.

`AccountSanctionGrpcErrors` pertenece a `Features/Moderation/Transport`: traduce
suspensiones a errores gRPC y lo consumen salas y emparejamiento. El contenido de los
correos pertenece a Authentication o Rooms; el mecanismo SMTP permanece compartido.

Las pruebas técnicas siguen `Server.Tests/Infrastructure` y `Client.Tests/Shared`.
Las del contenido de correo están con Authentication y Rooms. Esta organización conserva
los casos y sus aserciones; no constituye una revisión de cada flujo de prueba.

| Proyecto o carpeta | Responsabilidad actual |
| --- | --- |
| `AtariGo.Client/Shell/Views` | Ventana principal y plantillas que asocian las pantallas y diálogos con sus ViewModels. |
| `AtariGo.Client/Shell/ViewModels` | Pantalla y diálogo activos, ciclo de vida de sesión y distribución de eventos de presencia. |
| `AtariGo.Client/Features/Lobby` | Lobbies registrado e invitado, sus acciones de presentación y contexto del lobby registrado. |
| `AtariGo.Client/Shared/Services` | Audio, navegación, transporte y diagnósticos compartidos. |
| `AtariGo.Client/Shared/Services/Navigation` | Servicio de navegación del cliente y su interfaz. |
| `AtariGo.Client/Features/Rooms/Services` | Clientes gRPC de salas e invitaciones, sesión de sala privada e interfaces correspondientes. |
| `AtariGo.Client/Features/Games/Services` | Sesión de partida, cliente y stream gRPC, sincronización del reloj, validación de snapshots y consulta del historial de partidas. |
| `AtariGo.Client/Features/Matchmaking/Services` | Cliente gRPC e interfaces para la búsqueda pública y la creación y revocación de credenciales de invitado. |
| `AtariGo.Client/Features/Authentication/Services` | Clientes de inicio de sesión, registro y contraseñas, mensajes de autenticación y fábrica de diálogos de inicio de sesión. |
| `AtariGo.Client/Features/Social/Services` | Clientes gRPC e interfaces para buscar usuarios, gestionar solicitudes de amistad y eliminar amistades. |
| `AtariGo.Client/Features/Sessions/Services` | Cliente gRPC de sesión de cuenta, interfaz y callbacks de presencia, conexión y cierre de sesión. |
| `AtariGo.Client/Shared/Services/Transport` | Canal gRPC compartido, configuración de conexión, política de llamadas y clasificación de fallos de comunicación. |
| `AtariGo.Client/Features/Profiles/Services` | Cliente gRPC e interfaz para consultar y actualizar perfiles de usuario. |
| `AtariGo.Client/Features/Leaderboard/Services` | Cliente gRPC e interfaz para consultar la clasificación de jugadores. |
| `AtariGo.Client/Features/Moderation/Services` | Cliente gRPC e interfaz para enviar reportes de jugadores desde una partida. |
| `AtariGo.Client/Shared/Services/Diagnostics` | Inicializa y escribe la bitácora local. Cada ejecución usa un archivo `client-<fecha-y-hora-UTC>-<id-del-proceso>.log` en `%LOCALAPPDATA%\AtariGo\logs`. |
| `AtariGo.Client/Shared/Services/Audio` | Reproducción de música del menú y de partidas, y efectos de sonido del tablero. |
| `AtariGo.Contracts/Protos` | Definiciones Protobuf y servicios gRPC compartidos por cliente y servidor. |
| `AtariGo.Contracts/Diagnostics` | Formato común de fecha y traza de excepción e identificador de correlación usado por los dos procesos. |
| `AtariGo.Contracts/Validation` | Reglas de entrada compartidas entre cliente y servidor. |
| `AtariGo.Server/Infrastructure/Grpc` | Autenticación de cabeceras compartida por los endpoints de las funcionalidades. |
| `AtariGo.Server/Infrastructure/Diagnostics` | Escribe `server-<fecha-y-hora-UTC>-<id-del-proceso>.log` en `%LOCALAPPDATA%\AtariGo\logs` de la cuenta del servidor. Contiene el interceptor que registra excepciones gRPC imprevistas. |
| `AtariGo.Server/Features/Games/Transport` | Adaptadores gRPC para iniciar una partida privada y conectar a los jugadores, contexto del stream dúplex y conversión de mensajes de partida. |
| `AtariGo.Server/Features/Matchmaking/Transport` | Adaptador gRPC para la búsqueda pública y la creación y revocación de identidades invitadas. |
| `AtariGo.Server/Features/Rooms/Transport` | Adaptadores gRPC de salas e invitaciones y conversión compartida de salas, participantes y resultados. |
| `AtariGo.Server/Features/Sessions/Application` | Validación y cierre de sesiones persistidas, registro de conexiones activas y distribución de presencia. |
| `AtariGo.Server/Features/Sessions/Transport` | Adaptador gRPC de conexión de cuenta, presencia y cierre de sesión, junto con los streams de sesión. |
| `AtariGo.Server/Features/Authentication/Transport` | Adaptadores gRPC de acceso, registro, recuperación y cambio de contraseña. |
| `AtariGo.Server/Features/Social/Transport` | Adaptadores gRPC de búsqueda, solicitudes y eliminación de amistades, con carga completa de solicitudes pendientes. |
| `AtariGo.Server/Infrastructure/Email` | Envío de correos y configuración SMTP compartidos. El contenido de cada correo permanece en su funcionalidad. |
| `AtariGo.Server/Features/Games/Application/Sessions` | Registro de conexiones y progreso de partidas en memoria, con sus eventos, snapshots y modelos de chat. |
| `AtariGo.Server/Features/Games/Application/Persistence` | Lectura y escritura de partidas y reconstrucción del tablero a partir de los movimientos guardados. |
| `AtariGo.Server/Features/Games/Application/Transitions` | Reglas de inicio, reloj, reconexión y confirmación de turnos. |
| `AtariGo.Server/Data` | `AtariGoDbContext`, entidades y configuración de EF Core para SQL Server. |
| `AtariGo.GameLogic` | Estado y reglas del tablero: movimientos, capturas y resultado por meta de capturas. |
| Proyectos `*.Tests` | Pruebas del cliente, servidor y motor de reglas. No existe un proyecto de pruebas exclusivo de `Contracts`. |

Las referencias entre proyectos de producción son: `Client` → `Contracts`, `Server` →
`Contracts` y `GameLogic`. `GameLogic` no depende de los otros proyectos. Una jugada sale del
cliente por gRPC, entra en `Server/Features/Games/Transport`, se procesa en `Server/Features/Games/Application` con
`GameLogic` y, cuando corresponde, se guarda mediante `Server/Data`. El servidor decide si
acepta el movimiento; la validación del cliente no sustituye esa decisión.

## Mezclas identificadas

1. Algunas ViewModels fuera del acceso, como
   [RegisteredPlayerLobbyViewModel](../AtariGo.Client/Features/Lobby/ViewModels/RegisteredPlayerLobbyViewModel.cs),
   todavía construyen clientes gRPC concretos. La composición de autenticación, registro de
   cuentas, recuperación e ingreso como invitado ya está separada; otras pantallas requieren
   su ajuste dentro del alcance que se autorice.
2. El tamaño del tablero aparece en [GameRules del cliente](../AtariGo.Client/Features/Games/Models/GameRules.cs)
   y en el XAML, además de la definición del motor. La decisión vigente es mantener siempre
   un tablero de 9 × 9. Queda por revisar la repetición en la presentación; no se propone
   admitir otros tamaños. Las opciones de captura de privadas ya utilizan una regla compartida.

El uso directo de `AtariGoDbContext` en servicios de `Application`, como
[ProfileService](../AtariGo.Server/Features/Profiles/Application/ProfileService.cs), es una decisión
válida para la arquitectura por capas actual. No obliga a crear un repositorio por tabla ni
se considera, por sí solo, un defecto que deba corregirse en esta propuesta.

## Límites dentro de los mismos proyectos

```text
AtariGo.Client
  Features/<Área>/      Presentación y servicios de cada funcionalidad
  Shared/               Comandos, navegación, transporte y presentación compartidos
  Shell/                Ventana principal, pantalla activa y coordinación de sesión
  Assets                Audio y avatares
  Localization          Recursos de idioma

AtariGo.Contracts
  Protos                Contratos de comunicación
  Validation            Reglas de entrada compartidas existentes
  Diagnostics           Formato de trazas y correlación

AtariGo.Server
  Features/<Área>/
    Transport/          Adaptadores gRPC y conversión de mensajes
    Application/        Casos de uso, modelos internos y coordinación
  Infrastructure/       Mecanismos técnicos compartidos
  Data/                 EF Core y SQL Server
  Properties/           Recursos de los correos
  Program.cs            Registro y composición de dependencias

AtariGo.GameLogic       Reglas y estado del tablero
```

Las dependencias de los flujos se recorren así:

```text
Client/Features/<Área>/Views → ViewModels → interfaces y Services de la funcionalidad
Client/Features/<Área>/Services gRPC → Shared/Services/Transport y Contracts
Server/Features/<Área>/Transport → Contracts y Application
Server/Features/<Área>/Application → Data y GameLogic, según el caso de uso
Client y Server/Application → Contracts/Validation, para reglas de entrada compartidas
Server/Program.cs → composición de todas las partes del servidor
```

`Transport` traduce solicitudes y resultados sin consultar directamente el contexto
de datos. Los tipos Protobuf deben quedar en el límite gRPC de las áreas que se ajusten;
`Application` expresa sus eventos y resultados con tipos propios. `Contracts/Validation`
permanece como biblioteca compartida de reglas de entrada y el servidor sigue validando
las solicitudes de manera autoritativa. El acceso directo de `Application` a `Data` se
mantiene mientras sirva al caso de uso y no se filtre hacia el adaptador gRPC.

`GameLogic` conserva las reglas del tablero. El reloj, las conexiones y el ciclo de una
partida en línea permanecen en `Server/Features/Games/Application`. Las funcionalidades
pueden consumir servicios de otras áreas cuando la operación lo requiere; mover carpetas
no establece una separación entre ensamblados ni cambia esas dependencias.

## Ajustes puntuales y orden sugerido

El primer ajuste está aplicado en reportes: `ReportsGrpcService` convierte la categoría
Protobuf a `Features/Moderation/Application/Reports/ReportSubmissionCategory`. `SubmitReportCommand` utiliza
ese tipo y `ReportService` lo valida y convierte a `DatabaseValues` al crear la entidad.
Las categorías no especificadas o desconocidas conservan el resultado `InvalidRequest`.
El contrato Protobuf y los valores persistidos se mantienen.

El ajuste de emparejamiento también está aplicado: la cola, los tickets y
`PublicMatchmakingService` utilizan `MatchmakingNotification` y sus cinco variantes
inmutables de aplicación. `MatchmakingGrpcService` las convierte a los mensajes Protobuf
existentes al escribir el stream. El instante de fin de cuenta regresiva se conserva como
`DateTimeOffset` hasta ese límite, donde se convierte a milisegundos Unix. Se mantienen el
orden de entrega, las reglas de emparejamiento y la sincronización de la creación de partida.

El ajuste del acceso también está aplicado: el constructor predeterminado de `LoginView`
compone los clientes gRPC de autenticación, registro, recuperación e identidad invitada. Entrega a
`LoginViewModel` navegación, autenticación y `ILoginDialogFactory`, respetando el máximo de
tres parámetros. `LoginDialogFactory` recibe las interfaces de registro, recuperación e
identidad invitada; cada método de creación recibe la navegación de la pantalla. Crea los
tres tipos de diálogo sin exponer una colección genérica de servicios. Los diálogos de registro
e invitados requieren su cliente y dejan de construirlo por omisión. Cada diálogo nuevo conserva
estado propio, y `LoginViewModel` sigue liberando el diálogo sustituido. Al cambiar de idioma,
la navegación existente conserva la ViewModel y sus dependencias. Al cerrar el diálogo de
invitados se conserva la cancelación y la revocación de una credencial recibida tarde. Este
ajuste no incluye la composición de `MainViewModel`.

La búsqueda de amigos también recibe su cliente de forma explícita: `NavigationService`
construye `GrpcFriendClient` con el token de sesión al abrir la pantalla y lo entrega como
`IFriendClient` a `FriendSearchViewModel`. La ViewModel ya no recibe el token ni construye
el adaptador. Si no hay token, navegación entrega `null` explícitamente y se conserva el
error localizado al buscar o enviar una solicitud. También se mantienen la cancelación
al liberar la ViewModel y el descarte de resultados y confirmaciones tardías.

La pantalla de solicitudes sigue el mismo criterio: `NavigationService` construye su
`GrpcFriendClient` y lo entrega explícitamente a `FriendRequestsViewModel`, que comparte
el `IFriendClient` con `SentFriendRequestsViewModel`. Se elimina `FriendRequestsContext`:
solo aportaba el token para crear el adaptador y validaba una colección de amigos que la
pantalla no utilizaba. Se mantienen la carga inicial, la actualización de ambas listas,
las respuestas a solicitudes, el error localizado cuando falta el cliente y la cancelación
de operaciones pendientes al liberar la pantalla, descartando sus respuestas tardías.

Al crear el lobby registrado, `NavigationService` usa el token de sesión para construir
`GrpcFriendshipsClient` y entrega su interfaz en `RegisteredLobbyContext`. El lobby pasa
`IFriendshipsClient` y su colección de amigos a `FriendRemovalViewModel`. La eliminación
actualiza esa misma colección tras la confirmación del servidor. Si falta el token,
el lobby recibe `null` y el comando muestra el aviso localizado. Al salir del lobby se
cancelan las operaciones pendientes y se descartan sus respuestas tardías.

Las metas de captura de partidas privadas se definen en
`Contracts/Validation/PrivateRoomCaptureGoalRules`: ofrece un catálogo de solo lectura con
1, 3 y 5, la selección inicial de 1 y la validación utilizada por el cliente y `RoomsService`.
Las pantallas de creación y lobby consumen el catálogo, y `PrivateRoomSession` valida la
selección antes de iniciar. El servidor sigue comprobando que los cambios los solicite el
anfitrión. `Client/Features/Games/Models/GameRules` conserva un alias a la meta inicial para el tablero;
ya no contiene otra definición de las opciones de privadas. Las públicas mantienen su meta
fija de 1 en `PublicGameRules`, independiente del catálogo de privadas. `GameLogic` conserva
su independencia y el conteo acumulado de capturas. La restricción SQL `CaptureGoal IN (1, 3, 5)`
permanece y una prueba con SQL Server LocalDB comprueba su consistencia con la regla compartida.
Este ajuste mantiene el tablero fijo de 9 × 9 y los contratos Protobuf existentes.

La posición inicial del tablero también se define en `GameLogic/Models/GameState`: dos
fichas negras y dos blancas forman el corte en cruz. Con filas y columnas desde cero, la
negra central está en (4, 4), las blancas en (3, 4) y (4, 5), y la otra negra en (3, 5).
La partida comienza con negras por jugar, turno 1, cero capturas y sin última jugada.
Las cuatro fichas son parte de la posición inicial, no movimientos guardados. El historial
de repetición contiene esa posición completa desde el inicio y usa la misma codificación
que el motor para las jugadas siguientes. El servidor utiliza este estado al crear y
reconstruir partidas; el cliente representa las fichas recibidas en el snapshot. Por decisión
del responsable se adopta esta regla única sin compatibilidad con partidas antiguas que
comenzaron vacías; este cambio no transforma ni elimina los registros existentes.

La vista mantiene oculto el tablero y muestra el estado de conexión hasta que
`GameBoardViewModel.IsBoardInitialized` confirma la aplicación del primer snapshot válido.
El turno interactivo requiere esa inicialización; los comandos comprueban también que la
casilla esté vacía. La sesión no encola jugadas antes del primer snapshot y el servidor
rechaza intentos anticipados o sobre las casillas ocupadas, independientemente del cliente.

Los siguientes ajustes quedan pendientes:

1. Al modificar la creación de otras pantallas del cliente, concentrar la construcción de sus
   clientes gRPC en el punto de entrada correspondiente y entregar interfaces a las
   ViewModels. No se requiere un nuevo proyecto ni un contenedor adicional.
2. Revisar la repetición del tamaño fijo del tablero en el cliente y su XAML, conservando
   9 × 9 y la validación de compatibilidad con el snapshot del servidor. No introducir
   soporte para tamaños variables como parte de esa revisión.

La sesión y la presencia ya usan `Session.Connect` mediante un stream gRPC dúplex: el cliente
envía un evento inicial y el servidor publica el estado y los cambios de presencia. No hay
heartbeat de aplicación. Los pings `keep-alive` de HTTP/2 pertenecen al transporte, no a la
lógica de presencia. La organización de `Shell` y `Features/Lobby` conserva los cuerpos
de métodos de la ventana principal y los lobbies. No cambia `session.proto`, el mapeo de
sesión, la reconexión ni las reglas de partidas. El estado de salas, emparejamiento y sesiones
de juego que hoy reside en memoria tampoco se convierte en persistente por ordenar estas
capas; su alcance operativo debe evaluarse por separado si se requiere más de una instancia
del servidor o continuidad tras reinicios.

## Organización de los adaptadores gRPC del servidor

El registro de cuentas verifica el correo antes de crear filas de usuario, credenciales y
perfil. `RegistrationGrpcService` inicia, confirma, reenvía o cancela la verificación mediante
`RegistrationVerificationService`. `PendingRegistrationStore` conserva en RAM los intentos,
sus límites de envío y resultados recientes; `RegistrationCodeService` prepara el código
protegido y utiliza el transporte de correo existente. `RegistrationService` valida los datos,
prepara el hash de contraseña y guarda el grafo completo mediante un único `SaveChangesAsync`.
`RegistrationPreparation` utiliza `Prepared` cuando los datos están preparados y comienza en
`Error` por omisión. `Success` se reserva para el guardado confirmado de la cuenta;
`Prepared` es un estado interno y no se publica como resultado exitoso por gRPC.
Las restricciones únicas de la BD resuelven los conflictos concurrentes. No hay tablas,
columnas ni migraciones nuevas. Un reinicio elimina los pendientes; si el guardado ya terminó,
la cuenta queda completa aunque se pierda la respuesta y deba intentarse el inicio de sesión.

En el cliente, `RegisterDialogViewModel` conserva las etapas de formulario y confirmación,
limpia contraseñas tras preparar el intento y utiliza `VerificationCodeInput` para el código.
El éxito confirmado de registro o recuperación sustituye el formulario por
`AuthenticationResultDialogViewModel`; su botón Aceptar devuelve al inicio de sesión.
Una respuesta no confirmada no se presenta como éxito ni se repite automáticamente.

`Features/Games/Transport` agrupa los adaptadores de partida, el contexto del stream y su mapeador.
`Features/Rooms/Transport` agrupa los adaptadores de salas e invitaciones y su mapeador compartido.
`Features/Matchmaking/Transport` contiene el adaptador de búsqueda pública e identidad invitada.
`Features/Sessions/Transport` agrupa el adaptador de sesión de cuenta y el par de streams de la
conexión dúplex. `SessionRequestAuthentication` vive en `Infrastructure/Grpc` y sirve a varios endpoints.
`Features/Authentication/Transport` agrupa los endpoints de acceso, registro, recuperación y cambio
de contraseña.
`Features/Social/Transport` agrupa los endpoints de búsqueda y amistades con carga completa de solicitudes pendientes.

El objetivo es que, al partir de una operación del jugador, sea fácil encontrar el endpoint,
la clase que toma la decisión y el componente que conserva el estado. Cada funcionalidad
reúne sus adaptadores y su aplicación; la infraestructura técnica queda identificada aparte.

```text
AtariGo.Server/
  Features/       Funcionalidades migradas
    Moderation/   Reportes de jugadores y sanciones
    Profiles/     Consulta y edición del perfil
    Leaderboard/  Clasificación global de jugadores
    Games/        Partidas, tablero, chat, relojes e historial
    Social/       Búsqueda de jugadores, solicitudes y amistades
    Sessions/     Aplicación y transporte de sesión de cuenta y presencia
    Authentication/ Aplicación y transporte de acceso, registro y contraseñas
    Matchmaking/  Aplicación y transporte del emparejamiento público
    Rooms/        Aplicación y transporte de salas e invitaciones
  Data/           DbContext, entidades y configuración de SQL Server
  Infrastructure/ Componentes técnicos compartidos
    Concurrency/  Mecanismos de sincronización
    Configuration/ Configuración de red y base de datos
    Diagnostics/  Bitácora e interceptor de errores
    Email/        Entrega de correo y SMTP
    Grpc/         Autenticación de cabeceras
    Security/     Protección de tokens y códigos
  Program.cs      Registro de dependencias y endpoints
```

Cada área puede usar los casos de uso que necesite, aunque sus carpetas de transporte y aplicación
tengan nombres distintos. Los endpoints de salas e invitaciones están agrupados en transporte
y sus casos de uso siguen en `Features/Rooms/Application` y
`Features/Rooms/Application/Invitations`. Los modelos internos se traducen a Protobuf en los adaptadores de transporte.
Las reglas del tablero pertenecen a `GameLogic` y las decisiones de la partida en línea a
`Features/Games/Application`.

### Dónde empezar en el servidor

El inventario de endpoints vigentes se consulta en [Program.cs](../AtariGo.Server/Program.cs#L176)
y sus operaciones remotas en [Protos](../AtariGo.Contracts/Protos). La siguiente tabla señala
los puntos de entrada y los responsables principales de los flujos centrales.

| Si quiero revisar… | Punto de entrada actual | Quién toma la decisión o conserva el estado |
| --- | --- | --- |
| Acceso y verificación | [AuthenticationGrpcService](../AtariGo.Server/Features/Authentication/Transport/AuthenticationGrpcService.cs) | `AuthenticationService` coordina el acceso y `LoginChallengeService` gestiona el reto y crea la sesión al confirmarlo. |
| Presencia y cierre de sesión | [SessionGrpcService](../AtariGo.Server/Features/Sessions/Transport/SessionGrpcService.cs) | `SessionService` valida y cierra la sesión de cuenta. `SessionConnectionRegistry` mantiene las conexiones y distribuye los cambios de presencia. |
| Crear, entrar u observar una sala | `RoomsGrpcService` | `RoomsService` controla integrantes, configuración, versión y vencimiento. |
| Enviar o aceptar una invitación | `RoomInvitationsGrpcService` | `RoomInvitationsService` comprueba la relación de amistad y coordina el envío. `RoomsService` aplica los cambios que afectan a la sala y sus invitaciones. |
| Iniciar una partida privada o pública | `GameLifecycleGrpcService` para privada y [MatchmakingGrpcService](../AtariGo.Server/Features/Matchmaking/Transport/MatchmakingGrpcService.cs) para pública | `RoomsService` reserva el inicio privado y `PublicMatchmakingService` coordina el emparejamiento. `GameLifecycleService` crea la partida en ambos casos. |
| Jugar, rendirse o reconectarse a una partida | `GameSessionGrpcService.Connect` | `GameCoordinator` coordina las operaciones. `GameCommandService` procesa acciones y transiciones con las reglas y la persistencia de la partida. |
| Entender por qué venció un turno | `GameClockService` | El servicio en segundo plano pide al coordinador avanzar las partidas pendientes. `GameClock` y las reglas de conexión y confirmación determinan las transiciones. |
| Buscar jugadores, responder solicitudes o eliminar una amistad | [FriendDirectoryGrpcService](../AtariGo.Server/Features/Social/Transport/FriendDirectoryGrpcService.cs) o [FriendshipsGrpcService](../AtariGo.Server/Features/Social/Transport/FriendshipsGrpcService.cs) | `FriendService` gestiona búsqueda y solicitudes. `FriendshipsService` elimina relaciones. Ambos actualizan la presencia cuando corresponde. |
| Consultar resultados, clasificación o enviar un reporte | `GameHistoryGrpcService`, `LeaderboardGrpcService` o `ReportsGrpcService` | `GameHistoryService` consulta resultados, `LeaderboardService` construye la clasificación y `ReportService` procesa reportes. |

Al colocar una ficha, [GameSessionGrpcService](../AtariGo.Server/Features/Games/Transport/GameSessionGrpcService.cs)
recibe la acción. [GameCoordinator](../AtariGo.Server/Features/Games/Application/GameCoordinator.cs)
serializa el trabajo por partida y llama a `GameCommandService`, que carga el estado y
procesa la acción. `GameActionProcessor` usa `GameRulesEngine` para aplicar las reglas del
tablero, y [GamePersistenceService](../AtariGo.Server/Features/Games/Application/Persistence/GamePersistenceService.cs)
guarda los cambios que correspondan.
[GameSessionRegistry](../AtariGo.Server/Features/Games/Application/Sessions/GameSessionRegistry.cs)
publica los eventos internos y el adaptador gRPC los traduce y envía. Si el problema está
en reconstruir el tablero desde los movimientos guardados, el punto de búsqueda es
[GameReplayService](../AtariGo.Server/Features/Games/Application/Persistence/GameReplayService.cs).
Si el estado es correcto pero se envía mal un campo, se revisa
[GameSessionMapping](../AtariGo.Server/Features/Games/Transport/GameSessionMapping.cs).

Las operaciones de sala, la aceptación de invitaciones y el inicio de partida privada
convierten la sala con [RoomGrpcMapping](../AtariGo.Server/Features/Rooms/Transport/RoomGrpcMapping.cs).

Para revisar qué ocurre al vencer un plazo de partida, consultar
[GameClock](../AtariGo.Server/Features/Games/Application/Transitions/GameClock.cs) y las reglas
de conexión y confirmación de turno en `Features/Games/Application/Transitions`.

### Orden de los ajustes

1. **Aplicado.** Agrupar `GameSessionGrpcService`, `GameLifecycleGrpcService`,
   `GameSessionStreamContext` y el mapeador de partidas en `Features/Games/Transport`, con sus
   namespaces y referencias actualizados. El mapa vincula los endpoints de partida y sala
   con las clases que toman decisiones y conservan el estado.
2. **Aplicado.** Reunir las conversiones de acciones, resultados, chat y snapshots en
   `GameSessionMapping`, incluida la representación de los relojes. `GameSessionGrpcService`
   autentica al jugador y coordina la apertura, el intercambio y el cierre del stream.
3. **Aplicado.** Agrupar los adaptadores de salas e invitaciones en `Features/Rooms/Transport`.
   `RoomGrpcMapping` convierte las salas y sus participantes a Protobuf y traduce los
   resultados de operaciones de sala a estados gRPC cuando corresponde.
4. **Aplicado.** Agrupar el registro de conexiones y progreso de partidas en memoria con
   sus modelos de sesión y entrega en `Features/Games/Application/Sessions`. `GameCoordinator` y
   `GameLifecycleService` siguen como puntos de entrada de aplicación en `Features/Games/Application`.
5. **Aplicado.** Agrupar `GamePersistenceService` y `GameReplayService` en
   `Features/Games/Application/Persistence` para localizar la carga, el guardado y la reconstrucción.
6. **Aplicado.** Agrupar las reglas de inicio, reloj, conexión y confirmación de turno en
   `Features/Games/Application/Transitions`. `GameCommandService` aplica las transiciones y
   `GameClockService` supervisa cuándo revisar plazos.
7. **Aplicado.** `Begin` y `Acknowledge` reciben un `GameTurnConfirmationContext` con la
   versión, la hora y la duración del turno. `Reconnect` restablece la conexión del jugador
   y delega la recuperación del reloj a `RestoreTurnTiming`.
8. **Aplicado.** Ubicar `MatchmakingGrpcService` en `Features/Matchmaking/Transport` y actualizar
   sus referencias en el arranque y en las pruebas de integración.
9. **Aplicado.** Agrupar `SessionGrpcService` y `SessionDuplexStreams` en
   `Features/Sessions/Transport` y actualizar sus referencias en el arranque y en las pruebas.
10. **Aplicado.** Agrupar `AuthenticationGrpcService`, `RegistrationGrpcService`,
    `PasswordRecoveryGrpcService` y `CredentialsGrpcService` en `Features/Authentication/Transport`
    y actualizar sus referencias en el arranque y en las pruebas de integración.
11. **Aplicado.** Agrupar `FriendDirectoryGrpcService` y `FriendshipsGrpcService` en `Features/Social/Transport` y actualizar sus referencias.

Cada paso se verificará de forma independiente. Los movimientos de archivos se revisarán
con sus namespaces, registros y pruebas consumidoras. Las extracciones deberán conservar
los contratos y el comportamiento observable, incluido el orden de los eventos, los estados
gRPC, la reconexión y el cierre de la llamada. Para verificar cambios de código se seguirá el
criterio de revisión de este documento.

`RoomsService` mantiene bajo el mismo bloqueo acciones como ocupar un lugar e invalidar
otras invitaciones. Toda separación debe preservar esa operación conjunta.

## Criterio de revisión

En cada ajuste, comprobar que el comportamiento y los contratos externos se preservan,
que el adaptador gRPC traduce tipos sin asumir tareas de persistencia y que el caso de uso
no depende de mensajes Protobuf nuevos. Para cambios de código, aplicar el
[estándar vigente](../CODING_STANDARD.md) y ejecutar la compilación y pruebas indicadas en
[AGENTS.md](../AGENTS.md). Una compilación o prueba local no demuestra por sí sola la
conexión entre computadoras, la presencia ni el funcionamiento del lobby.

Las solicitudes de amistad recibidas y enviadas se consultan completas, filtradas por
propietario y estado pendiente, ordenadas por fecha e identificador descendentes. La vista
conserva el desplazamiento y la actualización, sin páginas ni botón de cargar más. Los campos
Protobuf retirados quedan reservados; no se cambia el esquema de la base de datos.
