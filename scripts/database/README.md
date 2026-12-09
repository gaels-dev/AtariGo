# Base de datos para la jugabilidad

## Límites de texto

Las descripciones de `Profiles`, `Reports` y `GameEvents` tienen un máximo de 200 unidades
UTF-16. `DescriptionRules` comparte esa política entre validación y mapeo. Los saltos de
línea también cuentan y un emoji puede ocupar dos unidades. El servidor valida la longitud
recibida antes de recortar espacios para guardar una descripción opcional.

Las contraseñas de entrada admiten entre 8 y 64 caracteres, con la política de composición
existente. Registro, acceso, cambio y recuperación reutilizan `PasswordPolicy`; el hash
se mantiene en `Credentials.PasswordHash VARCHAR(255)` y no se recorta ni se recalcula
por esta actualización.

`GamePlayers.GuestName` admite 21 unidades, incluyendo `Guest-` y hasta 15 de nombre.
`Rooms.InvitationCode` conserva capacidad de 10 caracteres para los registros históricos.
Las salas nuevas generan códigos de 6 caracteres con `A`–`Z` y `0`–`9`, mediante un generador
criptográfico y con comprobación de colisiones. La entrada de salas acepta solo ese formato;
los códigos históricos no se reactivan ni se modifican. No se requiere una actualización SQL.
`Sessions.SessionTokenHash` y `AuthenticationCodes.CodeHash` usan `CHAR(64)`, conforme a
la representación hexadecimal SHA-256 y HMAC-SHA-256 actual. Los demás tamaños se conservan.

La verificación de acceso y recuperación por correo genera y valida códigos de 6 dígitos
ASCII, incluidos ceros iniciales. El hash sigue ocupando 64 caracteres y se conservan los
plazos y límites de intentos. Los códigos anteriores de 8 dígitos no se aceptan; se debe
solicitar un correo nuevo después de actualizar cliente y servidor.

Una BD instalada puede conservar capacidades de texto mayores que las del modelo actual.
No es necesario reducirlas: cliente y servidor mantienen sus validaciones de entrada.
`Remove-LegacyGameplayColumns.sql` conserva esos tamaños. Para obtener la estructura exacta
del archivo de instalación, `Align-InstalledDatabase.sql` sí aplica los tamaños de referencia.

El diálogo de reportes muestra el contador y rechaza los detalles demasiado largos antes
del envío. El servidor devuelve `DescriptionTooLong` si recibe más de 200, incluso desde
un cliente anterior. Los resultados se registran como información con partida, resultado,
longitud recibida y máximo, sin incluir el texto del reporte ni credenciales o identidad.
Los fallos técnicos de persistencia conservan el nivel de error. Cliente y servidor deben
actualizarse juntos para presentar el nuevo resultado específico.
Los errores de reportes registran el tipo de excepción y el código de BD disponible, sin
volcar mensajes internos que puedan incluir el texto rechazado por SQL Server.

## Verificación del inicio de sesión por correo

El MFA no agrega tablas ni columnas y no requiere ejecutar una actualización SQL.
Reutiliza `AuthenticationCodes` con el tipo `TwoFactor`, `Credentials.FailedAttempts`,
`Credentials.LockedUntil`, `Sessions` y la consulta de sanciones. La recuperación conserva
el tipo `PasswordReset`. `Create-AtariGo.sql` mantiene el esquema anterior al MFA.

Los intentos pendientes se conservan temporalmente en memoria de un único proceso del
servidor, con un límite de 10000 (`LoginVerification:MaximumPendingLogins`) y vencimiento.
El código protegido y su consumo se guardan en SQL. Reiniciar el servidor cancela los
intentos pendientes; el jugador debe volver a proporcionar sus credenciales. Este diseño
requiere que todas las etapas de un intento lleguen al mismo proceso del servidor.

