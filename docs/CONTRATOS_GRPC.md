# PROPUESTA DE CONTRATOS GRPC

Tecnologías para la construcción de software

20 DE OCTUBRE DE 2026

MORALES BAIZABAL EMILIANO – AMORES RIVAS GAEL SAMEI

## 1. Propósito, fuentes y alcance

Definir el inventario completo de contratos remotos requerido por el alcance funcional conocido de Atari Go: cuentas, seguridad, perfiles, salas, emparejamiento, reglas y estado de partidas, relaciones sociales, chat, clasificaciones, reportes y moderación. La propuesta es exhaustiva respecto de los 29 casos de uso y las pantallas/modelos identificados, no una afirmación de que todas las funciones ya existen.

La matriz distingue contratos existentes de nuevos, delimita las responsabilidades y establece nombres consistentes para los archivos .proto, las interfaces de aplicación del servidor y los adaptadores gRPC. No incluye código fuente.

| Alcance del documento | Resultado |
| --- | --- |
| Servicios propuestos | 25 servicios organizados por área funcional. |
| Operaciones remotas | 78 operaciones enumeradas en el resumen de contratos. |
| Trazabilidad | 29 casos de uso originales cubiertos en una matriz CU → servicios. |
| Implementación actual | 5 archivos .proto y 9 RPC declaradas en el inventario de referencia (033b4fb). |
| Regla fundamental | Un contrato no es una clase de Entity Framework ni una ViewModel; especifica un límite de comunicación. |

## 2. Resumen de contratos y operaciones

| Servicio .proto | Operaciones |
| --- | --- |
| authentication.proto | Login, VerifyLoginCode, ResendLoginCode, CancelLogin; StartGuestSession, RefreshSession y ValidateSession son propuestas históricas |
| registration.proto | RegisterAccount |
| password_recovery.proto | RequestPasswordRecovery, ResetPassword |
| credentials.proto | ChangePassword |
| profile.proto | GetAuthenticatedUserProfile, UpdateAuthenticatedUserProfile, ChangeAuthenticatedUserName, ChangeAuthenticatedUserEmail |
| preferences.proto | GetAuthenticatedUserPreferences, UpdateAuthenticatedUserPreferences |
| friends.proto | SearchUsers, SendFriendRequest, GetIncomingFriendRequests, RespondToFriendRequest, GetPublicProfileByUserId, ListFriendRequestsBySender, CancelFriendRequest |
| presence.proto | GetPresenceByUserIds, WatchPresenceByUserIds |
| friendships.proto | ListFriendshipsByUser, RemoveFriendship |
| rooms.proto | CreatePrivateRoom, GetRoomByCode, ListRoomsByVisibility, UpdateRoomConfiguration, JoinRoom, LeaveRoom, CloseRoom, WatchRoom |
| room_invitations.proto | SendRoomInvitation, ListRoomInvitationsByRecipient, RespondRoomInvitation, CancelRoomInvitation |
| matchmaking.proto | JoinMatchmakingQueue, CancelMatchmaking, WatchMatchmaking |
| game_lifecycle.proto | StartGame, GetGameSummaryByGameId, LeaveGame, SurrenderGame, WatchGameLifecycle |
| game_moves.proto | SubmitMove |
| game_state.proto | GetGameStateByGameId, WatchGameStateByGameId, GetGameEventsByGameId |
| game_history.proto | ListGamesByPlayer; reproducción de jugadas diferida a CU-028 |
| player_statistics.proto | GetPlayerStatistics, GetPublicStatisticsByUserId |
| leaderboard.proto | GetTopPlayers |
| game_chat.proto | SendGameMessage, WatchGameMessages |
| reports.proto | SubmitPlayerReport, ListReportsByReporter, GetReportStatusById |
| report_review.proto | ListReportsByReviewStatus, GetReportById, ReviewReport, CloseReport |
| sanctions.proto | ApplySanction, ListSanctionsByUser, GetSanctionById, RevokeSanction |
| user_administration.proto | ListUsersByRestrictionStatus, GetUserAdministrationByUserId, SuspendUser, RestoreUser |
| notifications.proto | ListNotificationsByRecipient, WatchNotificationsByRecipient, MarkNotificationAsRead |
| session.proto | Connect, Logout |

## 3. Convención definitiva de nombres y capas

| Nivel | Convención | Responsabilidad |
| --- | --- | --- |
| .proto | snake_case.proto; un servicio de negocio por archivo | Define mensajes, enumeraciones y métodos RPC de un área funcional. |
| Servicio Protobuf | PascalCase, sin sufijo Service en nombre del servicio | Entidad RPC lógica que agrupa las operaciones de una sola responsabilidad. |
| Interfaz de aplicación servidor | I&lt;Servicio&gt;Service | Expone casos de uso, sin referencias a ServerCallContext ni mensajes de transporte. |
| Implementación de aplicación | &lt;Servicio&gt;Service | Contiene reglas de aplicación, orquestación y acceso a dependencias. |
| Adaptador de transporte servidor | &lt;Servicio&gt;GrpcService | Traduce entre request/response RPC y servicio de aplicación. |
| Cliente abstracto WPF | I&lt;Servicio&gt;Client | API cliente que reciben los ViewModels mediante inyección de dependencias. |
| Adaptador cliente concreto | Grpc&lt;Servicio&gt;Client | Traduce comandos del cliente a RPC; gestiona plazos y errores de transporte. |
| Persistencia | AtariGoDbContext / repositorios cuando haga falta | Entidades EF Core internas: nunca exponerse como contratos externos. |

