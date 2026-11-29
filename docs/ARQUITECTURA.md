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

| Proyecto o carpeta | Responsabilidad actual |
| --- | --- |
| `AtariGo.Client/Views` | Presentación WPF e interacción necesaria con controles. |
| `AtariGo.Client/ViewModels` | Estado, comandos y comportamiento de las pantallas; algunas ViewModels construyen clientes gRPC concretos. |
| `AtariGo.Client/Services` | Adaptadores gRPC, navegación y coordinación de sesiones del cliente. |
| `AtariGo.Contracts/Protos` | Definiciones Protobuf y servicios gRPC compartidos por cliente y servidor. |
| `AtariGo.Contracts/Validation` | Reglas de entrada compartidas entre cliente y servidor. |
| `AtariGo.Server/Services` | Endpoints gRPC, autenticación de solicitudes y traducción entre mensajes de transporte y tipos de aplicación. |
| `AtariGo.Server/Application` | Casos de uso, coordinación y estado del servidor; algunos componentes usan mensajes Protobuf y varios usan EF Core directamente. |
| `AtariGo.Server/Data` | `AtariGoDbContext`, entidades y configuración de EF Core para SQL Server. |
| `AtariGo.GameLogic` | Estado y reglas del tablero: movimientos, capturas y resultado por meta de capturas. |
| Proyectos `*.Tests` | Pruebas del cliente, servidor y motor de reglas. No existe un proyecto de pruebas exclusivo de `Contracts`. |

Las referencias entre proyectos de producción son: `Client` → `Contracts`, `Server` →
`Contracts` y `GameLogic`. `GameLogic` no depende de los otros proyectos. Una jugada sale del
cliente por gRPC, entra en `Server/Services`, se procesa en `Server/Application/Games` con
`GameLogic` y, cuando corresponde, se guarda mediante `Server/Data`. El servidor decide si
acepta el movimiento; la validación del cliente no sustituye esa decisión.

## Mezclas identificadas

1. Algunas ViewModels fuera del acceso, como
   [RegisteredPlayerLobbyViewModel](../AtariGo.Client/ViewModels/RegisteredPlayerLobbyViewModel.cs),
   todavía construyen clientes gRPC concretos. La composición de autenticación, registro de
   cuentas, recuperación e ingreso como invitado ya está separada; otras pantallas requieren
   su ajuste dentro del alcance que se autorice.
2. El tamaño del tablero aparece en [GameRules del cliente](../AtariGo.Client/Models/GameRules.cs)
   y en el XAML, además de la definición del motor. La decisión vigente es mantener siempre
   un tablero de 9 × 9. Queda por revisar la repetición en la presentación; no se propone
   admitir otros tamaños. Las opciones de captura de privadas ya utilizan una regla compartida.

El uso directo de `AtariGoDbContext` en servicios de `Application`, como
[ProfileService](../AtariGo.Server/Application/Profile/ProfileService.cs), es una decisión
válida para la arquitectura por capas actual. No obliga a crear un repositorio por tabla ni
se considera, por sí solo, un defecto que deba corregirse en esta propuesta.

## Estructura propuesta dentro de los mismos proyectos

```text
AtariGo.Client
  Views                 Presentación WPF
  ViewModels            Estado y comandos; reciben dependencias ya construidas
  Services              Adaptadores gRPC, navegación y sesiones

AtariGo.Contracts
  Protos                Contratos de comunicación
  Validation            Reglas de entrada compartidas existentes

AtariGo.Server
  Services              Adaptadores gRPC: autenticar y traducir mensajes
  Application           Casos de uso, modelos internos y coordinación
  Data                  EF Core y SQL Server
  Program.cs            Registro y composición de dependencias

AtariGo.GameLogic       Reglas y estado del tablero
```

Las dependencias buscadas para las áreas que se modifiquen son:

```text
Client/Views → Client/ViewModels → interfaces y Services del cliente
Client/Services gRPC → Contracts
Server/Services gRPC → Contracts y Server/Application
Server/Application → Server/Data y GameLogic, según el caso de uso
Client y Server/Application → Contracts/Validation, para reglas de entrada compartidas
Server/Program.cs → composición de todas las partes del servidor
```