Cambiar o recuperar la contraseña consume los códigos `TwoFactor` pendientes dentro de la
transacción de actualización. Esto impide completar o reenviar un acceso iniciado con la
contraseña anterior, incluso si su estado temporal todavía está en memoria.
También revoca todas las sesiones activas del usuario, incluida la que cambió la contraseña,
y desconecta sus streams de presencia y partidas después de confirmar la transacción.
Cerrar sesión y revocar una identidad invitada también retiran sus conexiones de partida.
La revocación espera el bloqueo de operaciones de cada partida antes de terminar; las
conexiones retiradas no pueden enviar nuevas jugadas, confirmaciones ni mensajes de chat.
Los streams revocados devuelven un rechazo general `Unauthenticated`, sin publicar la causa
interna ni un código específico de revocación. El cliente muestra un mensaje general de
acceso y detiene la reconexión automática. Estas reglas no vinculan tokens a un dispositivo.
La lectura de credenciales rechaza cabeceras duplicadas, identidades registradas e invitadas
mezcladas, esquemas incorrectos y valores vacíos, excesivos o con caracteres no permitidos.
El log identifica la operación, la causa del rechazo y la IP disponible de la conexión;
no imprime credenciales ni cabeceras completas. Las cabeceras de IP enviadas por el cliente
no sustituyen la dirección de la conexión para limitar solicitudes de acceso y recuperación.

La validación de sesiones registra en el servidor si la credencial es desconocida, la sesión
está revocada, está marcada como `Expired`, venció sin presencia activa o la cuenta no está
activa. Los estados de sesión no reconocidos también se rechazan. La consulta conserva el
registro encontrado para diagnosticar el motivo sin otra consulta ni renovar una sesión
rechazada. Se mantiene la vigencia por presencia activa para sesiones en estado `Active`.
El log incluye la operación, los identificadores disponibles y el vencimiento en UTC;
no incluye tokens ni hashes. Los fallos de BD conservan su manejo técnico independiente.
Para invitados, se registra una expiración al encontrarla y una revocación cuando se realiza.
Tras eliminar la identidad, una consulta posterior queda registrada como desconocida;
no se conserva un historial adicional de credenciales. El mensaje público sigue siendo general.

La verificación reutiliza el SMTP y `PasswordRecovery:HmacKey` configurados con
`scripts/Configure-RecoveryEmail.ps1`. El cliente y el servidor deben actualizarse juntos.
La ausencia de correo o de una clave válida impide el acceso registrado, sin omitir el código.

Para probar: iniciar el servidor y el cliente actualizados, introducir las credenciales y
confirmar el código recibido. El lobby solo se abre después de confirmar el código. Un
reenvío sustituye el código anterior y respeta la espera indicada.

## Actualización de perfil y avatares

`Update-ProfileAvatars.sql` actualiza la BD existente para guardar `Profiles.AvatarId`
en lugar de la imagen binaria. Asigna el avatar `1` a todos los perfiles existentes
y crea el perfil predeterminado para las cuentas que no lo tenían. También ajusta
`Users.UserName` a `NVARCHAR(15)` y conserva la unicidad y la restricción de nombres
reservados. Si hay un nombre de más de 15 caracteres o un nombre reservado, detiene
la actualización y revierte la transacción; se deben corregir esos datos antes de
repetirla. Se puede ejecutar de nuevo después de una actualización correcta.

Detener el servidor, respaldar la BD y ejecutar el script completo antes de iniciar
la versión que usa `AvatarId`. El archivo `Create-AtariGo.sql` ya contiene el esquema
para instalaciones nuevas y no se ejecuta sobre una BD existente. La aplicación no
actualiza el esquema automáticamente.

La jugabilidad amplía las tablas existentes `Games` y `GameEvents`. No requiere tablas
adicionales. `Moves` conserva las jugadas y `GamePlayers` las capturas y resultados por jugador.
El código usa exclusivamente ese esquema; no hay selección de diseños antiguos al arrancar.

## Desbloqueo de avatares

`Update-AvatarUnlocks.sql` amplía la restricción de `Profiles.AvatarId` de 1–5 a 1–20
en una BD existente que ya tiene `AvatarId`. No modifica los perfiles guardados y puede
ejecutarse de nuevo. Respaldar la BD y detener el servidor antes de aplicarlo. Las
instalaciones nuevas ya reciben el rango 1–20 desde `Create-AtariGo.sql`. El servidor
cuenta las victorias en partidas completadas antes de permitir un avatar del 6 al 20:
el avatar 6 requiere 5 victorias y cada avatar siguiente requiere 5 más.