## 4. Matriz maestra: servicios, interfaces, clases y operaciones

Las cinco columnas siguientes corresponden exactamente a la matriz solicitada. Una fila por operación evita confundir entradas de métodos distintos. Cada grupo contiene un único servicio con responsabilidad única y muestra su estado de implementación.

### 4.1  Authentication

Responsabilidad: Identidad y acceso: iniciar, renovar y validar el acceso, incluido acceso invitado sin cuenta.

Cobertura: CU-03; acceso invitado como flujo, no CU independiente

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| authentication.proto | IAuthenticationService | AuthenticationGrpcService | Login | Identifier, Password |
|  |  |  | VerifyLoginCode | ChallengeToken, Code |
|  |  |  | ResendLoginCode | ChallengeToken, CultureName |
|  |  |  | CancelLogin | ChallengeToken |
|  |  |  | StartGuestSession | GuestName, RequestedScope |
|  |  |  | RefreshSession | RefreshToken |
|  |  |  | ValidateSession | SessionToken en metadata |

Implementación de CU-003: `Login` acepta además `CultureName` y valida las credenciales,
bloqueos y suspensiones. Una contraseña correcta devuelve `ChallengeRequired`, un identificador
secreto del reto y el destinatario parcialmente oculto. No crea una sesión ni devuelve su token.
`VerifyLoginCode` devuelve `LoginResponse` y es la única etapa que puede confirmar `Success`
con identidad y token. `ResendLoginCode` reutiliza esa respuesta; `CancelLogin` devuelve
`CancelLoginResponse` vacío y no expone si el reto existía.

El código tiene ocho dígitos y diez minutos de vigencia. Se protege con el componente compartido
`AuthenticationCodeProtector`, vinculándolo a usuario, propósito `TwoFactor` y hash del reto.
El servidor conserva únicamente el hash del identificador del reto en memoria; SQL guarda
el código protegido en la tabla existente `AuthenticationCodes`. Un reenvío consume el código
anterior y cambia el identificador de la emisión activa; el código de recuperación no se
acepta para completar un acceso.

`Credentials.FailedAttempts` acumula contraseña y código incorrectos. La contraseña correcta
por sí sola no reinicia el contador. El tercer fallo bloquea nuevos accesos cinco minutos e
invalida los retos pendientes de la cuenta. El contador se reinicia al completar ambas etapas
o al vencer el bloqueo. Credenciales inválidas usan un único resultado público; los detalles
de bloqueo y suspensión se muestran después de verificar la contraseña o un reto válido.
La expiración, cancelación y los errores técnicos no cuentan como fallos del jugador.

Los retos son instantáneas inmutables en un almacén temporal del proceso, acotado y con
vencimiento. Cada transición de un reto usa el mismo semáforo antes de bloquear la cuenta
en SQL. El nuevo estado en memoria se publica después de confirmar la transacción SQL.
Consumir el código y crear la sesión se guardan en una transacción; dos confirmaciones del
mismo reto no crean dos sesiones. SMTP se espera fuera de la transacción y del semáforo.
Un código permanece inutilizable hasta registrar en memoria la aceptación del envío. Si
falla, el estado del reto impide confirmarlo. El primer fallo permite un reenvío manual;
el segundo consume el código y cierra ese intento. La aceptación SMTP no demuestra entrega
al buzón. Una respuesta tardía de correo no modifica una emisión posterior.

`LoginVerification:ResendSeconds` e `IpRequestsPerHour` valen 60 y 120 por defecto.
No existe una cuota por hora de códigos MFA por cuenta. La espera entre emisiones se
comprueba con la última emisión de esa cuenta guardada en SQL, aunque corresponda a otro
reto. El límite por IP es local al proceso y se dimensionó para permitir varios clientes
en LAN. Varias instancias necesitan compartir ese límite. El reto admite
emisiones durante treinta minutos desde la validación de contraseña; cada código emitido
dentro de ese plazo conserva sus diez minutos. Cambiar o recuperar la contraseña consume
todos los códigos `TwoFactor` pendientes dentro de la escritura correspondiente. Confirmar
o reenviar exige que la emisión activa no haya sido consumida.

`LoginVerification:MaximumPendingLogins` limita los retos a 10000 por proceso por defecto;
al alcanzar el límite se rechazan nuevos retos sin penalizar al jugador. Los retos cerrados
se retiran y los vencidos se eliminan al consultarlos o admitir otros. Reiniciar el servidor
descarta los retos; los códigos de SQL por sí solos no permiten autenticar. Todas las etapas
deben llegar al mismo proceso. Varias instancias independientes no comparten los retos.

Los correos de acceso utilizan `LoginEmail*.resx`, el mismo remitente SMTP y la clave
`PasswordRecovery:HmacKey` existente. Si falta la configuración, el acceso registrado queda
no disponible: no se omite la segunda etapa. El invitado conserva su flujo. El cliente usa
resultados propios de aplicación, limpia contraseñas y códigos y cancela esperas al cerrar.
No reenvía automáticamente mutaciones. Si se pierde la confirmación de sesión, se indica
resultado no confirmado y se inicia otro acceso; una sesión creada cuya respuesta se perdió
queda sujeta al vencimiento vigente de sesiones.