`Server/Services` traduce solicitudes y resultados sin consultar directamente el contexto
de datos. Los tipos Protobuf deben quedar en el límite gRPC de las áreas que se ajusten;
`Application` expresa sus eventos y resultados con tipos propios. `Contracts/Validation`
permanece como biblioteca compartida de reglas de entrada y el servidor sigue validando
las solicitudes de manera autoritativa. El acceso directo de `Application` a `Data` se
mantiene mientras sirva al caso de uso y no se filtre hacia el adaptador gRPC.

`GameLogic` conserva las reglas del tablero. El reloj, las conexiones y el ciclo de una
partida en línea permanecen en `Server/Application/Games`; no se mueven solo porque también
sean reglas. Esta separación debe considerarse al ubicar comportamiento nuevo.

## Ajustes puntuales y orden sugerido

El primer ajuste está aplicado en reportes: `ReportsGrpcService` convierte la categoría
Protobuf a `Application/Reports/ReportSubmissionCategory`. `SubmitReportCommand` utiliza
ese tipo y `ReportService` lo valida y convierte a `DatabaseValues` al crear la entidad.
Las categorías no especificadas o desconocidas conservan el resultado `InvalidRequest`.
El contrato Protobuf y los valores persistidos se mantienen.

El ajuste de emparejamiento también está aplicado: la cola, los tickets y
`PublicMatchmakingService` utilizan `MatchmakingNotification` y sus cuatro variantes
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

Las metas de captura de partidas privadas se definen en
`Contracts/Validation/PrivateRoomCaptureGoalRules`: ofrece un catálogo de solo lectura con
1, 3 y 5, la selección inicial de 1 y la validación utilizada por el cliente y `RoomsService`.
Las pantallas de creación y lobby consumen el catálogo, y `PrivateRoomSession` valida la
selección antes de iniciar. El servidor sigue comprobando que los cambios los solicite el
anfitrión. `Client/Models/GameRules` conserva un alias a la meta inicial para el tablero;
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
3. **Pospuesto por decisión del responsable:** separar la construcción de
   `GrpcFriendshipsClient` de `FriendRemovalViewModel`. La ViewModel debe recibir
   explícitamente `IFriendshipsClient` y la colección de amigos que modifica. Evaluar la
   retirada de `FriendListNavigationContext`, entregando esa colección directamente y
   manteniendo el máximo de tres parámetros. Actualmente el componente se crea dentro de
   `RegisteredPlayerLobbyViewModel`, cuyo punto de entrada está en `MainViewModel`;
   requiere delimitar y autorizar un ajuste acotado en la composición del lobby antes de
   implementarlo. Mover el cliente concreto a otra ViewModel solo trasladaría la mezcla.
   Conservar la confirmación, la eliminación tras una respuesta válida del servidor, la
   cancelación y el descarte de respuestas tardías. Este pendiente no autoriza modificar
   ahora el lobby ni `MainViewModel`.

La sesión y la presencia ya usan `Session.Connect` mediante un stream gRPC dúplex: el cliente
envía un evento inicial y el servidor publica el estado y los cambios de presencia. No hay
heartbeat de aplicación. Los pings `keep-alive` de HTTP/2 pertenecen al transporte, no a la
lógica de presencia. Esta guía no adelanta refactorizaciones de `MainViewModel`,
`session.proto`, su mapeo, lobby ni partidas. El estado de salas, emparejamiento y sesiones
de juego que hoy reside en memoria tampoco se convierte en persistente por ordenar estas
capas; su alcance operativo debe evaluarse por separado si se requiere más de una instancia
del servidor o continuidad tras reinicios.

## Criterio de revisión

En cada ajuste, comprobar que el comportamiento y los contratos externos se preservan,
que el adaptador gRPC traduce tipos sin asumir tareas de persistencia y que el caso de uso
no depende de mensajes Protobuf nuevos. Para cambios de código, aplicar el
[estándar vigente](../CODING_STANDARD.md) y ejecutar la compilación y pruebas indicadas en
[AGENTS.md](../AGENTS.md). Una compilación o prueba local no demuestra por sí sola la
conexión entre computadoras, la presencia ni el funcionamiento del lobby.