## Alineación exacta de la BD instalada

`Align-InstalledDatabase.sql` actualiza la estructura auditada de la BD existente para que
coincida con `Create-AtariGo.sql`. Conserva las tablas, filas e IDs; retira las seis columnas
históricas y ajusta tipos, tamaños, intercalaciones de texto y la intercalación predeterminada
de la BD a `Latin1_General_100_CI_AI_SC`. Reconstruye claves únicas, claves foráneas, valores
predeterminados, restricciones CHECK e índices con las definiciones de instalación.
Este archivo sustituye la limpieza parcial cuando se busca la estructura exacta; no requiere
ejecutar previamente `Remove-LegacyGameplayColumns.sql`.

Respaldar la BD, detener el servidor y cerrar las demás conexiones a esa base. Abrir el
archivo en SQL Server Management Studio, seleccionar la BD existente y ejecutarlo completo
con una cuenta de mantenimiento que tenga `CONTROL` sobre ella. No ejecutarlo dentro de
otra transacción ni interrumpirlo entre fases. El archivo no crea ni selecciona una BD.

Si existen códigos de sala de más de 10 bytes, ejecutar primero `Fix-LegacyRoomCodes.sql`
con el servidor detenido y la misma BD seleccionada. Sustituye solamente esos códigos por
valores aleatorios únicos de 6 caracteres, comprobando colisiones con la intercalación de
referencia. Conserva salas, IDs, estados y relaciones. Muestra los IDs afectados y sus códigos
nuevos; los códigos anteriores de esas salas dejan de servir. Puede repetirse sin volver a
cambiar los códigos ya válidos y revierte todas sus sustituciones si falla una operación.

Antes de cambiar la estructura, muestra las columnas con valores demasiado largos y los
IDs de salas cuyos códigos superan 10 bytes. También rechaza colisiones de valores únicos
con la nueva intercalación. No recorta textos, sustituye códigos ni elimina filas para
resolver esos casos: los datos incompatibles deben resolverse antes de volver a ejecutarlo.
Los hashes históricos más cortos conservan su contenido, con el relleno de espacios propio
de `CHAR(64)`; esto no los regenera ni los convierte en códigos de autenticación válidos.

Primero ensaya la modificación y todas las restricciones dentro de una transacción que
revierte. Si el ensayo pasa, confirma las modificaciones de tablas. SQL Server exige que
`ALTER DATABASE ... COLLATE` se ejecute fuera de una transacción; por eso el cambio de la
intercalación de BD y la restauración de CHECK e índices filtrados son fases posteriores.
Si falla esa fase, restaura esas dependencias y avisa de que las tablas ya fueron actualizadas.
Corregir el impedimento de acceso y volver a ejecutar el archivo completo; no asumir que
todo el proceso se revirtió.
Puede repetirse tras una ejecución correcta y verifica los conteos finales del esquema.

La alineación conserva los usuarios y permisos existentes. Los permisos de lectura de la
cuenta del servidor se corrigen, cuando corresponda, con el archivo separado de permisos.

## Creación y actualización de la cuenta del servidor

`Create-ServerDatabaseUser.sql` crea o actualiza el usuario de BD y el rol `AtariGoRuntime`.
También crea el login si falta y se proporciona una contraseña local. El mismo archivo
sirve para actualizar los permisos de una cuenta existente, sin cambiar su contraseña.
La referencia es la cuenta `AtariGoApp` auditada en la instalación: 39 concesiones al rol,
`CONNECT` al usuario y dos concesiones directas de lectura a `Invitations` y `UserPreferences`.

Abrir el archivo en SQL Server Management Studio con una cuenta de mantenimiento y seleccionar
la BD de la aplicación que ya contiene las tablas de `Create-AtariGo.sql`. Ajustar `@ServerUser`
y `@ServerLogin` únicamente si la cuenta del servidor utiliza otros nombres. Para una instalación
nueva sin login, establecer `@LoginPassword` solo en la copia local; no guardar contraseñas en
Git. La cuenta de mantenimiento necesita permisos para administrar usuarios, el rol y las
concesiones, impersonar al usuario para comprobarlas y, si falta el login, crearlo en la instancia.