Esta versión no modifica el esquema ni requiere ejecutar scripts SQL para habilitar el MFA.
Coordinar servidor y cliente: un cliente
anterior no puede completar las nuevas etapas y el cliente actual rechaza el éxito directo
de un servidor antiguo. Se mantienen los números Protobuf existentes y se añaden campos
y valores nuevos.

### 4.2  Registration

Responsabilidad: Alta de nueva cuenta.

Cobertura: CU-01

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| registration.proto | IRegistrationService | RegistrationGrpcService | RegisterAccount | RegisterAccountRequest request<br>Contiene: UserName, Email,<br>Password, PasswordConfirmation,<br>ConfirmationText |

### 4.3  PasswordRecovery

Responsabilidad: Recuperación de acceso por código de un solo uso, diferenciada del cambio autenticado.

Cobertura: CU-04

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| password_recovery.proto | IPasswordRecoveryService | PasswordRecoveryGrpcService | RequestPasswordRecovery | Identifier, CultureName (opcional) |
|  |  |  | ResetPassword | Identifier, Code, NewPassword, Confirmation |

La validación del código y el cambio de contraseña se confirman en una sola operación atómica.
El código no se devuelve al cliente: se entrega únicamente al correo registrado. La solicitud
responde de forma genérica, incluso para cuentas inexistentes o envíos limitados por cuenta.

El cliente comunica su cultura actual al solicitar el código. El correo utiliza las plantillas
localizadas `Properties/RecoveryEmail*.resx` del cliente, embebidas también en el servidor sin
una dependencia de WPF. Se admiten español, alemán e inglés; otras culturas usan inglés.

`AuthenticationEmailContent.Recovery` prepara destinatario, asunto y cuerpo en un
`EmailMessage` antes del
envío. El contrato interno `IEmailSender.SendAsync` recibe ese mensaje preparado; el transporte
SMTP comparte configuración y TLS, sin seleccionar plantillas ni aplicar reglas de recuperación.
El cuerpo con el código se descarta al terminar el intento de envío, incluso si falla.

`RecoveryCodeProtector` conserva la política de recuperación y utiliza el componente compartido
`Security/AuthenticationCodeProtector` para generar y proteger los códigos. El alcance incluye
usuario, propósito y, cuando se requiera, un vínculo con una operación concreta. Recuperación
mantiene el formato HMAC previo y la clave `PasswordRecovery:HmacKey`, por lo que este refactor
no invalida códigos emitidos ni requiere cambiar secretos o el esquema de la base de datos.

El código tiene ocho dígitos aleatorios, caduca a los diez minutos y admite cinco intentos
incorrectos. Reenviar invalida el anterior; hay al menos sesenta segundos entre envíos.
El guardado confirmado consume el código, actualiza el hash y la fecha UTC y revoca las
sesiones anteriores en una transacción. Después del commit se cierran sus conexiones de
presencia y partidas. El restablecimiento no asigna por sí mismo un resultado a una partida.
Los fallos de correo se indican sin afirmar entrega; una escritura con rollback confirmado
permite reintentar. Un resultado de transporte perdido permanece sin confirmar.

Para desarrollo con Gmail, ejecutar `scripts/Configure-RecoveryEmail.ps1 -SenderAddress <correo>`
desde PowerShell 7 e introducir la contraseña de aplicación en su entrada oculta. El script
conserva los otros secretos del servidor y guarda `Smtp:Host`, `Smtp:Port`, `Smtp:Sender`,
`Smtp:UserName`, `Smtp:Password` y `PasswordRecovery:HmacKey` en User Secrets, fuera del
repositorio y con acceso de archivo restringido al usuario actual y SYSTEM. No cifra el
archivo: es configuración de desarrollo, no un almacén de producción. Repetir el script
permite cambiar de remitente; después hay que reiniciar el servidor. Gmail requiere una
contraseña de aplicación asociada a una cuenta con verificación en dos pasos:
[ayuda oficial de Google](https://support.google.com/accounts/answer/185833?hl=es).

En despliegue, utilizar el almacén de secretos del entorno o variables como `Smtp__Password`
y `PasswordRecovery__HmacKey`. Mantener estable la clave HMAC, con al menos 32 bytes, fuera
de la base de datos. Si falta SMTP o esa clave, la recuperación queda no disponible.
Los límites configurables `PasswordRecovery:AccountRequestsPerHour`,
`PasswordRecovery:IpRequestsPerHour` y `PasswordRecovery:ResendSeconds` valen 5, 20 y 60
por defecto. El límite por IP incluye solicitudes de envío y de restablecimiento; es local
a la instancia. El límite por cuenta se conserva en la base de datos. Un despliegue con
varias instancias necesita compartir el límite por IP y propagar las revocaciones de
conexiones entre ellas, además de compartir la clave HMAC.

### 4.4  Credentials

Responsabilidad: Cambio autenticado de contraseña y seguridad de credenciales.

Cobertura: CU-05

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| credentials.proto | ICredentialsService | CredentialsGrpcService | ChangePassword | CurrentPassword, NewPassword,<br>Confirmation |

Implementado para CU-005: la identidad se obtiene de una sesión registrada validada en
metadata, sin identificador de usuario en la solicitud. La contraseña nueva sigue la política
de registro: entre 8 y 255 caracteres, al menos una mayúscula y confirmación idéntica.
El servidor verifica la contraseña actual con el hasher vigente y actualiza hash y fecha UTC
en una escritura condicionada al hash original, comparado con colación binaria. Una credencial
modificada simultáneamente no se sobrescribe. La sesión actual permanece activa.
Solo `Changed` confirma el guardado. Las validaciones devuelven estados específicos; un fallo
de transporte o un plazo agotado se presentan como cambio no confirmado y no provocan reenvíos
automáticos. Las contraseñas no se incluyen en respuestas ni logs. El diálogo se abre desde
el perfil dentro de la ventana principal y limpia los valores capturados al finalizar.

### 4.5  Profile

Responsabilidad: Consultar y modificar el perfil del propietario; la identidad de cuenta no se altera sin validación.

Cobertura: CU-06

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| profile.proto | IProfileService | ProfileGrpcService | GetAuthenticatedUserProfile | Sin parámetros de negocio. |
|  |  |  | UpdateAuthenticatedUserProfile | ProfileChanges { AvatarId, Description}, ExpectedVersion |
|  |  |  | ChangeAuthenticatedUserName | NewUserName, ExpectedVersion |
|  |  |  | ChangeAuthenticatedUserEmail | NewEmail, ConfirmationProof |

### 4.6  Preferences

Responsabilidad: Preferencias persistentes por usuario; la localización WPF sigue usando archivos RESX.

Cobertura: CU-29 (persistencia opcional)

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| preferences.proto | IPreferencesService | PreferencesGrpcService | GetAuthenticatedUserPreferences | usuario en metadatos |
|  |  |  | UpdateAuthenticatedUserPreferences | LanguageCode, NotificationEnabled |

### 4.7  FriendDirectory

Responsabilidad: Buscar jugadores, consultar perfiles públicos y gestionar solicitudes de amistad.

Cobertura: CU-07, CU-13

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| friends.proto | IFriendService | FriendDirectoryGrpcService | SearchUsers | Query |
|  |  |  | SendFriendRequest | RecipientUserId |
|  |  |  | GetIncomingFriendRequests | Solicitud vacía |
|  |  |  | RespondToFriendRequest | RequestId, Accept |
|  |  |  | GetPublicProfileByUserId (propuesta) | UserId |
|  |  |  | ListFriendRequestsBySender | Filter, PageRequest { PageSize, PageToken } |
|  |  |  | CancelFriendRequest | RequestId |

La consulta de solicitudes enviadas está implementada para solicitudes pendientes del
usuario autenticado. Acepta `Filter = Pending` (también el valor omitido), usa páginas de
20 elementos por defecto y un máximo de 100, y devuelve `NextPageToken`. El cursor sigue
el identificador de solicitud en orden ascendente. No representa un historial de respuestas.
`CancelFriendRequest` elimina solo una solicitud pendiente cuyo remitente sea el usuario
autenticado. Repetir la cancelación devuelve `NoLongerPending`; una solicitud ajena recibe
el mismo resultado sin exponer su existencia. Si aceptar y cancelar compiten, solo una
transición puede completarse.

### 4.8  Presence

Responsabilidad: Mostrar disponibilidad de amigos y jugadores, sin gestionar solicitudes de amistad.

Cobertura: CU-14; apoyo a CU-12

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| presence.proto | IPresenceService | PresenceGrpcService | GetPresenceByUserIds | UserIds[] |
|  |  |  | WatchPresenceByUserIds | UserIds[] |

### 4.9  Friendships

Responsabilidad: Administración de relaciones de amistad ya aceptadas.

Cobertura: CU-14, CU-15

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| friendships.proto | IFriendshipsService | FriendshipsGrpcService | ListFriendshipsByUser (propuesta) | PageRequest { PageSize, PageToken} |
|  |  |  | RemoveFriendship | FriendUserId |

`RemoveFriendship` está implementada. La identidad se obtiene del token de sesión y se
elimina únicamente la relación con `FriendUserId`. Devuelve `Removed` o `AlreadyAbsent`;
ambos resultados permiten reconciliar la lista local sin duplicar cambios. Después de
confirmar SQL se retira la relación de las conexiones activas y se envía `FriendshipRemoved`
a ambos jugadores mediante `Session.Connect`. Este evento solo contiene el identificador
del antiguo amigo. La lista visible reutiliza la colección compartida de la sesión;
`ListFriendshipsByUser` sigue pendiente como consulta independiente paginada.

Las mutaciones sociales y la carga inicial de amigos se coordinan dentro del proceso del
servidor. Esta entrega asume un único proceso servidor; no implementa coordinación entre
réplicas ni entrega persistente de eventos. Al reconectar, la lista se reconstruye desde SQL.

### 4.10  Rooms

Responsabilidad: Existencia, visibilidad, configuración y membresía de salas antes de jugar.

Cobertura: CU-08, CU-09, CU-10, CU-11; abandonar sala

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| rooms.proto | IRoomsService | RoomsGrpcService | CreatePrivateRoom | GameConfiguration { CaptureGoal,<br>GameTimeSeconds,<br>TurnTimeSeconds } |
|  |  |  | GetRoomByCode | InvitationCode |
|  |  |  | ListRoomsByVisibility | ListRoomsByVisibilityQuery query<br>Contiene: Visibility, Availability,<br>PageRequest { PageSize, PageToken} |
|  |  |  | UpdateRoomConfiguration | UpdateRoomConfigurationCommand command<br>Contiene: RoomId, GameConfiguration<br>{ CaptureGoal, GameTimeSeconds,<br>TurnTimeSeconds }, ExpectedVersion |
|  |  |  | JoinRoom | RoomId, InvitationCode |
|  |  |  | LeaveRoom | RoomId |
|  |  |  | CloseRoom | RoomId, ExpectedVersion |
|  |  |  | WatchRoom | RoomId, FromVersion |

La primera entrega implementa `CreatePrivateRoom`, `JoinRoom`, `LeaveRoom` y
`WatchRoom` para jugadores registrados. Una cuenta puede alojar una sala privada
a la vez. Repetir la creación con la misma configuración devuelve la misma sala.
Para incorporar a un participante nuevo se requiere el código. El identificador
por sí solo permite recuperar la sala a un miembro existente.

`WatchRoom` entrega snapshots completos y versionados a los miembros. Si la versión
indicada coincide con la actual, espera un cambio. Si difiere o se omite, entrega
el estado actual. Los rechazos se comunican mediante códigos de estado gRPC.
En esta entrega la sala en espera reside en memoria y vence una hora después de
crearse. Al iniciar, `WatchRoom` entrega el estado `Started` con el `GameId` persistido y
finaliza. Mientras la sala está en espera, su `RoomId` identifica el lobby en el
proceso del servidor. SQL asigna su propia clave al registro histórico de sala,
que se guarda junto con la partida.

En el lobby privado, la selección de capturas permanece como borrador del anfitrión.
Al pulsar **Iniciar partida**, el cliente confirma los cambios mediante
`UpdateRoomConfiguration` y utiliza la versión confirmada en `StartGame`.
Si no hay cambios, llama directamente a `StartGame`. Un conflicto o una respuesta
no confirmada detiene el intento; no se repite automáticamente una mutación.
`WatchRoom` mantiene la sala actualizada y recupera un snapshot completo al reconectar.
La interfaz no requiere botones separados para guardar, descartar o actualizar.

### 4.11  RoomInvitations

Responsabilidad: Invitaciones a salas (amistad, enlace o correo) y respuesta del invitado.

Cobertura: CU-12

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| room_invitations.proto | IRoomInvitationsService | RoomInvitationsGrpcService | SendRoomInvitation | RoomId, Recipient, InvitationType |
|  |  |  | ListRoomInvitationsByRecipient | Filter, PageRequest { PageSize, PageToken } |
|  |  |  | RespondRoomInvitation | InvitationId, Decision |
|  |  |  | CancelRoomInvitation | InvitationId |

### 4.12  Matchmaking

Responsabilidad: Emparejamiento público, sin crear reglas de tablero ni gestionar salas privadas.

Cobertura: CU-16

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| matchmaking.proto | IMatchmakingService | MatchmakingGrpcService | JoinMatchmakingQueue | MatchmakingCriteria { CaptureGoal,<br>PreferredConfiguration |
|  |  |  | CancelMatchmaking | TicketId |
|  |  |  | WatchMatchmaking | TicketId |

### 4.13  GameLifecycle

Responsabilidad: Inicio, abandono, rendición y cierre administrativo/automático de una partida.

Cobertura: CU-16, CU-18, CU-19; iniciar desde sala

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| game_lifecycle.proto | IGameLifecycleService | GameLifecycleGrpcService | StartGame | RoomId, ExpectedRoomVersion |
|  |  |  | GetGameSummaryByGameId | GameId |
|  |  |  | LeaveGame | GameId, Reason |
|  |  |  | SurrenderGame | GameId, ExpectedStateVersion |
|  |  |  | WatchGameLifecycle | GameId, FromVersion |

La primera operación implementada es `StartGame`. El anfitrión solicita iniciar
con la versión de la sala que está viendo. El servidor comprueba que haya dos
participantes y reserva el inicio antes de guardar en SQL. El anfitrión recibe
`GameId`, participantes, configuración y estado. Ambos clientes navegan al
tablero a partir del `GameId` que publica `WatchRoom`. La asignación inicial es
negro para el anfitrión y blanco para el oponente.

### 4.14  GameMoves

Responsabilidad: Aceptación o rechazo autoritativo de jugadas según las reglas de Atari Go.

Cobertura: Jugada como acción dentro de CU-17 / participación en partida

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| game_moves.proto | IGameMovesService | GameMovesGrpcService | SubmitMove | SubmitMoveRequest request<br>Contiene: GameId, Row, Column,<br>ExpectedVersion, ActionId |

### 4.15  GameState

Responsabilidad: Lectura y difusión del tablero confirmado, turnos, grupos capturados y resultado.

Cobertura: CU-17, CU-19

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| game_state.proto | IGameStateService | GameStateGrpcService | GetGameStateByGameId | GameId |
|  |  |  | WatchGameStateByGameId | GameId, FromVersion |
|  |  |  | GetGameEventsByGameId | GameId, FromVersion |

### 4.16  GameHistory

Responsabilidad: Consulta de hasta veinte participaciones propias persistidas, con rival,
resultado y colores de ambos jugadores. No consulta movimientos ni modifica partidas.

Cobertura vigente: CU-023 de `CU-TerceraVersion.md`.

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| game_history.proto | IGameHistoryService | GameHistoryGrpcService | ListGamesByPlayer | Sin parámetros de negocio; token de sesión registrada en metadata. |

El servidor obtiene el usuario desde la sesión validada y limita su consulta a veinte
participaciones. Ordena por `StartedAt` descendente, o `JoinedAt` propio cuando falta esa
fecha, y desempata por `GameId` descendente. Incluye las modalidades y estados persistidos,
sin convertir resultados pendientes en derrotas. Un rival invitado se identifica mediante
su nombre temporal guardado; los invitados no pueden consultar un historial personal.
Una respuesta vacía representa una consulta exitosa sin partidas; un fallo no devuelve
resúmenes parciales. Las fechas viajan como instantes UTC y el cliente las presenta en su
hora local. CU-028 es una funcionalidad futura y no se expone en este contrato.

### 4.17  PlayerStatistics

Responsabilidad: Agregación de resultados por jugador para estadísticas y perfil.

Cobertura: CU-21

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| player_statistics.proto | IPlayerStatisticsService | PlayerStatisticsGrpcService | GetPlayerStatistics | TimeRange (opcional) |
|  |  |  | GetPublicStatisticsByUserId | UserId, TimeRange (opcional) |

### 4.18  Leaderboard

Responsabilidad: Clasificación ordenada, separada de estadísticas individuales.

Cobertura: CU-22

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| leaderboard.proto | ILeaderboardService | LeaderboardGrpcService | GetTopPlayers | Limit |

### 4.19  GameChat

Responsabilidad: Mensajes de chat asociados a una partida, sin alterar turnos ni movimientos.

Cobertura: Chat incluido en tablero (no CU independiente)

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| game_chat.proto | IGameChatService | GameChatGrpcService | SendGameMessage | GameMessage {<br>GameId, Text, ActionId} |
|  |  |  | WatchGameMessages | GameId, AfterMessageId |

### 4.20  Reports

Responsabilidad: Presentación y consulta del estado de reportes por jugadores.

Cobertura: CU-23

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| reports.proto | IReportsService | ReportsGrpcService | SubmitPlayerReport | SubmitPlayerReportRequest request<br>Contiene: ReportedUserId, GameId<br>(opcional), Reason, Description |
|  |  |  | ListReportsByReporter | PageRequest { PageSize, PageToken} |
|  |  |  | GetReportStatusById | ReportId |

### 4.21  ReportReview

Responsabilidad: Revisión administrativa de reportes sin aplicar directamente sanciones.

Cobertura: CU-24

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| report_review.proto | IReportReviewService | ReportReviewGrpcService | ListReportsByReviewStatus | StateFilter, PageRequest { PageSize, PageToken } |
|  |  |  | GetReportById | ReportId |
|  |  |  | ReviewReport | ReviewReportRequest request<br>Contiene: ReportId, Resolution,<br>ReviewerNotes, ExpectedVersion |
|  |  |  | CloseReport | ReportId, ClosureReason |

### 4.22  Sanctions

Responsabilidad: Registro y levantamiento de sanciones justificadas, vinculables a reportes.

Cobertura: CU-25, CU-27

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| sanctions.proto | ISanctionsService | SanctionsGrpcService | ApplySanction | ApplySanctionRequest request<br>Contiene: UserId, ReportId (opcional),<br>Type, Reason, EndsAt (opcional) |
|  |  |  | ListSanctionsByUser | ListSanctionsByUserQuery query<br>Contiene: UserId (opcional),<br>StateFilter, PageRequest { PageSize,<br>PageToken |
|  |  |  | GetSanctionById | SanctionId |
|  |  |  | RevokeSanction | SanctionId, Justification |

### 4.23  UserAdministration

Responsabilidad: Consulta y modificación de estado administrativo de cuentas, separado del historial de sanciones.

Cobertura: CU-26, CU-28

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| user_administration.proto | IUserAdministrationService | UserAdministrationGrpcService | ListUsersByRestrictionStatus | RestrictionFilter, PageRequest {<br>PageSize, PageToken } |
|  |  |  | GetUserAdministrationByUserId | UserId |
|  |  |  | SuspendUser | UserId, Reason, Until (opcional) |
|  |  |  | RestoreUser | UserId, Justification |

### 4.24  Notifications

Responsabilidad: Avisos en tiempo real para invitaciones, solicitudes, emparejamiento y sanciones.

Cobertura: Apoya CU-12, CU-13, CU-16, CU-25

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| notifications.proto | INotificationsService | NotificationsGrpcService | ListNotificationsByRecipien | UnreadOnly, PageRequest { PageSize,<br>PageToken } |
|  |  |  | WatchNotificationsByRecipient | AfterNotificationId |
|  |  |  | MarkNotificationAsRead | NotificationId |

### 4.25 Session

Responsabilidad: Mantener la conexión autenticada del jugador y comunicar cambios de presencia en tiempo real.

Cobertura: Sesión del jugador; presencia de amigos en el lobby; cierre de sesión.

| Servicio .proto | Interfaz de aplicación | Clase gRPC | Operaciones | Parámetros definidos |
| --- | --- | --- | --- | --- |
| session.proto | ISessionService | SessionGrpcService | Connect<br>Logout | Connect: SessionClientEvent<br>(stream; ClientConnected);<br>SessionServerEvent (stream;<br>FriendPresenceSnapshot y<br>FriendPresenceChanged); token<br>de sesión en metadata.<br>Logout: LogoutRequest vacío;<br>token en metadata. |

## 5. Matriz de funcionalidades y contratos

Se identifican las funcionalidades, sus servicios principales y los servicios de apoyo, sin fusionar responsabilidades distintas.

| Funcionalidad | Servicios responsables |
| --- | --- |
| Registrar cuenta | registration.proto |
| Iniciar sesión | authentication.proto |
| Recuperar contraseña | password_recovery.proto |
| Cambiar contraseña | credentials.proto |
| Personalizar perfil | profile.proto; preferences.proto |
| Buscar jugadores | friends.proto |
| Consultar salas | rooms.proto |
| Crear sala privada | rooms.proto |
| Configurar partida privada | rooms.proto |
| Unirse a sala privada | rooms.proto |
| Invitar amigo a partida privada | room_invitations.proto; friendships.proto; notifications.proto |
| Gestionar solicitudes de amistad | friends.proto; notifications.proto |
| Consultar lista de amigos | friendships.proto; presence.proto |
| Eliminar amigo | friendships.proto |
| Participar en partida pública | matchmaking.proto; game_lifecycle.proto |
| Consultar estado de partida | game_state.proto; game_moves.proto |
| Abandonar partida | game_lifecycle.proto |
| Consultar resultado de partida | game_lifecycle.proto; game_state.proto |
| Consultar historial de partidas | game_history.proto |
| Consultar estadísticas | player_statistics.proto |
| Consultar marcadores | leaderboard.proto |
| Reportar jugador | reports.proto |
| Consultar reportes | report_review.proto |
| Aplicar sanción | sanctions.proto |
| Suspender jugador | user_administration.proto; sanctions.proto |
| Consultar jugadores sancionados | sanctions.proto |
| Gestionar jugadores suspendidos o bloqueados | user_administration.proto |
| Gestionar idioma y opciones de juego | preferences.proto |
| Mantener sesión y presencia de amigos | session.proto |

## 6. Contratos internos que NO requieren archivo .proto

Los siguientes límites son importantes para una arquitectura completa, pero no deben convertirse en RPC por defecto. Exponerlos en la red aumentaría acoplamiento y superficie de ataque.

| Interfaz interna propuesta o existente | Responsabilidad | Límite / razón para NO tener .proto |
| --- | --- | --- |
| IGameRulesEngine (propuesta) | Legalidad del turno, grupos, libertades, suicidio según reglas, capturas, victoria y configuración. | Lógica pura de dominio; usada por GameMoves y GameLifecycle. |
| IAuthenticationService (existe) | Inicio de sesión y validación de credenciales en Application. | Se publica únicamente mediante el adaptador AuthenticationGrpcService. |
| ISessionTokenProvider (existe) | Emitir token aleatorio y su hash para almacenamiento. | Servicio de seguridad dentro del servidor. |
| IEmailDeliveryService (propuesta) | Enviar confirmaciones, recuperación e invitaciones por correo. | Adaptador a proveedor externo; nunca se invoca directamente desde WPF. |
| INotificationPublisher (propuesta) | Publicar eventos de dominio a Notifications. | Infraestructura interna; la lectura de avisos sí se expone por gRPC. |
| AtariGoDbContext (existe) | Persistencia EF Core de entidades relacionales. | Dependencia interna del servidor; sin generación de contratos de BD. |
| INavigationService (existe) | Cambiar CurrentViewModel, abrir diálogos y ventanas. | Navegación local de escritorio; no usa la red. |
| ICommand, RelayCommand, AsyncRelayCommand (existen) | Acciones enlazadas a controles WPF. | Parte de MVVM; no forman parte de un .proto. |


## Jugabilidad implementada mediante GameSession

El contrato efectivo de la partida está en `AtariGo.Contracts/Protos/game_session.proto`.
Las tablas anteriores de GameMoves, GameState y GameChat describen la separación conceptual
prevista; no se han creado esos tres servicios de transporte. Sus responsabilidades se
implementan mediante `GameSession.Connect` y servicios internos separados.

- El primer mensaje es `JoinGame`, autenticado con token de sesión o credencial de invitado.
  El servidor comprueba que la identidad pertenece a uno de los dos participantes persistidos.
- Después admite `SubmitGameMove`, `SurrenderGame` y `SendChatMessage`.
- Cada movimiento incluye coordenadas de base cero, `expected_version` y `action_id`
  (GUID en formato `N`). La identidad y el color se obtienen de la conexión autenticada.
- El servidor publica snapshots completos de las 81 intersecciones, versión, turno,
  capturas, última jugada, relojes, estado, ganador y motivo de finalización.
- `GameActionResponse` confirma o rechaza la acción por su identificador. Un rechazo normal
  no cierra el stream ni cambia por sí mismo la versión del tablero. Si entretanto vence
  el turno, esa transición sí se persiste e incrementa la versión. Reenviar la misma acción recupera
  su respuesta persistida; reutilizar el identificador con otros datos devuelve `ActionConflict`.
- El cliente confirma las piedras al recibir el estado oficial y conserva una acción pendiente
  durante la reconexión. El transporte serializa las escrituras de chat y jugadas.
- La conexión más reciente reemplaza la anterior del mismo participante. El stream anterior
  termina con `AlreadyExists` y su cliente deja de reconectar automáticamente.

### Salida y recuperación del tablero

El cierre definitivo de una conexión es independiente del resultado de la partida.
Ante `Unauthenticated`, `PermissionDenied`, `InvalidArgument` o `AlreadyExists`, el cliente
deja de reconectar, muestra el motivo y permite volver al menú sin enviar una rendición.
`AlreadyExists` informa que existe una conexión más reciente y no afecta a esa conexión.
Salir de la pantalla en estos casos no confirma derrota, victoria ni aceptación de una acción
pendiente: el estado oficial permanece en el servidor.

Los fallos temporales mantienen la reconexión y el identificador de la acción pendiente.
Durante la recuperación o mientras se confirma una acción, la salida que requiere rendición
queda deshabilitada. Con conexión disponible, «Volver al menú» pide confirmar la rendición
y navega después de recibir su respuesta aceptada. «Rendirse» conserva la pantalla del resultado.
Una partida terminada o cancelada permite volver directamente al menú.
Al salir se libera el tablero y se cancelan su lectura, reintentos y temporizador.

El servidor cancela la tarea emparejada al terminar una de las direcciones del dúplex.
Observa sus cancelaciones esperadas y conserva el fallo original si también falla la limpieza.
Un fallo de transporte real se comunica como `Unavailable` para permitir la recuperación;
no se convierte por sí mismo en un resultado de partida.

### Reglas y relojes

Tablero 9 × 9; negro comienza; adyacencia ortogonal; captura de grupos sin libertades;
prohibición de suicidio y repetición de cualquier posición anterior del tablero
(superko posicional). Se retiran las capturas antes de comprobar suicidio.
Se gana al alcanzar o superar el objetivo configurado de piedras capturadas.
No se implementa pase voluntario ni derrota por quedarse sin movimientos legales.
La rendición asigna victoria al contrario y resultado `Surrendered` al jugador que se rinde.

Cada jugador dispone de su propio reloj, reiniciado al intervalo completo de
`TurnTimeSeconds` cada vez que comienza su turno. Solo corre el reloj activo; no se acumula
el sobrante. El vencimiento cede el turno sin colocar piedras ni provocar derrota.
No existe un límite global de partida; `game_time_seconds` queda como compatibilidad histórica.
Los pases automáticos incrementan el número de turno y no añaden posiciones al historial de superko.
Dos vencimientos consecutivos no terminan la partida.

Los relojes comienzan cuando ambos participantes conectan. Si no lo hacen dentro de
120 segundos desde la creación, se cancela la partida sin ganador. Después del inicio,
los relojes siguen corriendo durante desconexiones y caídas del servidor; al recuperarse
se calculan los turnos vencidos a partir del plazo persistido. El servidor controla los
vencimientos; los relojes WPF son únicamente su representación visual.

Para una acción nueva, el servidor consulta primero el estado y su posible recibo previo.
Después toma una sola hora UTC de decisión y comprueba vencimientos y reglas sin esperas
asíncronas entre ambos pasos. Si el turno venció durante las consultas, rechaza la jugada
como `StaleVersion` y guarda el avance del reloj junto con ese rechazo en una sola operación.
Esto también aplica si vencieron varios turnos y vuelve a tocarle al mismo color.
Una jugada válida fija el siguiente vencimiento desde la hora de decisión. Un reintento
recupera el recibo original y actualiza los vencimientos pendientes sin aplicar otra vez la jugada.

El cliente usa `server_time_unix_milliseconds` y `turn_ends_at_unix_milliseconds`,
ya presentes en el snapshot. Estima inicialmente el tránsito como la mitad del tiempo
desde el inicio de la conexión hasta recibir el primer snapshot. A partir de esa referencia,
descuenta tiempo con un reloj monotónico, independiente de la hora local de Windows.
Un snapshot atrasado no retrocede la estimación de hora del servidor ni reinicia el contador.
Cada reconexión recalibra la referencia; el reloj inactivo conserva su intervalo completo.
La estimación inicial incluye procesamiento y posibles asimetrías de red, por lo que el
contador visual no garantiza precisión exacta de red ni decide cambios de turno.

### Persistencia y límites

`AtariGo.GameLogic` contiene el motor sin dependencias de transporte, WPF ni SQL.
El coordinador del servidor serializa operaciones por partida mediante semáforos de tamaño
acotado y usa un contexto EF independiente por operación. SQL guarda el tablero, la versión
y el vencimiento en `Games`, los movimientos en `Moves` y las solicitudes/respuestas en
`GameEvents`, antes de que se publique la transición. Los relojes tienen supervisión
independiente de las conexiones. El caché de sesiones sin conexiones expira tras una hora;
el estado oficial permanece en SQL y se recupera al conectar. `Games.State` determina el
estado de la partida y se usa junto a `TurnDeadlineUtc` para buscar vencimientos. El índice
único de `GameEvents` por partida, participante y `ActionId` reconoce los reintentos sin
crear otro evento. Los rechazos se registran como `ActionRejected`; solo una transición
del estado oficial cambia su versión, incluido un vencimiento detectado al rechazar una jugada.
No se requieren tablas adicionales para la jugabilidad.

Los scripts de creación y actualización, instrucciones y verificaciones están en
`scripts/database/`. La persistencia no guarda credenciales de invitado: el registro existente
de identidades de invitados sigue siendo de memoria. Una interrupción del stream permite
reconectar al invitado; reiniciar el proceso servidor invalida esas credenciales. Las partidas
y recibos quedan persistidos, pero recuperar el acceso del invitado tras ese reinicio requiere
una futura identidad duradera. Los tokens registrados conservan su validación existente en SQL.
La interfaz de retorno no incluye una lista de partidas en curso ni restauración tras cerrar
el proceso cliente; la reconexión automática pertenece al tablero actualmente abierto.