Ejecutar el archivo completo. Comprueba las tablas y el mapeo al login; aplica los cambios en
una transacción y verifica los permisos efectivos de objetos y columnas. Si un `DENY` impide
el acceso, revierte los cambios de esa ejecución y pide revisar los permisos existentes.
Puede repetirse. Conserva otras concesiones y pertenencias a roles que ya tenga la cuenta.
Después, reiniciar el servidor con esa misma instancia, BD y cuenta en su configuración privada.

| Tablas | Permisos de la cuenta de referencia |
| --- | --- |
| `AuthenticationCodes`, `Credentials`, `GamePlayers`, `Games`, `Profiles`, `Sessions`, `Users` | `SELECT`, `INSERT`, `UPDATE` |
| `FriendRequests`, `Friendships` | `SELECT`, `INSERT`, `DELETE` |
| `GameConfigurations`, `GameEvents`, `Moves`, `Reports`, `Rooms`, `Sanctions` | `SELECT`, `INSERT` |
| `Invitations`, `UserPreferences` | `SELECT` |

Este archivo reproduce los permisos de la cuenta de referencia. La aplicación no lo ejecuta
automáticamente ni modifica permisos al iniciar. El script parcial de lectura siguiente
se conserva para reparar exclusivamente las dos lecturas adicionales.

## Diagnóstico y permisos del servidor

El servidor comprueba al iniciar que puede seleccionar las columnas del modelo con consultas
`SELECT TOP (0)`: no lee registros ni modifica la estructura. Una estructura correcta sin
registros es válida. Después recupera las partidas interrumpidas antes de aceptar operaciones.
Si cualquiera de esas etapas falla, mantiene el servidor disponible para devolver un rechazo
controlado y no inicia el reloj de partidas.

El cliente recibe únicamente `server-unavailable` y un mensaje localizado de problema del
servidor. La respuesta no identifica tablas, columnas, permisos ni el motivo interno.
El log del servidor explica en inglés qué falló, en qué etapa y qué revisar antes de reiniciar.
El archivo `server-*.log` se guarda en `%LOCALAPPDATA%\AtariGo\logs` de la cuenta del servidor.
Incluye, cuando están disponibles, tabla, número SQL, estado, severidad, procedimiento, línea
y traza de la excepción. El diagnóstico utiliza una descripción controlada de la causa y
excluye mensajes SQL completos, cadenas de conexión y objetos de solicitud.
Esta comprobación no audita todos los permisos de escritura ni sustituye las restricciones
SQL. Si falló la preparación inicial, corregir la BD o los permisos y reiniciar el servidor.

Durante la ejecución, los fallos de conexión, estructura, permisos, consulta o escritura
se traducen a un rechazo general `server-unavailable`; los detalles permanecen en el log.
El diagnóstico identifica la operación y la causa, e incluye los códigos y campos técnicos
seguros disponibles. Para estructura y permisos, identifica el objeto o columna cuando el
mensaje de SQL permite extraer un identificador seguro. No imprime el mensaje SQL completo,
contraseñas, tokens ni valores enviados por el jugador. Se omiten los eventos automáticos
de error de EF que podrían duplicar el diagnóstico con una excepción sin sanear.
Un fallo durante la ejecución no bloquea permanentemente las operaciones posteriores.
No se repiten automáticamente las escrituras; ante un fallo de BD explícito en una partida,
el cliente cierra ese intento sin reenviar la jugada pendiente. Si se perdió la conexión
al confirmar una escritura, el rechazo no garantiza que la BD no la haya confirmado.

`Grant-ServerDatabaseReadPermissions.sql` corrige la falta de lectura detectada en
`Invitations` y `UserPreferences`. Abrirlo en SQL Server Management Studio, seleccionar la BD
de la aplicación y reemplazar solamente el valor de `@ServerUser` por el usuario de BD usado
por el servidor. Ejecutarlo con una cuenta de mantenimiento capaz de conceder los permisos
y de impersonar ese usuario para comprobar el resultado. No crea usuarios, no concede
escritura y no incorpora al servidor a roles administrativos. Si un `DENY` impide la lectura,
revierte los permisos de esta ejecución e indica que hay que revisar el usuario y sus roles.

## Limpieza de columnas antiguas

`Remove-LegacyGameplayColumns.sql` elimina exclusivamente estas columnas históricas:

- `Games.CurrentTurnGamePlayerId`, `Games.BoardStateJson`, `Games.TurnDeadlineUtc`.
- `GameEvents.ActionId`, `GameEvents.ActionRequestJson`, `GameEvents.ActionResultJson`.

Respaldar la BD, detener el servidor y seleccionar la base de la aplicación en SQL Server
Management Studio antes de ejecutar el archivo completo. Usar una cuenta de mantenimiento
con `VIEW DEFINITION` de la BD y permisos para alterar las tablas y dependencias afectadas.
El script no selecciona una instancia ni una base por su cuenta y rechaza bases del sistema.

Retira las claves foráneas, restricciones CHECK, valores predeterminados e índices que
utilizan esas columnas. Si encuentra vistas, rutinas o columnas calculadas dependientes,
se detiene para que se revisen; otros impedimentos SQL también revierten la transacción.
Puede repetirse: las columnas ya retiradas no se vuelven a crear.

No elimina filas ni cambia movimientos, resultados, cuentas, reportes o capacidades de
texto. El contenido de las seis columnas retiradas y sus dependencias sí desaparece; el
respaldo permite conservarlo. No reconstruye ni transforma partidas antiguas para adaptarlas
a las reglas actuales. La aplicación vigente utiliza `Moves` para reconstruir el tablero.

Para una instalación nueva, utilizar `Create-AtariGo.sql`. Para actualizar una BD existente,
utilizar `Align-InstalledDatabase.sql`; si solo se requiere retirar las columnas antiguas,
utilizar `Remove-LegacyGameplayColumns.sql`. Ninguno de estos scripts se ejecuta
automáticamente al iniciar la aplicación.

## Estructura de la jugabilidad

| Tabla | Columnas vigentes |
| --- | --- |
| `Games` | `GameId`, `RoomId`, `GameConfigurationId`, `GameType`, `State`, `StartedAt`, `FinishedAt`, `EndReason`, `StateVersion`. |
| `GameConfigurations` | `GameConfigurationId`, `CaptureGoal`, `GameTimeSeconds`, `TurnTimeSeconds`. |
| `GamePlayers` | `GamePlayerId`, `GameId`, `UserId`, `GuestName`, `GuestIdentityId`, `StoneColor`, `TurnOrder`, `CapturedStones`, `Result`, `JoinedAt`, `LeftAt`. |
| `Moves` | `MoveId`, `GamePlayerId`, `TurnNumber`, `Row`, `Column`, `PlayedAt`, `CapturedStones`. |
| `GameEvents` | `GameEventId`, `GameId`, `GamePlayerId`, `EventType`, `Description`, `CreatedAt`. |

`Games` pierde `BoardStateJson`, `CurrentTurnGamePlayerId` y `TurnDeadlineUtc`, junto con las
restricciones e índices que los usaban. Conserva `StateVersion` como control de concurrencia
optimista de las escrituras SQL y como versión de las instantáneas enviadas al cliente.
`GameEvents` pierde `ActionId`, `ActionRequestJson`, `ActionResultJson` y su índice de acciones.
Las jugadas aceptadas se escriben únicamente en `Moves`; los eventos conservan transiciones
generales de inicio, finalización y vencimiento de turno.

`Moves.GamePlayerId` determina el participante, su color y la partida mediante `GamePlayers`.
No se duplican esos campos en la jugada. Los turnos omitidos por tiempo producen saltos en
`TurnNumber`; reconstruir la partida respeta esos saltos, las capturas y la repetición de
posiciones mediante el motor del juego. La reconstrucción requiere los movimientos completos
ordenados por turno y las mismas reglas. Un cambio futuro de reglas requiere versionarlas.
El historial de la interfaz conserva su resumen actual sin añadir una pantalla de repetición.

Las tablas `Users`, `Credentials`, `Profiles`, `UserPreferences`, `Sessions`,
`AuthenticationCodes`, `FriendRequests`, `Friendships`, `Rooms`, `Invitations`, `Reports` y
`Sanctions` mantienen su estructura. `Invitations` ya exige mediante
`CK_Invitations_Recipient` un destinatario usuario o correo según `InvitationType`; ese mapeo
se incorpora también a EF Core.

## Estado activo y cierre por reinicio

`GameSessionRegistry` posee el tablero, el historial de posiciones utilizado por las reglas,
los plazos, las pausas, los datos de reconexión y las respuestas de acciones del proceso.
El reloj enumera los vencimientos desde ese registro. La sesión de autenticación sigue en
`Sessions`; no debe confundirse con el estado de una partida ni con su conexión dúplex.

Las operaciones de una partida se serializan mediante `GameCoordinator`. Cada colocación se
confirma en una transacción de EF junto con las capturas y el resultado que corresponda.
Solo después de guardar se actualiza el registro activo y se publican las instantáneas.
Un fallo de escritura conserva el tablero anterior y permite reintentar la misma acción.

Se retienen como máximo 1024 recibos por partida, identificados por participante y `ActionId`.
Dentro de esa ventana se devuelve la respuesta original o `ActionConflict` si cambió el
contenido. Al alcanzar el límite se retira el recibo más antiguo. Una jugada aceptada cuyo
recibo ya salió de la ventana lleva una versión anterior y no puede volver a colocarse.
La recuperación exacta de respuestas antiguas o posteriores a un reinicio no está garantizada.
Los estados terminales y sus recibos se retiran tras una hora sin actividad; los estados
activos se mantienen hasta su finalización. No se establece un máximo global de partidas.

Antes de aceptar conexiones, el servicio de reloj cierra las partidas activas sin estado del
proceso: `Cancelled`, motivo `ServerRestart`, participantes `Abandoned` y ningún ganador.
Conserva los movimientos y capturas ya confirmados. Nunca reanuda una partida perdida a partir
de esos movimientos; estos permiten consultar su tablero registrado posteriormente.
El diseño requiere un único proceso servidor propietario de las partidas.

Al volver al lobby desde una partida terminada, el cliente utiliza `GameplaySession.CloseAsync`
antes de cancelar el token de la pantalla. Se rechazan nuevos envíos, se esperan los ya
admitidos y se completa el envío gRPC con `RequestStream.CompleteAsync()`. El servidor reconoce
el fin del stream de entrada, termina de enviar los eventos en cola y cierra la respuesta.
El cliente espera esa respuesta final antes de liberar la llamada y navegar al lobby.

El cierre tiene un plazo máximo de tres segundos. Si la red no responde, o se cancela la
salida, se interrumpe el transporte y se liberan los recursos sin bloquear la interfaz ni
reconectar la sesión que ya se está cerrando. El cierre ordenado de una partida terminal se
registra como `Information` con el mensaje `Completed game stream closed gracefully`.
Las interrupciones inesperadas conservan sus advertencias. No se modifican el resultado
de la partida, los contratos Protobuf ni el esquema SQL para implementar este cierre.

La X de la ventana solicita confirmación antes de abandonar una partida en curso. Cancelar
mantiene la ventana y la conexión abiertas. Al confirmar, se espera cualquier acción previa,
se envía la rendición y se espera una confirmación del servidor antes de cerrar ordenadamente.
La confirmación, el envío y el cierre de la conexión usan un plazo de comunicación de tres
segundos después de aceptar el aviso. Si no se confirma el resultado, se cancela el transporte
y el servidor conserva la resolución por desconexión; el cliente no asigna una derrota local.
Una partida ya terminada se cierra sin otra rendición ni una nueva confirmación de abandono.

Las desconexiones sin aviso mantienen los 30 segundos de gracia. Los logs de advertencia
identifican la partida, el color del participante y los plazos de reconexión de ambos colores. La
reconexión del stream, la rendición aceptada y el resultado final se registran como información.
La aceptación de rendición se registra después de persistir y no se repite al reenviar la
misma acción. El detalle de transporte se conserva en Debug en el servicio de partidas.
La categoría de infraestructura `Grpc.AspNetCore.Server.ServerCallHandler` usa el mínimo
Warning para evitar sus mensajes informativos de lectura duplicados; sus warnings y errores
permanecen habilitados. Los fallos de persistencia continúan registrándose como errores.
Los eventos de conexión, reconexión, desconexión y rendición identifican al participante por
`StoneColor` dentro de `GameId`, sin registrar `PlayerKey`, `GamePlayerId` ni credenciales.

## Normalización y asuntos pendientes

- `GamePlayers.CapturedStones` es un total materializado de las capturas de `Moves`, mantenido
  en la misma escritura. Se conserva para consultas directas. La redundancia entre relaciones
  no demuestra por sí sola una violación formal de 3FN.
- `GamePlayers.Result` conserva el resultado histórico por participante. No se añade otra
  columna de ganador que repita ese hecho.
- Si `GuestIdentityId` determina siempre `GuestName`, repetir el nombre en varias
  participaciones requiere separar la identidad invitada o justificar la excepción.
- En eventos con participante, `GamePlayerId` determina `GameId`; esa duplicación permanece
  en la estructura histórica de `GameEvents`, protegida por una FK compuesta. La escritura
  nueva de eventos generales no utiliza participante. Resolver el diseño completo queda pendiente.
- `TurnOrder` es redundante si negras siempre empiezan; no se clasifica automáticamente como
  violación de 3FN porque participa en claves alternativas junto con `GameId`.
- `Sanctions.TriggeringReportId` es una clave alternativa única. La repetición del destinatario
  no basta para declarar incumplimiento de 3FN. Falta exigir desde SQL que `Sanctions.UserId`
  coincida con el usuario reportado, aunque el servicio lo asigna correctamente.
- El servicio comprueba que el autor y destinatario de un reporte participaron en la partida;
  las FKs actuales no garantizan esa membresía por sí solas.
- El flujo vigente de invitaciones vive en memoria. Si la tabla `Invitations` se utilizara
  exclusivamente con el creador como remitente, revisar la dependencia `RoomId -> SenderId`.
- `GameTimeSeconds` se conserva por compatibilidad histórica; el reloj usa `TurnTimeSeconds`.
- La unicidad actual de `Moves` es por participante y turno. La exclusión de dos jugadas del
  mismo turno de partida se garantiza por el coordinador y la versión SQL. Una escritura
  directa fuera del servidor necesita respetar esa regla.

Estas observaciones distinguen dependencias funcionales, datos derivados y reglas de
integridad. Una excepción justificada no convierte una tabla en 3FN.

## Instalación nueva

`Create-AtariGo.sql` crea directamente el esquema final, sin estructuras transitorias.
Se usa únicamente al instalar desde cero. Crea `AtariGoDB`, las tablas actuales, sus índices
y restricciones; no crea cuentas de jugador ni contraseñas SQL.
No ejecutar este archivo sobre la BD que se quiere actualizar.

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i .\scripts\database\Create-AtariGo.sql
```

Los scripts versionados son la referencia de esta implementación. Los archivos originales
externos al repositorio no se modifican. La aplicación no ejecuta migraciones automáticamente.

## Verificación

```powershell
dotnet build .\AtariGo.slnx
dotnet test .\AtariGo.slnx --no-build
```

Las pruebas `SqlServer` usan Windows y SQL Server LocalDB `(localdb)\MSSQLLocalDB`.
Crean bases temporales `AtariGoGameplayTest_...` y las eliminan al terminar, sin utilizar
la conexión privada de la aplicación. Comprueban la creación del esquema relacional desde
`Create-AtariGo.sql`, la limpieza de columnas y sus dependencias, los permisos de lectura y
los servicios que acceden a SQL Server. Las pruebas de permisos crean un login y un usuario
temporales, que retiran al terminar. Las pruebas de persistencia restantes
usan SQLite aislado y las de dúplex HTTP/2
usan loopback. Estas comprobaciones no sustituyen una prueba LAN entre computadoras.
