# 2.5 Casos de uso

Se incorporan las 26 fichas vigentes, con sus identificadores, objetivos, actores, precondiciones, postcondiciones, datos, flujos, excepciones y reglas de negocio. Los apartados y los identificadores de CU mantienen una numeración consecutiva, de CU-001 a CU-026, compartida por sus referencias cruzadas. Las fichas aplican la política de contraseña y las reglas de partida vigentes.

---

## 2.5.1 CU-001 Registrar cuenta

* **Nombre:** Registrar cuenta
* **Autor:** Equipo AtariGO
* **Objetivo:** Crear una cuenta después de validar sus datos y verificar el correo mediante un código, sin iniciar sesión automáticamente.
* **Descripción:** El jugador invitado proporciona los datos de su cuenta y verifica el correo con un código. Una vez validados, el sistema crea la cuenta y su perfil, confirma el registro y permite volver al inicio de sesión.
* **Actor Primario:** Jugador invitado
* **Disparador:** El jugador invitado selecciona la función «Registrar cuenta».
* **Precondiciones:** El jugador invitado no tiene una sesión registrada y puede abrir el formulario de registro.
* **Postcondiciones:** La cuenta y el perfil quedan creados; el jugador permanece en el inicio de sesión.
* **Operación CRUD:** Leer y crear $(R/C)$
* **Datos de entrada:** Nombre de usuario, correo, contraseña, confirmación y código de verificación del correo.
* **Datos consultados/creados/modificados/eliminados:** Se comprueba la disponibilidad del nombre y correo. Se conserva la solicitud pendiente hasta verificar el código y, al completarla, se crean la cuenta y su perfil.
* **Resultado esperado:** Cuenta creada con el correo verificado, sin iniciar sesión automáticamente.

**Flujo normal:**
1. El jugador invitado selecciona registrar una cuenta desde el inicio de sesión.
2. El sistema solicita nombre de usuario, correo, contraseña y confirmación.
3. El jugador completa los campos y solicita registrarse. [FA-03]
4. El sistema valida los datos, la política de contraseña y la disponibilidad del nombre y correo. [FA-01, FA-02, EX-01]
5. El sistema mantiene el registro pendiente y envía un código de seis dígitos al correo indicado; todavía no crea la cuenta. [EX-03]
6. El jugador introduce el código y solicita verificarlo; también puede reenviarlo o cancelar. [FA-03, FA-04, FA-05]
7. El sistema verifica el código y comprueba que el nombre y correo sigan disponibles antes de crear la cuenta. [FA-02, EX-02]
8. El sistema confirma el registro. El jugador cierra el aviso y permanece en el inicio de sesión, sin entrar automáticamente.

**Flujos alternos:**
* **FA-01:** Los datos son inválidos; se indica el problema y se permite corregir.
  1. El sistema comprueba que el nombre, correo, contraseña y confirmación cumplan los requisitos.
  2. El sistema informa la validación que impide registrar la cuenta y no muestra un registro exitoso.
  3. El jugador corrige los datos y vuelve a solicitar el registro.
* **FA-02:** El nombre o correo ya existen; se informa el conflicto sin crear otra cuenta.
  1. El sistema consulta la disponibilidad del nombre y correo antes de guardar.
  2. Si alguno ya está ocupado, aunque otra persona lo haya registrado durante el proceso, informa que ya está en uso.
  3. El jugador modifica el dato y vuelve a solicitar el registro.
* **FA-03:** El jugador cancela el formulario o la verificación pendiente.
  1. El jugador selecciona cancelar antes de completar la verificación.
  2. El sistema limpia los datos sensibles y solicita descartar el registro pendiente cuando corresponde.
  3. Se muestra el inicio de sesión sin anunciar una cuenta nueva; cancelar no revierte una cuenta cuya creación ya haya sido confirmada por el sistema.
* **FA-04:** El código es incorrecto, expiró o el registro pendiente ya no está disponible.
  1. El sistema rechaza un código incorrecto o vencido sin crear la cuenta.
  2. El registro pendiente admite hasta tres intentos incorrectos acumulados de código; al agotarlos se invalida. El código vence a los diez minutos y el registro pendiente tiene una vigencia de treinta minutos.
  3. Mientras el registro pendiente siga vigente, el jugador puede corregir el código o solicitar otro cuando esté permitido. Si se agotaron los intentos, venció el registro pendiente o el servidor perdió ese estado al reiniciarse, debe comenzar nuevamente.
* **FA-05:** El jugador solicita reenviar el código de registro.
  1. El sistema comprueba la vigencia del registro pendiente, que el nuevo código pueda completar sus diez minutos de vigencia dentro de el plazo de treinta minutos, la espera mínima de sesenta segundos y el máximo de cinco solicitudes de correo por hora para ese correo.
  2. Si admite el reenvío, emite un código que sustituye al anterior y solicita enviarlo. [EX-03]
  3. El sistema informa el resultado o la espera requerida, sin crear todavía la cuenta; si ya no se permite emitir otro código para ese registro pendiente, debe comenzar nuevamente.

**Excepciones:**
* **EX-01:** La solicitud no puede confirmarse por un fallo de comunicación o servicio.
  1. Durante el envío o la consulta ocurre un fallo técnico.
  2. El sistema informa el error y no muestra un registro exitoso sin respuesta válida.
  3. Si se perdió una respuesta después del guardado, un nuevo intento puede informar que el nombre o correo ya están registrados.
* **EX-02:** No puede completarse el registro de la cuenta; se informa el problema sin anunciar un registro exitoso.
  1. El sistema no puede guardar el registro.
  2. La operación fallida no se comunica como registro exitoso y se informa el error sin exponer detalles internos.
  3. El jugador permanece en el flujo de acceso sin iniciar sesión automáticamente.
* **EX-03:** El servicio de correo no confirma el envío del código de registro.
  1. El sistema informa que el envío no pudo completarse.
  2. El sistema no anuncia que el correo llegó ni que la cuenta fue creada.
  3. El jugador puede solicitar otro envío cuando los límites lo permitan o cancelar y volver a intentar el registro.

**Reglas de negocio:**
* Nombre de usuario obligatorio y único, máximo 15 caracteres; se reservan los nombres de invitado.
* Correo obligatorio, válido y único, máximo 254 caracteres.
* Contraseña de 8 a 64 caracteres, al menos una mayúscula, caracteres de texto válidos y confirmación idéntica.
* El registro exige verificar el correo con un código de seis dígitos; esta verificación no sustituye el código de acceso de CU-003.
* El código dura diez minutos y el registro pendiente admite tres intentos incorrectos acumulados, que no se reinician al reenviar. El registro pendiente dura treinta minutos y no se conserva si se reinicia el servidor, por lo que en ese caso debe comenzarse nuevamente.
* El reenvío exige sesenta segundos entre solicitudes y permite hasta cinco solicitudes de correo por hora para el mismo correo; un reenvío admitido sustituye el código anterior.
* La cuenta y el perfil solo se crean tras verificar el código y comprobar nuevamente la disponibilidad del nombre y correo.
* La contraseña se guarda de forma protegida y el registro no inicia sesión automáticamente.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.2 CU-002 Jugar como invitado

* **Nombre:** Jugar como invitado
* **Autor:** Equipo AtariGO
* **Objetivo:** Entrar con un nombre temporal y funciones limitadas.
* **Descripción:** El jugador proporciona un nombre temporal. El sistema añade el prefijo `Guest-` y autoriza el acceso al lobby de invitado, sin crear una cuenta registrada.
* **Actor Primario:** Jugador invitado
* **Disparador:** El jugador invitado selecciona la función «Jugar como invitado».
* **Precondiciones:** El jugador no tiene una sesión de cuenta registrada.
* **Postcondiciones:** Se abre el lobby de invitado sin crear cuenta ni historial.
* **Operación CRUD:** No aplica a la base de datos
* **Datos de entrada:** Nombre temporal.
* **Datos consultados/creados/modificados/eliminados:** Se establece un acceso temporal con el nombre elegido; no se crea una cuenta registrada.
* **Resultado esperado:** Se abre el lobby de invitado sin crear cuenta ni historial.

**Flujo normal:**
1. El jugador selecciona jugar sin cuenta desde el inicio.
2. El sistema solicita un nombre temporal.
3. El jugador escribe el nombre y solicita entrar. [FA-02]
4. El sistema comprueba que tenga de 1 a 15 caracteres admitidos: letras, dígitos o guion bajo. [FA-01]
5. El sistema añade el prefijo `Guest-` al nombre y autoriza el acceso temporal. [EX-01]
6. El sistema abre el lobby de invitado con las funciones permitidas, siempre que el jugador no haya cancelado el acceso.

**Flujos alternos:**
* **FA-01:** El nombre está vacío o incumple su formato; se solicita corregirlo.
  1. Al intentar entrar, el sistema valida el nombre capturado.
  2. Si está vacío, supera 15 caracteres o contiene caracteres no admitidos, informa el problema.
  3. El jugador introduce un nombre válido y vuelve a solicitar el acceso.
* **FA-02:** El jugador cancela; no se abre el lobby de invitado.
  1. El jugador cierra el diálogo o regresa al inicio.
  2. El sistema cancela la espera y descarta los datos capturados en el diálogo.
  3. Si el acceso se autoriza después de cancelar, el sistema intenta dejarlo sin efecto y no abre el lobby.

**Excepciones:**
* **EX-01:** No puede establecerse el acceso de invitado requerido para jugar; el sistema informa el error.
  1. El sistema no puede establecer el acceso temporal necesario para entrar al lobby.
  2. Se informa la falla y no se presenta al jugador como conectado.
  3. El jugador permanece en el inicio y puede intentar de nuevo.

**Reglas de negocio:**
* El invitado puede participar en partidas públicas.
* El invitado no envía chat, no reporta y no conserva historial personal.
* Dos invitados pueden utilizar el mismo nombre temporal. Si coinciden en una partida sin distinguir mayúsculas, el tablero los diferencia con «(tú)» y «(rival)» en el idioma elegido; esta distinción no se aplica a registrados ni al chat.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.3 CU-003 Iniciar sesión

* **Nombre:** Iniciar sesión
* **Autor:** Equipo AtariGO
* **Objetivo:** Verificar el acceso a la cuenta y confirmar cada acceso mediante un código enviado por correo.
* **Descripción:** El jugador registrado proporciona su nombre de usuario o correo y contraseña y confirma cada acceso con un código enviado a su correo. El sistema controla los intentos fallidos, bloqueos temporales y suspensiones antes de abrir el lobby.
* **Actor Primario:** Jugador registrado
* **Disparador:** El jugador registrado selecciona la función «Iniciar sesión».
* **Precondiciones:** Existe una cuenta registrada y el jugador no tiene una sesión iniciada.
* **Postcondiciones:** Se crea una sesión autorizada o se informa la restricción de la cuenta.
* **Operación CRUD:** Leer, crear y actualizar códigos, intentos y sesión $(R/C/U)$.
* **Datos de entrada:** Nombre de usuario o correo, contraseña y código de acceso.
* **Datos consultados/creados/modificados/eliminados:** Se comprueban los datos de acceso, el estado de la cuenta y los intentos fallidos; se inicia la sesión tras verificar el código.
* **Resultado esperado:** Se crea una sesión autorizada o se informa la restricción de la cuenta.

**Flujo normal:**
1. El jugador escribe su nombre de usuario o correo y su contraseña en el inicio de sesión.
2. El sistema verifica la contraseña y comprueba si existe un bloqueo, suspensión u otra sesión conectada. [FA-01, FA-02, EX-02]
3. El sistema envía al correo asociado un código de seis dígitos con vigencia de diez minutos. [EX-01]
4. El sistema solicita el código y muestra el contador de treinta segundos para habilitar su reenvío.
5. El jugador introduce el código o solicita reenviarlo cuando se habilita la opción. [FA-03, FA-04, FA-05]
6. El sistema comprueba que el código sea correcto y siga vigente para ese acceso. [FA-01, FA-06]
7. El sistema inicia la sesión y abre el lobby registrado, mostrando la cuenta utilizada. [EX-02]

**Flujos alternos:**
* **FA-01:** Contraseña o código incorrecto; los fallos contabilizables pueden bloquear el acceso durante cinco minutos.
  1. El sistema detecta una contraseña o código incorrecto atribuible al jugador.
  2. Informa el resultado de esa etapa y registra el intento cuando corresponde.
  3. Si el acceso todavía está permitido, el jugador corrige el dato y repite la etapa.
  4. Al alcanzar tres fallos contabilizables se aplica el bloqueo de cinco minutos; el sistema informa el bloqueo y la espera correspondiente.
* **FA-02:** La cuenta está suspendida, bloqueada o ya conectada; no se abre otra sesión.
  1. El sistema detecta una restricción de acceso o una conexión registrada vigente.
  2. El sistema muestra el resultado correspondiente y, cuando la respuesta lo incluye, el motivo o tiempo de espera.
  3. No se completa el acceso; el jugador debe resolver la condición antes de volver a intentarlo.
* **FA-03:** El jugador solicita reenviar el código; se respetan los límites de reenvío.
  1. Durante la confirmación, el sistema mantiene el reenvío desactivado y muestra un contador hasta cumplir la espera de treinta segundos o el plazo mayor indicado por el sistema.
  2. Al solicitar otro código, el sistema comprueba la espera, los límites y el plazo de emisión de treinta minutos del acceso pendiente; si admite el reenvío, sustituye el código anterior.
  3. El sistema informa el resultado y actualiza la espera; si falla el correo, se aplica EX-01. Si ya no se admite emitir otro código para ese acceso, el jugador debe comenzar nuevamente el inicio de sesión.
* **FA-04:** El código expiró; se requiere solicitar otro código antes de continuar.
  1. Al comprobar el código, el sistema detecta que transcurrieron más de diez minutos desde su emisión.
  2. El sistema informa que el código expiró y no crea la sesión.
  3. El jugador solicita uno nuevo y vuelve a la etapa de confirmación; la expiración por sí sola no cuenta como error de contraseña.
* **FA-05:** El jugador cancela la confirmación del código.
  1. El jugador cierra la confirmación antes de completar el acceso.
  2. El sistema solicita dejar sin efecto el acceso pendiente y borra el código de la pantalla.
  3. No se crea una sesión; para volver a intentarlo debe proporcionar otra vez su nombre de usuario o correo y contraseña.
* **FA-06:** El acceso pendiente fue cancelado, sustituido o se perdió al reiniciar el servidor.
  1. El sistema no encuentra un acceso pendiente válido para comprobar el código recibido.
  2. El sistema informa que no puede completar esa confirmación y no abre el lobby.
  3. El jugador inicia nuevamente el flujo con su nombre de usuario o correo y contraseña.

**Excepciones:**
* **EX-01:** Falla el envío; el jugador puede solicitar un reenvío. Si vuelve a fallar, se informa que intente iniciar sesión más tarde.
  1. El servicio de correo informa que no pudo enviar el código de inicio de sesión.
  2. El sistema ofrece al jugador solicitar un reenvío y no afirma que el mensaje llegó.
  3. Si el segundo envío también falla, informa que intente iniciar sesión más tarde; no crea sesión ni cuenta un fallo atribuible al jugador.
* **EX-02:** Falla el servidor o la creación de sesión; se informa el error sin contar un intento del jugador.
  1. El sistema no puede verificar el acceso o crear la sesión por un problema técnico.
  2. El sistema informa que el inicio no se completó y no abre el lobby registrado.
  3. El fallo del sistema no aumenta el contador de intentos incorrectos; el jugador puede reintentar más tarde.

**Reglas de negocio:**
* Se exige código en cada inicio de sesión.
* El código tiene seis dígitos y dura diez minutos. El plazo de emisión y reenvío para el acceso pendiente es de treinta minutos; cada código emitido mantiene su propia vigencia.
* La espera vigente entre envíos es de treinta segundos; el sistema muestra un contador y desactiva Reenviar hasta cumplirla, respetando un plazo mayor si el sistema lo indica.
* Tres fallos contabilizables de contraseña o código bloquean el inicio cinco minutos; los fallos de sistema no cuentan.
* Una cuenta suspendida no inicia sesión y muestra motivo y plazo.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.4 CU-004 Recuperar contraseña

* **Nombre:** Recuperar contraseña
* **Autor:** Equipo AtariGO
* **Objetivo:** Recuperar acceso mediante un código enviado al correo asociado.
* **Descripción:** El jugador solicita recuperar su cuenta mediante un código enviado al correo asociado. El sistema protege la existencia de cuentas con una respuesta genérica y confirma la sustitución de la contraseña solo después de guardarla y cerrar las sesiones afectadas.
* **Actor Primario:** Jugador registrado
* **Disparador:** El jugador registrado selecciona la función «Recuperar contraseña».
* **Precondiciones:** El jugador dispone del nombre de usuario o correo de una cuenta registrada.
* **Postcondiciones:** La nueva contraseña sustituye a la anterior sin iniciar sesión.
* **Operación CRUD:** Consultar la cuenta, emitir el código y actualizar la contraseña y las sesiones $(R/C/U)$.
* **Datos de entrada:** Nombre de usuario o correo, código, contraseña nueva y confirmación.
* **Datos consultados/creados/modificados/eliminados:** Se consulta la cuenta, se emite un código de recuperación y, al completarse el cambio, se actualiza la contraseña y se dejan sin efecto los códigos y sesiones afectados.
* **Resultado esperado:** La nueva contraseña sustituye a la anterior sin iniciar sesión.

**Flujo normal:**
1. El jugador selecciona recuperar contraseña desde el inicio de sesión.
2. El sistema solicita el nombre de usuario o correo de la cuenta.
3. El jugador proporciona el dato y pide el código de recuperación. [FA-02]
4. El sistema responde sin revelar si la cuenta existe; cuando corresponde y el envío está permitido, envía un código al correo asociado. [EX-01]
5. El sistema solicita el código de seis dígitos, la contraseña nueva y su confirmación, y muestra el contador de reenvío.
6. El jugador completa los campos y solicita el cambio, o pide reenviar el código cuando se habilita la opción. [FA-03]
7. El sistema valida el código, su vigencia y la política de contraseña. [FA-01]
8. El sistema guarda la nueva contraseña, deja sin efecto los códigos aplicables y cierra las sesiones afectadas. [EX-02]
9. El sistema confirma el cambio y permite volver al inicio de sesión, sin entrar automáticamente.

**Flujos alternos:**
* **FA-01:** El código o la contraseña no son válidos; el sistema indica qué puede corregirse.
  1. Al recibir los datos, el sistema comprueba el código, su vigencia y la nueva contraseña.
  2. Si alguno es inválido, el sistema identifica qué campo puede corregirse y conserva la contraseña anterior.
  3. El jugador corrige la información o solicita un código vigente antes de repetir el cambio.
* **FA-02:** El jugador cancela; se descartan los datos del diálogo sin solicitar el cambio.
  1. Antes de confirmar el cambio, el jugador cancela la recuperación.
  2. El sistema limpia el código y las contraseñas de la interfaz y vuelve al inicio.
  3. Cerrar el diálogo no equivale a dejar sin efecto un código ya enviado; no se solicita sustituir la contraseña.
* **FA-03:** El jugador solicita reenviar el código de recuperación.
  1. El sistema muestra la espera restante de treinta segundos y mantiene Reenviar desactivado hasta cumplirla; respeta un plazo mayor si el sistema lo indica.
  2. Cuando se habilita el botón, el jugador solicita el reenvío; el sistema comprueba sus límites y, si admite la emisión, sustituye el código anterior.
  3. El sistema informa el resultado sin revelar si la cuenta existe. El aviso general no garantiza el envío cuando la cuenta no existe o todavía no puede recibir otro código; si se confirma un fallo del servicio de correo, se aplica EX-01.

**Excepciones:**
* **EX-01:** No se puede enviar el código; se informa el fallo sin afirmar que llegó.
  1. El servicio de correo no confirma el envío del código de recuperación.
  2. El sistema informa que el correo no pudo enviarse y no presenta el proceso como completado.
  3. El jugador permanece en recuperación para intentar después; la contraseña no cambia.
* **EX-02:** No se confirma la actualización; se informa el resultado sin asegurar qué contraseña quedó vigente si se perdió la respuesta.
  1. La solicitud de cambio no obtiene una confirmación válida por un fallo de guardado o comunicación.
  2. Un rechazo confirmado no se muestra como cambio exitoso; una respuesta perdida no demuestra que la contraseña anterior siga vigente.
  3. El sistema informa el resultado no confirmado y permite cerrar el flujo para comprobar el acceso o iniciar otra recuperación.

**Reglas de negocio:**
* El código tiene seis dígitos, dura diez minutos y admite hasta cinco intentos incorrectos de código; al agotarlos se invalida. Una contraseña nueva inválida no se cuenta como intento incorrecto de código y un reenvío admitido sustituye el código anterior.
* La espera vigente entre envíos es de treinta segundos, con contador y botón desactivado hasta que termine; se respetan los límites adicionales que indique el sistema.
* La contraseña nueva cumple la política de registro y su confirmación debe coincidir.
* El cambio confirmado deja sin efecto el código utilizado y cierra las sesiones afectadas, sin iniciar una sesión automáticamente.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.5 CU-005 Cambiar contraseña

* **Nombre:** Cambiar contraseña
* **Autor:** Equipo AtariGO
* **Objetivo:** Sustituir la contraseña desde una sesión activa.
* **Descripción:** Desde su perfil, el jugador proporciona la contraseña actual y una nueva con su confirmación. Al completar el cambio, el sistema cierra las sesiones afectadas; para continuar, el jugador debe iniciar sesión nuevamente.
* **Actor Primario:** Jugador registrado
* **Disparador:** El jugador registrado selecciona la función «Cambiar contraseña».
* **Precondiciones:** El jugador inició sesión y conoce su contraseña actual.
* **Postcondiciones:** La nueva contraseña queda vigente y se cierran las sesiones afectadas, incluida la utilizada para el cambio.
* **Operación CRUD:** Leer y actualizar $(R/U)$
* **Datos de entrada:** Contraseña actual, nueva y confirmación.
* **Datos consultados/creados/modificados/eliminados:** Se comprueba la contraseña actual, se guarda la nueva y se dejan sin efecto los códigos de acceso pendientes y las sesiones afectadas.
* **Resultado esperado:** Contraseña actualizada y sesiones cerradas; el jugador deberá iniciar sesión nuevamente.

**Flujo normal:**
1. El jugador abre Cambiar contraseña desde su perfil.
2. El sistema solicita la contraseña actual, la nueva y su confirmación.
3. El jugador completa los campos y solicita guardar. [FA-02]
4. El sistema comprueba que sea el propietario de la cuenta y valida las contraseñas. [FA-01]
5. El sistema guarda la nueva contraseña, deja sin efecto los códigos de acceso pendientes y cierra las sesiones afectadas. [EX-01]
6. El sistema informa el resultado; el jugador debe iniciar sesión nuevamente para continuar.

**Flujos alternos:**
* **FA-01:** Contraseña actual incorrecta, nueva inválida o confirmación distinta; se solicita corregir.
  1. El sistema detecta que la contraseña actual no coincide, la nueva incumple la política o su confirmación es distinta.
  2. El sistema señala la validación fallida sin guardar la nueva contraseña.
  3. El jugador corrige los campos y vuelve a solicitar el cambio mientras conserva su sesión.
* **FA-02:** El jugador cancela; la contraseña no cambia.
  1. El jugador cierra la opción o selecciona cancelar antes de guardar.
  2. El sistema descarta los valores de contraseña capturados en la vista.
  3. La contraseña anterior continúa vigente y el jugador vuelve a su perfil.

**Excepciones:**
* **EX-01:** No se confirma el cambio; se informa el resultado sin garantizar que la contraseña anterior siga vigente si se perdió la respuesta.
  1. Ocurre un fallo de guardado o comunicación durante el cambio.
  2. El sistema no anuncia un cambio exitoso sin confirmación; un fallo de respuesta no demuestra que la actualización no se haya aplicado.
  3. El jugador comprueba el acceso mediante el inicio de sesión o la recuperación de contraseña según el resultado.

**Reglas de negocio:**
* Solo el propietario con sesión iniciada modifica su contraseña; el cambio confirmado cierra las sesiones afectadas.
* La contraseña nueva cumple la política y se guarda de forma protegida.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.6 CU-006 Personalizar perfil

* **Nombre:** Personalizar perfil
* **Autor:** Equipo AtariGO
* **Objetivo:** Modificar los datos permitidos del perfil propio, incluido icono y nombre de usuario.
* **Descripción:** El jugador consulta nombre, correo, avatar y victorias de su perfil. Puede editar el nombre y seleccionar un avatar desbloqueado; el sistema valida y guarda esos dos datos, mientras correo y victorias se muestran como información de consulta.
* **Disparador:** El jugador registrado selecciona la función «Personalizar perfil».
* **Actor Primario:** Jugador registrado
* **Precondiciones:** El jugador inició sesión.
* **Postcondiciones:** El perfil conserva únicamente los cambios confirmados.
* **Operación CRUD:** Leer y actualizar $(R/U)$
* **Datos de entrada:** Nombre de usuario y avatar seleccionado.
* **Datos consultados/creados/modificados/eliminados:** Se consultan los datos del perfil y las victorias; se actualizan el nombre de usuario y el avatar.
* **Resultado esperado:** El perfil conserva únicamente los cambios confirmados.

**Flujo normal:**
1. El jugador abre Personalización.
2. El sistema muestra nombre, correo, avatar, victorias y catálogo de avatares; correo y victorias solo pueden consultarse. [EX-01]
3. El jugador edita el nombre o elige un avatar desbloqueado y pulsa Guardar y cerrar.
4. El sistema comprueba que el nombre sea válido y esté disponible, y que el avatar exista y esté desbloqueado por las victorias del jugador. [FA-01]
5. El sistema guarda el nombre y avatar elegidos. [EX-01]
6. El sistema cierra Personalización y vuelve al lobby con el perfil actualizado.

**Flujos alternos:**
* **FA-01:** El nombre es inválido u ocupado, o el avatar está bloqueado o no existe; se solicita corregir.
  1. El sistema valida el nombre y la selección de avatar recibida.
  2. Si el nombre no es válido o disponible, o no se cumple el desbloqueo del avatar, informa la causa sin confirmar la actualización.
  3. El jugador corrige el nombre o elige un avatar permitido y vuelve a guardar, o utiliza Volver al lobby. [FA-02]
* **FA-02:** Después de un error, el jugador utiliza Volver al lobby.
  1. Si falla la carga, la validación o el guardado, el sistema habilita Volver al lobby cuando no hay un guardado en curso. [EX-01]
  2. El jugador selecciona ese botón para salir de la personalización y descartar los cambios que no se confirmaron como guardados.
  3. La salida no solicita otro guardado ni revierte una actualización que el sistema ya hubiera aplicado; normalmente se sale con Guardar y cerrar, sin un botón general de Cancelar.

**Excepciones:**
* **EX-01:** No puede confirmarse la actualización; no se presenta los cambios pendientes como perfil guardado.
  1. La consulta o actualización no obtiene una respuesta válida por un fallo técnico.
  2. El sistema informa el problema y no sustituye el perfil confirmado por una edición que no fue confirmada.
  3. Un rechazo de validación conserva los datos guardados; perder la respuesta no permite asegurar que el cambio no se haya guardado.

**Reglas de negocio:**
* Solo el propietario modifica su nombre y avatar; correo y victorias se muestran como datos de consulta.
* Existen 20 avatares: los cinco primeros están desbloqueados y cada avatar posterior requiere cinco victorias adicionales, desde cinco para el sexto hasta setenta y cinco para el vigésimo; el sistema valida esa condición.
* El nombre nuevo debe ser válido, único y se utiliza en los inicios de sesión posteriores.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.7 CU-007 Buscar jugadores

* **Nombre:** Buscar jugadores
* **Autor:** Equipo AtariGO
* **Objetivo:** Encontrar jugadores a quienes enviar una solicitud de amistad buscando por el inicio de su nombre.
* **Descripción:** El jugador busca por el inicio del nombre de usuario. El sistema devuelve hasta veinte cuentas activas ordenadas por nombre y excluye al solicitante, sus amistades y las cuentas con solicitudes pendientes entre ambos.
* **Actor Primario:** Jugador registrado
* **Disparador:** El jugador registrado selecciona la función «Buscar jugadores».
* **Precondiciones:** El jugador inició sesión.
* **Postcondiciones:** Se muestran coincidencias sin alterar cuentas.
* **Operación CRUD:** Leer (R)
* **Datos de entrada:** Inicio del nombre de usuario, de 2 a 15 caracteres.
* **Datos consultados/creados/modificados/eliminados:** Se consulta información pública de jugadores.
* **Resultado esperado:** Se muestran coincidencias sin alterar cuentas.

**Flujo normal:**
1. El jugador abre Buscar jugadores desde su lobby.
2. El sistema muestra el campo para buscar por el inicio del nombre de usuario.
3. El jugador introduce de 2 a 15 caracteres y pulsa Buscar.
4. El sistema valida el texto y busca cuentas activas; excluye al propio jugador, sus amigos y las cuentas con solicitudes pendientes entre ambos. [EX-01]
5. El sistema muestra hasta veinte coincidencias ordenadas por nombre, o indica que no hay resultados. [FA-01]
6. El jugador puede enviar una solicitud mediante CU-008, cambiar el texto para buscar otra vez o volver al lobby.

**Flujos alternos:**
* **FA-01:** No hay coincidencias; se muestra una lista vacía y se permite cambiar criterios.
  1. La consulta termina correctamente, pero ningún jugador visible coincide con el criterio.
  2. El sistema muestra un estado vacío, sin presentar nombres inventados ni conservar resultados de otra búsqueda.
  3. El jugador modifica el criterio y realiza otra consulta.

**Excepciones:**
* **EX-01:** La consulta falla; se informa sin mostrar datos incompletos como definitivos.
  1. La búsqueda no puede completarse por un error de consulta o comunicación.
  2. El sistema indica que los resultados no están disponibles y evita presentarlos como actuales.
  3. El jugador puede repetir la búsqueda sin modificar su cuenta.

**Reglas de negocio:**
* La búsqueda utiliza de 2 a 15 caracteres del inicio del nombre y muestra como máximo veinte jugadores que puedan recibir la solicitud.
* No se muestran contraseñas ni correo privado.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.8 CU-008 Gestionar solicitudes de amistad

* **Nombre:** Gestionar solicitudes de amistad
* **Autor:** Equipo AtariGO
* **Objetivo:** Enviar solicitudes y responder las recibidas.
* **Descripción:** El jugador envía solicitudes desde la búsqueda y consulta las recibidas y enviadas. Puede aceptar o rechazar una recibida y cancelar una enviada; al aceptar, el sistema establece la amistad y retira la solicitud procesada.
* **Actor Primario:** Jugador registrado
* **Disparador:** El jugador registrado selecciona la función «Gestionar solicitudes de amistad».
* **Precondiciones:** El jugador inició sesión.
* **Postcondiciones:** La solicitud queda enviada, resuelta o cancelada; al aceptar se establece la amistad cuando corresponde.
* **Operación CRUD:** Leer, crear y eliminar solicitudes o relaciones según la acción $(R/C/D)$.
* **Datos de entrada:** Jugador destinatario, solicitud seleccionada y decisión de enviar, aceptar, rechazar o cancelar.
* **Datos consultados/creados/modificados/eliminados:** Se consultan las solicitudes y amistades; se crea una solicitud o amistad y se retiran las solicitudes resueltas o canceladas.
* **Resultado esperado:** Solicitud enviada, resuelta o cancelada y listas actualizadas con el resultado confirmado.

**Flujo normal:**
1. El jugador abre las solicitudes recibidas y enviadas, o elige agregar a un jugador encontrado en CU-007.
2. El sistema muestra las listas completas, permite desplazarse cuando no caben y volver a consultarlas con Actualizar.
3. El jugador elige enviar una solicitud, aceptar o rechazar una recibida, o cancelar una enviada. [FA-02]
4. El sistema verifica que la acción corresponda a su cuenta y que no exista una amistad o solicitud incompatible. [FA-01]
5. El sistema envía la solicitud, establece la amistad al aceptar o retira la solicitud resuelta o cancelada, según la acción. [EX-01]
6. El sistema confirma el resultado y actualiza las listas correspondientes.

**Flujos alternos:**
* **FA-01:** Ya existe amistad, solicitud incompatible o destinatario inválido; se informa sin duplicar registros.
  1. Antes de crear o responder la solicitud, el sistema verifica al destinatario, la amistad y las solicitudes existentes.
  2. Si la relación ya existe, el destinatario no es válido o la solicitud dejó de ser compatible, no duplica registros.
  3. El sistema explica la condición y actualiza la lista para que el jugador elija otra acción.
* **FA-02:** El remitente cancela una solicitud enviada que aún está pendiente.
  1. El jugador selecciona cancelar en una solicitud de su lista de enviadas.
  2. El sistema comprueba que sea su remitente y elimina la solicitud si continúa pendiente.
  3. El sistema retira la solicitud cuando confirma que fue cancelada o que ya no está pendiente.

**Excepciones:**
* **EX-01:** La operación no obtiene confirmación; no se presenta una decisión como completada sin una respuesta válida.
  1. Ocurre un fallo técnico al enviar, responder o cancelar.
  2. El sistema informa el problema y no actualiza la lista como si hubiera recibido una confirmación válida.
  3. La pérdida de respuesta no prueba que la operación no se haya completado; el jugador puede actualizar las listas para conocer su estado.

**Reglas de negocio:**
* No se envía solicitud a uno mismo ni se duplica una amistad o solicitud pendiente entre las mismas cuentas.
* Solo el destinatario acepta o rechaza una recibida; solo el remitente cancela una enviada.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.9 CU-009 Consultar lista de amigos

* **Nombre:** Consultar lista de amigos
* **Autor:** Equipo AtariGO
* **Objetivo:** Ver los amigos asociados a la cuenta.
* **Descripción:** Al entrar al lobby registrado, el jugador ve sus amigos y quiénes están conectados. La lista refleja automáticamente los cambios de conexión y amistad mientras hay comunicación con el sistema.
* **Actor Primario:** Jugador registrado
* **Disparador:** El jugador accede al lobby registrado.
* **Precondiciones:** El jugador inició sesión.
* **Postcondiciones:** Se muestra la lista sin modificar relaciones.
* **Operación CRUD:** Leer (R)
* **Datos de entrada:** Cuenta con sesión iniciada y texto de búsqueda en la lista.
* **Datos consultados/creados/modificados/eliminados:** Se consultan relaciones de amistad e información visible.
* **Resultado esperado:** Se muestra la lista sin modificar relaciones.

**Flujo normal:**
1. El jugador accede al lobby con su sesión registrada.
2. El sistema consulta los amigos de su cuenta y su estado de conexión. [EX-01]
3. El sistema muestra la lista dentro del lobby o informa que está vacía. [FA-01]
4. El jugador utiliza el buscador y revisa las acciones disponibles para cada amigo.
5. El sistema actualiza automáticamente los cambios de conexión y amistad mientras mantiene la comunicación. [EX-01]
6. El jugador puede seleccionar una acción o continuar en el lobby; consultar la lista no modifica sus amistades.

**Flujos alternos:**
* **FA-01:** No hay amigos; se muestra el estado vacío y se ofrece buscar jugadores.
  1. El sistema consulta correctamente la cuenta y no encuentra relaciones de amistad vigentes.
  2. El sistema muestra una lista vacía con una explicación, sin tratarlo como error de servicio.
  3. El jugador puede abrir la búsqueda de jugadores para iniciar una solicitud.

**Excepciones:**
* **EX-01:** No puede consultarse o actualizarse la lista de amigos; el sistema informa el problema.
  1. No puede recibirse la lista inicial o se interrumpe su actualización.
  2. El sistema muestra el estado de conexión o el mensaje de error correspondiente.
  3. La falta de actualización no se presenta como prueba de que todos los amigos estén desconectados.

**Reglas de negocio:**
* Solo se muestran relaciones de la cuenta con sesión iniciada.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.10 CU-010 Eliminar amigo

* **Nombre:** Eliminar amigo
* **Autor:** Equipo AtariGO
* **Objetivo:** Quitar una relación de amistad propia.
* **Descripción:** El jugador selecciona una amistad, confirma que desea eliminarla y recibe la lista actualizada después de que el sistema elimina esa relación.
* **Disparador:** El jugador registrado selecciona la función «Eliminar amigo».
* **Actor Primario:** Jugador registrado
* **Precondiciones:** El jugador inició sesión y existe la relación.
* **Postcondiciones:** La relación deja de figurar en la lista.
* **Operación CRUD:** Leer y eliminar $(R/D)$
* **Datos de entrada:** Amigo seleccionado y confirmación.
* **Datos consultados/creados/modificados/eliminados:** Se consulta y elimina la relación de amistad.
* **Resultado esperado:** La relación deja de figurar en la lista.

**Flujo normal:**
1. El jugador selecciona al amigo que desea eliminar de su lista.
2. El sistema muestra el nombre del amigo y solicita confirmar la eliminación. [FA-01]
3. El jugador confirma.
4. El sistema elimina la amistad de su cuenta o comprueba que ya no existe. [EX-01]
5. El sistema retira al amigo de la lista y confirma el resultado.

**Flujos alternos:**
* **FA-01:** El jugador cancela; la amistad se conserva.
  1. En el diálogo de confirmación, el jugador decide conservar la amistad.
  2. El sistema cierra el diálogo sin eliminar la amistad.
  3. La relación permanece en la lista y el caso termina.

**Excepciones:**
* **EX-01:** No puede confirmarse la eliminación; el sistema conserva al amigo en la lista y muestra el error.
  1. La solicitud de eliminación falla o no obtiene una respuesta válida.
  2. El sistema conserva al amigo en la lista y no muestra una eliminación confirmada.
  3. Si la respuesta indica que la relación ya estaba ausente, la trata como un resultado válido y retira al amigo de la lista; una respuesta perdida no determina el estado guardado.

**Reglas de negocio:**
* Solo se elimina una relación perteneciente al jugador autenticado.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.11 CU-011 Crear y configurar sala privada

* **Nombre:** Crear y configurar sala privada
* **Autor:** Equipo AtariGO
* **Objetivo:** Elegir la configuración, crear la sala y obtener su código.
* **Descripción:** El jugador elige una meta de 1, 3 o 5 capturas y crea una sala privada como anfitrión. Obtiene un código para compartirlo y espera un rival; la partida comienza posteriormente mediante CU-016.
* **Actor Primario:** Jugador registrado
* **Disparador:** El jugador registrado selecciona la función «Crear y configurar sala privada».
* **Precondiciones:** El jugador inició sesión y no participa en otra sala incompatible.
* **Postcondiciones:** Se crea una sala en espera con su anfitrión y código.
* **Operación CRUD:** Crear o recuperar una sala temporal; la partida se registra al iniciar.
* **Datos de entrada:** Meta de 1, 3 o 5 capturas; los turnos duran 30 segundos y no hay un límite general de duración de la partida.
* **Datos consultados/creados/modificados/eliminados:** Se valida la sesión y se crea o reutiliza la sala temporal con anfitrión, configuración y código.
* **Resultado esperado:** Se crea una sala en espera con su anfitrión y código.

**Flujo normal:**
1. El jugador selecciona Crear sala privada.
2. El sistema ofrece metas de 1, 3 y 5 capturas, con una captura seleccionada inicialmente.
3. El jugador elige la meta y confirma la creación. [FA-01]
4. El sistema comprueba que su sesión y la configuración sean válidas, y crea la sala con el jugador como anfitrión; si tiene una sala que puede reutilizar, la recupera. [EX-01]
5. Para una sala nueva, el sistema asigna un código de seis caracteres alfanuméricos, distinto al de cualquier otra sala activa, y una vigencia de una hora.
6. El sistema abre la sala en espera del rival y muestra el código para compartirlo. [FA-02]

**Flujos alternos:**
* **FA-01:** Los valores no son válidos o el jugador cancela; se permite corregir o volver al lobby.
  1. Al confirmar la configuración, el sistema detecta un valor fuera de las opciones permitidas, o el jugador cancela antes de crear.
  2. Si los valores son inválidos, el sistema señala cuáles debe corregir y conserva los demás.
  3. Si cancela, vuelve al lobby; en ambos casos no se crea una sala ni se asigna un código.
* **FA-02:** La sala vence mientras permanece en espera.
  1. Al cumplirse una hora desde su creación, el sistema cierra la sala y deja sin efecto las invitaciones pendientes.
  2. Los participantes reciben el aviso «La sala privada venció. Volviste al lobby.» en el idioma seleccionado y vuelven al lobby al recibir la notificación.
  3. Para continuar, deben crear otra sala; no se reutiliza una sala vencida como si siguiera disponible.

**Excepciones:**
* **EX-01:** No puede crearse la sala; se informa sin presentar un código inexistente.
  1. La creación de la sala o de su código falla después de enviar la solicitud.
  2. El sistema informa que no pudo crear la sala y no muestra un código para utilizarla.
  3. El jugador permanece en la configuración o vuelve al lobby sin mostrar un código inexistente.

**Reglas de negocio:**
* Solo un jugador registrado crea una sala privada; la sala es temporal y la partida se guarda al iniciar.
* La meta permitida es de 1, 3 o 5 capturas; los turnos duran 30 segundos y no hay un límite general de duración de la partida.
* El código identifica una sala disponible y no garantiza una plaza cuando la sala ya se llenó o cerró.
* El código tiene seis caracteres alfanuméricos y es único entre salas activas.
* La sala en espera dura una hora desde su creación; reutilizarla o enviar invitaciones no renueva ese plazo. Este límite no determina la duración de una partida ya iniciada.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.12 CU-012 Unirse a sala privada

* **Nombre:** Unirse a sala privada
* **Autor:** Equipo AtariGO
* **Objetivo:** Ingresar a una sala disponible mediante su código.
* **Descripción:** El jugador proporciona un código de seis caracteres. El sistema comprueba que la sala permita el ingreso y lo incorpora, o recupera su participación si ya pertenecía a ella.
* **Actor Primario:** Jugador registrado
* **Disparador:** El jugador registrado selecciona la función «Unirse a sala privada».
* **Precondiciones:** El jugador inició sesión y dispone de un código.
* **Postcondiciones:** El jugador accede a la sala con su rol confirmado; si ya pertenecía a ella, se recupera su pertenencia.
* **Operación CRUD:** Consultar la sala y actualizar sus participantes.
* **Datos de entrada:** Código de seis caracteres alfanuméricos, presentado en mayúsculas.
* **Datos consultados/creados/modificados/eliminados:** Se consulta sala y se actualizan participantes.
* **Resultado esperado:** El jugador accede a la sala y puede ver a sus participantes y quién es el anfitrión.

**Flujo normal:**
1. El jugador selecciona Unirse a sala privada.
2. El sistema solicita el código de la sala.
3. El jugador introduce el código; el sistema lo presenta en mayúsculas y comprueba sus seis caracteres.
4. El sistema busca la sala y verifica su disponibilidad, el espacio y si el jugador ya pertenece a ella o a otra sala incompatible. [FA-01]
5. Si puede ingresar, el sistema lo incorpora; si ya pertenecía a esa sala, recupera su participación. [EX-01]
6. El sistema abre la sala, indica quién es el anfitrión y comunica a ambos participantes los cambios posteriores.

**Flujos alternos:**
* **FA-01:** Código inválido, sala vencida, cerrada o completa; se explica la condición y se permite otro código.
  1. El sistema busca el código y comprueba que la sala siga abierta y con espacio.
  2. Si el código no existe, la sala venció, cerró o ya está completa, informa la razón aplicable.
  3. El jugador conserva la posibilidad de introducir otro código; no se incorpora a la sala.

**Excepciones:**
* **EX-01:** La incorporación falla; el jugador no se muestra como participante confirmado.
  1. El sistema localiza una sala válida, pero falla la incorporación del jugador.
  2. El sistema no muestra al jugador ni al anfitrión una participación no confirmada.
  3. Se informa la falla y se vuelve a consultar el estado de la sala antes de permitir otro intento.

**Reglas de negocio:**
* Solo jugadores registrados ingresan en salas privadas.
* La incorporación debe verificarse nuevamente al confirmarla.
* Recibir una invitación no reserva una plaza; el destinatario de un correo también puede introducir directamente su código, sin responder antes la invitación en CU-014.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.13 CU-013 Invitar amigo a partida privada

* **Nombre:** Invitar amigo a partida privada
* **Autor:** Equipo AtariGO
* **Objetivo:** Invitar a un amigo desde el lobby o la sala, mediante envío interno si está conectado o por correo tanto si está conectado como si no.
* **Descripción:** El anfitrión invita a un amigo desde su sala; también puede comenzar desde la lista de amigos y crear primero la sala. Elige explícitamente envío en la aplicación o por correo: una desconexión del amigo no convierte automáticamente un envío interno en correo.
* **Actor Primario:** Jugador registrado
* **Disparador:** El jugador registrado selecciona la función «Invitar amigo a partida privada».
* **Precondiciones:** El jugador inició sesión y el destinatario es su amigo; para enviar debe ser anfitrión de una sala válida, que puede crear primero si comienza desde el lobby.
* **Postcondiciones:** La invitación queda asociada a la sala y al destinatario; si se eligió correo, se informa también el resultado de su envío.
* **Operación CRUD:** Consultar la cuenta y amistad; crear o actualizar una invitación temporal.
* **Datos de entrada:** Amigo destinatario, sala y canal de envío seleccionado.
* **Datos consultados/creados/modificados/eliminados:** Se consultan amistad y sala; se crea invitación.
* **Resultado esperado:** Invitación asociada a destinatario y sala, con resultado de envío interno o de la solicitud de correo.

**Flujo normal:**
1. El anfitrión abre Invitar amigo desde su sala, o selecciona un amigo en el lobby y crea primero la sala; en este último caso se abre el panel con ese amigo seleccionado, sin enviar todavía.
2. El sistema muestra los amigos conectados para invitar en la aplicación y todos los amigos disponibles para correo, con desplazamiento cuando sea necesario.
3. El anfitrión puede filtrar ambas listas con el mismo buscador, limpiar la búsqueda con la X y elegir el amigo y la forma de envío.
4. El anfitrión confirma el envío. Cerrar el panel antes de confirmar no crea una invitación. [FA-02]
5. El sistema comprueba la amistad, que el jugador sea el anfitrión y que haya una plaza disponible. [FA-01]
6. El sistema crea o recupera la invitación: para enviarla en la aplicación requiere que el amigo esté conectado; por correo, comprueba los límites de envío. [EX-01, EX-02]
7. El sistema informa el resultado. La aceptación del correo para su envío no garantiza que el destinatario lo haya recibido o leído.

**Flujos alternos:**
* **FA-01:** La sala o amistad dejó de estar disponible; no se envía una invitación utilizable.
  1. Al confirmar la invitación, el sistema vuelve a comprobar que la amistad y la sala sigan vigentes.
  2. Si la sala cerró, se ocupó o la relación ya no existe, no crea una invitación utilizable.
  3. El sistema informa al anfitrión la causa y le permite elegir otro amigo o volver a la sala.
* **FA-02:** El anfitrión cierra el panel antes de enviar; no se crea una invitación.
  1. El anfitrión revisa el destinatario o canal y cierra el panel sin pulsar enviar.
  2. El sistema cierra el panel y vuelve a mostrar la sala sin enviar una invitación.
  3. Si la invitación ya fue enviada, cerrar el panel no la cancela; la interfaz actual no expone una acción para cancelar una invitación pendiente.

**Excepciones:**
* **EX-01:** El correo no está disponible, queda limitado o su envío no se confirma.
  1. El servicio devuelve el resultado de disponibilidad, espera o envío no confirmado.
  2. El sistema muestra ese resultado y no afirma que el destinatario recibió o leyó el correo.
  3. El estado de la invitación y el resultado del aviso se interpretan según el resultado informado; no se afirma que un fallo de aviso deshizo la invitación.
* **EX-02:** Se interrumpe la conexión con el servidor o deja de estar disponible la sala.
  1. El sistema no puede confirmar el envío o detecta que la conexión de la sala no está disponible.
  2. Muestra el aviso de desconexión dentro de Invitar amigo y desactiva los botones de invitar en línea y por correo mientras la sala no esté disponible.
  3. No anuncia un envío exitoso sin confirmación; una respuesta perdida no demuestra que la invitación no se haya creado.

**Reglas de negocio:**
* Solo el anfitrión invita a amigos registrados y la invitación queda vinculada a destinatario y sala.
* El envío interno requiere destinatario conectado y su vigencia ordinaria es de dos minutos, sin superar la vida de la sala.
* El correo se solicita explícitamente para amigos conectados o desconectados y la invitación vence junto con la sala; enviarlo más tarde no concede una hora adicional. Se puede entrar aceptando en CU-014 o utilizando el código en CU-012.
* Solo existe una invitación pendiente por sala y destinatario; invitar a otro amigo no elimina la del anterior y una invitación no reserva plaza.
* Las solicitudes de envío por correo se limitan a diez por hora por cuenta del anfitrión, compartidas entre sus salas, y a una cada sesenta segundos para la misma combinación de anfitrión, sala y destinatario. El límite corresponde a solicitudes, no a correos entregados, y crear otra sala no reinicia el límite por cuenta.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.14 CU-014 Responder invitación a partida privada

* **Nombre:** Responder invitación a partida privada
* **Autor:** Equipo AtariGO
* **Objetivo:** Aceptar o rechazar una invitación recibida.
* **Descripción:** El destinatario consulta sus invitaciones y el tiempo restante de las pendientes, selecciona una de ellas y la acepta o rechaza. Al aceptar, el sistema comprueba de nuevo la amistad y la disponibilidad de la sala antes de incorporarlo y abrir la sala.
* **Actor Primario:** Jugador registrado
* **Disparador:** El jugador registrado selecciona la función «Responder invitación a partida privada».
* **Precondiciones:** El jugador inició sesión; para responder necesita seleccionar una invitación pendiente y vigente.
* **Postcondiciones:** La invitación cambia de estado; si se acepta, el jugador entra a la sala.
* **Operación CRUD:** Consultar la amistad y actualizar la invitación y los participantes de la sala.
* **Datos de entrada:** Invitación y decisión.
* **Datos consultados/creados/modificados/eliminados:** Se consulta invitación y sala; se actualizan estado y participantes.
* **Resultado esperado:** La invitación cambia de estado; si se acepta, el jugador entra a la sala.

**Flujo normal:**
1. El jugador abre sus invitaciones a salas.
2. El sistema muestra las invitaciones disponibles en la lista, incluidas las resueltas que todavía se conservan.
3. Para cada invitación muestra quién invita, la sala y su estado; si está pendiente, también cuánto falta para vencer. La lista puede estar vacía.
4. El jugador selecciona una invitación pendiente y pulsa Aceptar o Rechazar; los botones permanecen desactivados hasta seleccionar una que permita responder. [FA-01]
5. El sistema comprueba que sea el destinatario y que la invitación, la amistad y la sala permitan la acción. [FA-02]
6. El sistema guarda la respuesta y, si fue aceptada y hay lugar, incorpora al jugador a la sala. [EX-01]
7. El sistema actualiza la invitación, comunica el resultado al anfitrión y abre la sala para el jugador cuando corresponde.

**Flujos alternos:**
* **FA-01:** Se rechaza; la invitación se cierra sin entrar a la sala.
  1. El destinatario selecciona rechazar la invitación recibida.
  2. El sistema registra la respuesta y deja la invitación fuera de las pendientes.
  3. El sistema informa el resultado sin incorporar al jugador a la sala.
* **FA-02:** La invitación no está disponible, la amistad cambió o no puede entrarse a la sala; no se incorpora al jugador.
  1. Al aceptar se comprueba que la invitación y la sala sigan disponibles y la amistad sea vigente.
  2. Una invitación vencida o no disponible, una sala llena o cerrada o una condición incompatible impiden el ingreso. Si otro invitado ocupó primero la plaza, no se incorpora al segundo.
  3. El sistema informa el resultado y actualiza las invitaciones sin abrir una incorporación no confirmada.

**Excepciones:**
* **EX-01:** Falla el registro o ingreso; el sistema no confirma una incorporación incompleta.
  1. La respuesta o la incorporación falla antes de confirmarse por completo.
  2. El sistema no presenta al jugador como integrante de la sala sin haber confirmado su ingreso.
  3. Se informa el error y se consulta el estado actual de invitación y sala para evitar una entrada duplicada.

**Reglas de negocio:**
* Solo el destinatario responde a su invitación.
* Aceptar requiere una plaza disponible en la sala.
* Los estados posibles son pendiente, aceptada, rechazada, vencida y no disponible; no se permite cancelar una invitación a sala ya enviada.
* Una invitación interna vence como máximo a los dos minutos y una enviada por correo vence junto con la sala; ambas dejan de permitir el ingreso si la sala ya no está disponible.
* Cuando se ocupa la plaza o se cierra la sala, las otras invitaciones pendientes quedan no disponibles. El sistema resuelve de forma coordinada el ingreso y el cierre, sin reservar plazas por haber enviado una invitación.
* Las invitaciones se conservan en la lista hasta dos minutos después de la hora en que vencían originalmente; aceptarlas, rechazarlas o dejarlas no disponibles no reinicia ese plazo.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.15 CU-015 Abandonar sala privada

* **Nombre:** Abandonar sala privada
* **Autor:** Equipo AtariGO
* **Objetivo:** Salir de una sala antes de que empiece la partida.
* **Descripción:** El jugador sale de la sala antes de iniciar la partida, sin una confirmación adicional. Si es el anfitrión, se cierra la sala y se avisa al otro participante; si no, su plaza queda libre. Tras completar la salida, vuelve al lobby.
* **Actor Primario:** Jugador registrado
* **Disparador:** El jugador registrado selecciona la función «Abandonar sala privada».
* **Precondiciones:** El jugador participa en una sala en espera.
* **Postcondiciones:** Si sale el anfitrión se cierra la sala; si sale el otro participante, la sala queda en espera.
* **Operación CRUD:** Actualizar los participantes o cerrar la sala temporal y dejar sin efecto sus invitaciones.
* **Datos de entrada:** Sala actual y solicitud de salida.
* **Datos consultados/creados/modificados/eliminados:** Se actualizan participantes y estado de sala.
* **Resultado esperado:** Si sale el anfitrión se cierra la sala; si sale el otro participante, la sala queda en espera.

**Flujo normal:**
1. El jugador selecciona salir de la sala privada; no se pide una confirmación adicional.
2. El sistema comprueba que pertenezca a la sala y si la partida está en espera, en preparación o ya inició. [FA-01, FA-02, FA-03]
3. Si sale el anfitrión, el sistema cierra la sala, avisa al otro participante y lo devuelve al lobby; si sale el otro participante, libera su plaza y el anfitrión permanece en la sala.
4. El sistema confirma la salida y devuelve al jugador al lobby. [EX-01]

**Flujos alternos:**
* **FA-01:** La sala ya no existe; el jugador puede volver al lobby.
  1. El jugador solicita salir y el sistema informa que la sala no existe.
  2. El sistema trata ese resultado como compatible con haber salido, sin intentar recrear la sala.
  3. El sistema vuelve al lobby.
* **FA-02:** La salida coincide con la preparación o inicio de la partida.
  1. El sistema comprueba la fase real del intento de inicio.
  2. Según esa fase, registra la salida e interrumpe la preparación o responde que el inicio ya está en curso.
  3. El sistema refleja el resultado recibido; no trata una partida ya iniciada como una salida ordinaria de sala.
* **FA-03:** Se cumple la hora de vigencia de la sala en espera.
  1. El sistema cierra la sala por vencimiento e invalida las invitaciones pendientes.
  2. El anfitrión y el otro participante, si lo hay, reciben «La sala privada venció. Volviste al lobby.» en español, inglés o alemán según su idioma.
  3. Ambos vuelven al lobby al recibir el aviso; el vencimiento de la sala en espera no termina una partida ya iniciada.

**Excepciones:**
* **EX-01:** No puede confirmarse la salida; se informa el problema antes de darla por completada.
  1. La solicitud falla o no obtiene una respuesta válida.
  2. El sistema muestra el error y no afirma que la salida se haya completado.
  3. La respuesta perdida no determina por sí sola el estado de la sala; el sistema intenta recuperar la información de la sala cuando la conexión lo permite.

**Reglas de negocio:**
* La salida confirmada del anfitrión cierra la sala; la del otro participante libera su lugar.
* El botón envía la salida sin un diálogo previo de confirmación; las salidas durante un inicio se resuelven según su fase.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.16 CU-016 Iniciar partida privada

* **Nombre:** Iniciar partida privada
* **Autor:** Equipo AtariGO
* **Objetivo:** Permitir que el anfitrión inicie la partida al pulsar «Empezar».
* **Descripción:** El anfitrión pulsa Empezar cuando hay dos participantes. El sistema comprueba la configuración, la disponibilidad de ambos y las restricciones de sus cuentas antes de iniciar la partida y abrir los tableros.
* **Actor Primario:** Jugador registrado
* **Disparador:** El jugador registrado selecciona la función «Iniciar partida privada».
* **Precondiciones:** La sala muestra su configuración actual, está vigente y en espera, tiene dos jugadores y el actor es el anfitrión.
* **Postcondiciones:** Se crea la partida y ambos participantes acceden al tablero.
* **Operación CRUD:** Crear y actualizar $(C/U)$
* **Datos de entrada:** Sala actual y meta de capturas confirmada.
* **Datos consultados/creados/modificados/eliminados:** Se crea la partida y se actualiza el estado de sala.
* **Resultado esperado:** Se crea la partida y ambos participantes acceden al tablero.

**Flujo normal:**
1. El anfitrión revisa que haya un rival y confirma la meta de capturas.
2. El anfitrión pulsa Empezar.
3. El sistema comprueba que la sala siga vigente, que haya dos participantes habilitados y que la configuración esté confirmada. [FA-01]
4. El sistema prepara automáticamente el ingreso de ambos participantes; no les pide otra aceptación. [FA-01]
5. El sistema crea la partida con los participantes y la configuración de la sala. [EX-01]
6. El sistema comunica el inicio a ambos jugadores y abre sus tableros; permite jugar cuando dispone del estado de la partida.

**Flujos alternos:**
* **FA-01:** Falta un participante, hay una restricción o no se confirma la configuración o preparación.
  1. El sistema detecta que el inicio aún no cumple las condiciones requeridas.
  2. No se anuncia una partida iniciada sin confirmación; se recupera el estado vigente de la sala.
  3. Si la configuración cambió o quedó sin confirmar, el anfitrión revisa el estado y puede necesitar pulsar Empezar nuevamente.

**Excepciones:**
* **EX-01:** No se puede crear o confirmar la partida; ambos jugadores permanecen informados del estado de la sala.
  1. El sistema no puede crear la partida o comunicar un inicio confirmado a ambos participantes.
  2. El sistema no abre un tablero con estado incompleto ni marca la sala como iniciada sin confirmación.
  3. Los dos jugadores ven el estado real de la sala y pueden intentar de nuevo cuando se restablezca el servicio.

**Reglas de negocio:**
* Solo el anfitrión inicia una partida privada y debe haber exactamente dos participantes.
* La partida utiliza la configuración confirmada, con meta de 1, 3 o 5 capturas.
* La preparación del ingreso es automática y no requiere otro botón de aceptación de los jugadores.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.17 CU-017 Participar en partida pública

* **Nombre:** Participar en partida pública
* **Autor:** Equipo AtariGO
* **Objetivo:** Entrar en una cola por orden de llegada para jugar una partida pública.
* **Descripción:** El jugador entra en la cola pública por orden de llegada, espera un rival y participa en la cuenta regresiva hasta que el sistema confirme el inicio de la partida.
* **Actor Primario:** Jugador
* **Disparador:** El jugador selecciona la función «Participar en partida pública».
* **Precondiciones:** El jugador registrado o invitado está en su lobby y puede buscar rival.
* **Postcondiciones:** Se inicia una partida pública o el jugador regresa al lobby al cancelar.
* **Operación CRUD:** Crear y actualizar $(C/U)$
* **Datos de entrada:** Solicitud de búsqueda y, cuando corresponde, cancelación; la preparación de entrada es automática.
* **Datos consultados/creados/modificados/eliminados:** Se gestiona la cola y, al emparejar, se crea partida.
* **Resultado esperado:** Se inicia una partida pública o el jugador regresa al lobby al cancelar.

**Flujo normal:**
1. El jugador selecciona Jugar multijugador.
2. El sistema comprueba que no tenga otra búsqueda incompatible y lo incorpora a la cola por orden de llegada.
3. El sistema muestra su avatar y el reloj de arena animado mientras busca rival, y permite cancelar; para invitados utiliza el icono genérico. [FA-01]
4. Al encontrar un rival, el sistema forma la pareja e inicia una cuenta regresiva de diez segundos.
5. El reloj de arena se sustituye por el avatar del rival; para invitados se conserva el icono genérico. [FA-02]
6. El sistema prepara el ingreso de ambos y confirma el inicio de la partida. [EX-01]
7. El sistema retira a ambos de la cola y abre sus tableros.

**Flujos alternos:**
* **FA-01:** El jugador cancela durante la espera; sale de la cola y vuelve al lobby.
  1. Mientras espera un rival, el jugador selecciona cancelar la búsqueda.
  2. El sistema lo retira de la cola y confirma la cancelación.
  3. El sistema devuelve al jugador a su lobby sin crear una partida.
* **FA-02:** El rival cancela durante la cuenta regresiva; el jugador que permaneció vuelve al frente de la cola.
  1. Durante la cuenta regresiva, uno de los jugadores cancela el emparejamiento.
  2. El sistema anula esa pareja y retira al jugador que canceló.
  3. El jugador que permaneció vuelve al frente de la cola y la interfaz le muestra que sigue esperando un rival.

**Excepciones:**
* **EX-01:** Falla el emparejamiento o el inicio; se informa y se recupera un estado de cola coherente.
  1. Falla la asignación de pareja o la creación de la partida.
  2. El sistema descarta el emparejamiento incompleto y recupera una posición coherente de los jugadores en la cola.
  3. El sistema informa el problema sin abrir tableros que no correspondan a una partida confirmada.

**Reglas de negocio:**
* Pueden participar registrados e invitados.
* La cola usa orden de llegada, sin clasificación por victorias.
* La partida pública utiliza meta de una captura, turnos de treinta segundos y sin límite general de duración; la cuenta regresiva de emparejamiento dura diez segundos.
* La cancelación del rival durante la cuenta regresiva conserva prioridad para quien espera.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.18 CU-018 Consultar estado de partida

* **Nombre:** Consultar estado de partida
* **Autor:** Equipo AtariGO
* **Objetivo:** Ver tablero, turno y estado de una partida propia.
* **Descripción:** El jugador ve el tablero, turno, capturas, tiempo restante y resultado de su partida. El sistema actualiza esta información automáticamente y avisa cuando hay problemas de conexión.
* **Actor Primario:** Jugador
* **Disparador:** El jugador accede al tablero o cambia el estado de su partida.
* **Precondiciones:** El jugador participa en una partida reconocida por el sistema.
* **Postcondiciones:** Se muestra el estado actual sin modificar la partida.
* **Operación CRUD:** Leer (R)
* **Datos de entrada:** Partida actual.
* **Datos consultados/creados/modificados/eliminados:** Se consulta tablero, turno, reloj y estado.
* **Resultado esperado:** Se muestra el estado actual sin modificar la partida.

**Flujo normal:**
1. El jugador accede al tablero de su partida.
2. El sistema comprueba que sea uno de los participantes autorizados.
3. El sistema muestra el tablero, los colores, el turno, las capturas y el tiempo restante; permite jugar cuando esa información está disponible. [EX-01]
4. El sistema actualiza automáticamente el tablero, el turno y el reloj a medida que cambia la partida. [FA-02]
5. Si se pierde la conexión, el sistema informa el intento de recuperación. [EX-01]
6. Cuando la partida termina o se cancela, el sistema muestra el resultado y el aviso correspondientes. [FA-01, FA-03]

**Flujos alternos:**
* **FA-01:** La partida terminó; se muestra su resultado inmediato.
  1. El sistema informa que la partida consultada ya terminó.
  2. El sistema sustituye el estado de juego activo por el resultado confirmado.
  3. El jugador puede revisar el resultado sin realizar nuevas jugadas.
* **FA-02:** Vence el turno sin que el jugador coloque una ficha.
  1. El sistema incrementa los vencimientos acumulados de ese jugador dentro de la partida.
  2. En el primer y segundo vencimiento de ese jugador cede el turno al rival; colocar una ficha posteriormente no reinicia el contador.
  3. En su tercer vencimiento acumulado pierde la partida y gana el rival. Ambos jugadores reciben el resultado y el aviso del límite de turnos vencidos en español, inglés o alemán, según el idioma seleccionado.
* **FA-03:** La partida interrumpida fue cancelada tras reiniciarse el servidor.
  1. Al recuperar la comunicación, el sistema informa que la partida fue cancelada y no puede continuar.
  2. El sistema muestra el aviso correspondiente sin atribuir una victoria por esa cancelación.
  3. El jugador vuelve al lobby; no se permite continuar jugando con el tablero que se veía antes del corte.

**Excepciones:**
* **EX-01:** Se pierde la conexión; se muestra el estado de recuperación y se aplica CU-022.
  1. La conexión se interrumpe y el sistema deja de recibir cambios fiables del tablero.
  2. El sistema indica que intenta recuperar el estado y evita presentar como definitivo un tablero desactualizado.
  3. Se aplica el plazo y el procedimiento de reincorporación de CU-022.

**Reglas de negocio:**
* Solo los participantes autorizados pueden consultar el tablero; el sistema determina el turno y el resultado.
* El tablero se actualiza automáticamente; el sistema controla el reloj y finaliza la partida al tercer vencimiento acumulado de un mismo jugador, con victoria del rival.
* Cada jugador comienza con cero vencimientos en cada partida; colocar fichas o recuperar la conexión no reinicia ese conteo. El tiempo pausado por reconexión no consume turnos.
* Solo cuando dos invitados tienen el mismo nombre sin distinguir mayúsculas, el tablero añade «(tú)» y «(rival)» en el idioma seleccionado; los nombres de registrados se muestran como antes.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.19 CU-019 Realizar jugada

* **Nombre:** Realizar jugada
* **Autor:** Equipo AtariGO
* **Objetivo:** Colocar una ficha válida y comunicar el nuevo estado a ambos jugadores.
* **Descripción:** El jugador selecciona una intersección durante su turno; el sistema valida y registra la jugada y comunica el tablero, las capturas y el resultado actualizado.
* **Actor Primario:** Jugador
* **Disparador:** El jugador selecciona la función «Realizar jugada».
* **Precondiciones:** La partida está activa, el tablero está actualizado, es el turno del jugador y no hay otra jugada pendiente de confirmación.
* **Postcondiciones:** La jugada se registra, el turno avanza o la partida termina por captura u otra condición.
* **Operación CRUD:** Crear y actualizar $(C/U)$
* **Datos de entrada:** Fila y columna de la intersección elegida.
* **Datos consultados/creados/modificados/eliminados:** Se registra la jugada y se actualizan el tablero, las capturas, el turno y, cuando corresponde, el resultado.
* **Resultado esperado:** La jugada se registra, el turno avanza o la partida termina por captura u otra condición.

**Flujo normal:**
1. El sistema muestra el tablero e indica a quién corresponde jugar.
2. El jugador selecciona una intersección para colocar su ficha.
3. El sistema comprueba el tiempo restante, que la partida siga activa y que sea el turno del jugador. [FA-01, FA-02]
4. El sistema verifica que la posición y la jugada cumplan las reglas de Atari Go. [FA-01]
5. El sistema registra la ficha y resuelve las capturas. [EX-01]
6. El sistema muestra a ambos jugadores el tablero y turno actualizados; si se cumple una condición de finalización, muestra el resultado.

**Flujos alternos:**
* **FA-01:** La jugada no es válida o el turno cambió; el sistema la rechaza y muestra el estado vigente.
  1. El sistema detecta que no es el turno del jugador, la posición está ocupada o la jugada incumple una regla.
  2. Rechaza la jugada sin guardar un movimiento; el reloj puede haber avanzado el turno o terminado la partida de forma independiente.
  3. El sistema muestra la causa y recupera el estado vigente; si la partida sigue activa y vuelve a corresponderle jugar, el jugador puede elegir otra intersección, y si terminó se muestra el resultado.
* **FA-02:** La jugada llega cuando ya venció el turno.
  1. Antes de admitirla, el sistema actualiza el reloj y contabiliza el vencimiento del jugador correspondiente.
  2. Si ya cambió el turno, no registra la ficha fuera de tiempo. Si ese jugador acumuló tres vencimientos, termina la partida con victoria del rival.
  3. El sistema muestra el estado y el aviso confirmados; la jugada rechazada no impide aplicar la resolución del reloj descrita en CU-018.

**Excepciones:**
* **EX-01:** Se interrumpe la confirmación; el sistema recupera el resultado sin duplicar la jugada.
  1. El sistema pierde la confirmación después de intentar colocar una ficha.
  2. El sistema comprueba si la jugada se aplicó antes de permitir otro intento.
  3. Si la jugada ya se aplicó, muestra ese resultado; si no, permite volver a intentarla sin duplicar el movimiento.

**Reglas de negocio:**
* El sistema decide validez y resultado.
* No se modifica el tablero confirmado por una jugada rechazada.
* Los vencimientos son acumulados por jugador dentro de la misma partida; colocar una ficha no borra los anteriores. El tercero produce derrota aunque los vencimientos no sean consecutivos.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.20 CU-020 Enviar mensaje de partida

* **Nombre:** Enviar mensaje de partida
* **Autor:** Equipo AtariGO
* **Objetivo:** Enviar mensajes permitidos al chat de la sesión de partida.
* **Descripción:** El jugador registrado escribe en el chat de su partida. El sistema comprueba los permisos, el contenido, la longitud y el intervalo entre mensajes antes de mostrarlos. Conserva un historial temporal y no censura palabras automáticamente.
* **Actor Primario:** Jugador registrado
* **Disparador:** El jugador registrado selecciona la función «Enviar mensaje de partida».
* **Precondiciones:** El jugador registrado participa en una partida y no tiene silenciamiento activo.
* **Postcondiciones:** El mensaje admitido se incorpora al historial temporal y se publica para los participantes conectados.
* **Operación CRUD:** Consultar las sanciones y añadir mensajes al historial temporal; el chat no se guarda como historial permanente.
* **Datos de entrada:** Texto del mensaje.
* **Datos consultados/creados/modificados/eliminados:** Se consultan sanciones de chat; se crea el mensaje y se actualiza un historial temporal de hasta cien mensajes.
* **Resultado esperado:** El mensaje aceptado se muestra a los participantes conectados, sin confirmar su lectura.

**Flujo normal:**
1. El jugador registrado utiliza el chat del tablero mientras mantiene conexión con la partida.
2. El jugador escribe un mensaje y pulsa Enviar.
3. El sistema comprueba que el jugador tenga permiso para escribir, no esté silenciado y que el texto no esté vacío ni supere cien caracteres. [FA-01]
4. El sistema verifica que hayan transcurrido dos segundos desde el último mensaje aceptado de ese jugador. [FA-02]
5. El sistema incorpora el mensaje al chat con el nombre del remitente y la hora, y lo muestra a los participantes conectados. [EX-01]
6. Al superar cien mensajes, elimina inmediatamente el más antiguo de la vista, sin esperar otra actualización de la partida.
7. Si se recupera la conexión, el sistema puede volver a mostrar el historial temporal disponible.

**Flujos alternos:**
* **FA-01:** El jugador está silenciado o el mensaje es inválido; se rechaza el envío y se informa la causa.
  1. Antes de entregar el mensaje, el sistema comprueba si el remitente está silenciado o el texto incumple las condiciones del chat.
  2. Si no puede enviarse, informa la causa y no crea ni entrega un mensaje al rival.
  3. El jugador permanece en la partida; puede corregir un texto inválido cuando tenga permiso para escribir.
* **FA-02:** El jugador intenta enviar antes de cumplir el intervalo entre mensajes.
  1. El sistema detecta que aún no transcurrieron dos segundos desde el último mensaje aceptado de ese jugador.
  2. Rechaza el nuevo mensaje e informa el límite de envío, sin publicarlo al rival ni aplicar una sanción de silenciamiento.
  3. El jugador puede volver a enviar después de cumplir el intervalo; el límite se aplica individualmente y no impide al rival enviar su propio mensaje.

**Excepciones:**
* **EX-01:** No puede confirmarse el envío o se rechaza el mensaje; se informa al jugador.
  1. El mensaje no puede enviarse por un problema de comunicación o porque incumple una condición del chat.
  2. Muestra el error de transmisión o la causa de rechazo; un mensaje no enviado puede conservarse para corregirlo o reintentar.
  3. El sistema no confirma la lectura ni reenvía automáticamente un mensaje cuya entrega no pudo comprobarse.

**Reglas de negocio:**
* Solo un registrado participante sin silenciamiento puede enviar; el invitado no envía mensajes.
* El mensaje admite hasta cien caracteres. El historial temporal y la vista del chat conservan como máximo cien mensajes; al llegar uno nuevo que supera el límite se elimina el más antiguo. El chat no se guarda de forma permanente.
* Cada jugador puede enviar un mensaje aceptado cada dos segundos; los intentos anticipados se rechazan y no constituyen una sanción de silenciamiento.
* El flujo actual no sustituye palabras por asteriscos; durante el silenciamiento se puede continuar la partida, pero no enviar chat.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.21 CU-021 Abandonar partida

* **Nombre:** Abandonar partida
* **Autor:** Equipo AtariGO
* **Objetivo:** Salir voluntariamente de una partida en curso.
* **Descripción:** El jugador puede rendirse o solicitar salir del tablero. Si la partida sigue activa, el sistema pide confirmar la rendición y espera el resultado; si ya terminó o la conexión falló de forma permanente, utiliza la salida correspondiente sin otra rendición.
* **Actor Primario:** Jugador
* **Disparador:** El jugador selecciona la función «Abandonar partida».
* **Precondiciones:** El jugador participa en una partida activa.
* **Postcondiciones:** La rendición confirmada termina la partida con victoria del rival; el regreso al lobby depende de si se eligió rendirse o salir del tablero.
* **Operación CRUD:** Actualizar (U)
* **Datos de entrada:** Confirmación de salida.
* **Datos consultados/creados/modificados/eliminados:** Se actualizan participación, partida y resultado.
* **Resultado esperado:** Rendición confirmada y resultado correspondiente, o salida del tablero según el estado ya existente de la partida.

**Flujo normal:**
1. El jugador selecciona Rendirse o salir del tablero.
2. Si la partida sigue activa y puede rendirse, el sistema explica la consecuencia y solicita confirmación. [FA-01]
3. El jugador confirma la rendición.
4. El sistema comprueba su participación y el estado de la partida, y registra la victoria del rival. [EX-01]
5. El sistema comunica el resultado a ambos jugadores.
6. Si eligió Rendirse, el jugador vuelve al lobby al cerrar el aviso del resultado; si eligió salir, vuelve después de confirmarse la rendición. Una partida ya terminada se abandona sin registrar otra rendición.

**Flujos alternos:**
* **FA-01:** El jugador cancela; continúa en la partida.
  1. Cuando se muestra la consecuencia de abandonar, el jugador selecciona continuar jugando.
  2. El sistema cierra la confirmación sin registrar la rendición.
  3. La partida conserva su estado y el jugador permanece en el tablero.

**Excepciones:**
* **EX-01:** No puede confirmarse la salida; se muestra el estado recuperado de la partida.
  1. La solicitud de abandono pierde la respuesta o el servidor no puede confirmarla.
  2. El sistema consulta el estado real de la partida antes de volver al lobby o mostrar un resultado.
  3. El sistema muestra si la partida sigue activa o terminó y evita registrar un segundo abandono.

**Reglas de negocio:**
* Registrados e invitados pueden rendirse; la salida de una partida ya terminada no envía otra rendición.
* El abandono voluntario no es una categoría de reporte; rendirse y salir del tablero pueden volver al lobby en momentos distintos.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.22 CU-022 Reincorporarse a partida

* **Nombre:** Reincorporarse a partida
* **Autor:** Equipo AtariGO
* **Objetivo:** Recuperar una partida tras una desconexión dentro del plazo de gracia.
* **Descripción:** Tras perder la conexión de una partida iniciada, el sistema intenta recuperarla automáticamente o mediante Reintentar. El sistema concede treinta segundos de gracia, conserva el tiempo restante del turno y resuelve la finalización según la presencia de ambos participantes.
* **Actor Primario:** Jugador
* **Disparador:** Se interrumpe la conexión de partida, comienza un reintento automático o el jugador pulsa Reintentar.
* **Precondiciones:** El jugador conserva abierta la aplicación con la partida iniciada y un acceso válido; la partida aún permite su reincorporación.
* **Postcondiciones:** Se recupera el estado y continúa la partida cuando corresponde, o el sistema confirma victoria rival o cancelación según los plazos y conexiones.
* **Operación CRUD:** Leer y actualizar $(R/U)$
* **Datos de entrada:** Cuenta o acceso de invitado y partida que se estaba jugando.
* **Datos consultados/creados/modificados/eliminados:** Se consulta partida y se actualiza conexión o resultado.
* **Resultado esperado:** Partida recuperada con su tiempo de turno conservado o resolución confirmada de los plazos de desconexión.

**Flujo normal:**
1. El sistema detecta que un participante perdió la conexión durante la partida.
2. El sistema concede treinta segundos para volver y pausa la partida, conservando el tiempo restante del turno.
3. El rival recibe el aviso y el plazo de reconexión.
4. La aplicación intenta reconectarse automáticamente; el jugador también puede pulsar Reintentar. [FA-01]
5. El sistema comprueba que pueda volver a la misma partida y que siga dentro del plazo. [FA-02]
6. El sistema recupera el tablero, el turno, el tiempo restante y el resultado de las acciones que estaban pendientes de confirmación. [EX-01]
7. Si ambos están conectados, la partida continúa desde el estado conservado, incluidos los turnos vencidos acumulados. Si el otro sigue desconectado, permanece pausada.

**Flujos alternos:**
* **FA-01:** Vence la gracia; el resultado depende de quién permanece conectado.
  1. El sistema comprueba los plazos y la presencia real de ambos participantes.
  2. Si uno agotó su gracia y el rival está conectado, declara la victoria del rival; si ambos agotaron sus plazos, cancela sin ganador.
  3. El sistema muestra el resultado confirmado; la desconexión no produce una derrota inmediata.
* **FA-02:** La partida ya terminó o fue cancelada, incluso por un reinicio del servidor.
  1. Al recuperar la comunicación, el sistema muestra la resolución de la partida o informa que no puede reanudarse.
  2. El sistema muestra el resultado o aviso confirmado; una cancelación por reinicio no concede una victoria.
  3. El jugador vuelve al lobby conforme al aviso, sin habilitar un tablero activo ni comenzar otra partida automáticamente.

**Excepciones:**
* **EX-01:** No puede restablecerse la sesión; se informa el estado real de la partida.
  1. El jugador vuelve, pero la sesión o el estado de la partida no puede recuperarse con seguridad.
  2. El sistema informa que la reincorporación no quedó confirmada y no abre un tablero activo inventado.
  3. Consulta el estado real cuando la conexión lo permita y muestra si el plazo continúa o si ya existe un resultado.

**Reglas de negocio:**
* La gracia es de treinta segundos; recuperar la conexión conserva el tiempo restante del turno y una desconexión posterior puede iniciar una nueva gracia.
* La pausa de recuperación no cuenta como turno vencido; la reincorporación conserva los vencimientos acumulados por ambos jugadores dentro de la partida.
* Vencer el plazo con rival conectado concede la victoria a ese rival; si ambos agotan su gracia, se cancela sin ganador. La reincorporación se realiza desde la aplicación que conservaba la partida; no permite elegir una partida anterior después de cerrar y volver a abrir la aplicación.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.23 CU-023 Consultar historial de partidas

* **Nombre:** Consultar historial de partidas
* **Autor:** Equipo AtariGO
* **Objetivo:** Ver un resumen de las últimas veinte partidas propias.
* **Descripción:** El jugador registrado consulta un resumen de sus veinte partidas más recientes con rival, resultado y color de las fichas, sin reconstruir la secuencia de jugadas.
* **Actor Primario:** Jugador registrado
* **Disparador:** El jugador registrado selecciona la función «Consultar historial de partidas».
* **Precondiciones:** El jugador inició sesión.
* **Postcondiciones:** Se muestran hasta veinte partidas sin alterar datos.
* **Operación CRUD:** Leer (R)
* **Datos de entrada:** Solicitud de historial.
* **Datos consultados/creados/modificados/eliminados:** Se consultan partidas y participantes registrados.
* **Resultado esperado:** Se muestran hasta veinte partidas sin alterar datos.

**Flujo normal:**
1. El jugador abre Historial de partidas.
2. El sistema consulta las partidas de su cuenta y obtiene las veinte más recientes. [EX-01]
3. El sistema las ordena desde la más reciente por su fecha de inicio o incorporación; en caso de empate, muestra primero la registrada más recientemente.
4. El sistema muestra rival, estado, resultado y colores, sin convertir resultados pendientes o cancelaciones en derrotas. [FA-01]
5. El jugador revisa los resúmenes y puede volver al lobby sin modificar las partidas.

**Flujos alternos:**
* **FA-01:** No existen partidas registradas; se muestra un estado vacío.
  1. El sistema consulta la cuenta correctamente y confirma que no tiene partidas registradas.
  2. El sistema muestra un historial vacío y explica que aún no hay resultados para listar.
  3. El jugador puede volver al lobby; no se generan partidas ficticias.

**Excepciones:**
* **EX-01:** Falla la consulta; se informa sin presentar resultados incompletos como definitivos.
  1. La consulta de las últimas veinte partidas falla o llega incompleta.
  2. El sistema informa que el historial no está disponible y evita presentar una lista parcial como definitiva.
  3. El jugador permanece en la sección y puede solicitarla nuevamente.

**Reglas de negocio:**
* Solo el jugador registrado consulta su historial.
* Se muestran las últimas veinte partidas.
* Esta vista no reproduce las jugadas.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.24 CU-024 Consultar marcadores

* **Nombre:** Consultar marcadores
* **Autor:** Equipo AtariGO
* **Objetivo:** Ver la clasificación de jugadores a partir de resultados registrados.
* **Descripción:** El lobby registrado carga automáticamente la clasificación y permite actualizarla. El sistema cuenta victorias de partidas completadas de cuentas activas, ordena por victorias y nombre y devuelve hasta diez entradas con nombre, victorias y avatar.
* **Actor Primario:** Jugador registrado
* **Disparador:** Se inicializa el lobby registrado o el jugador selecciona actualizar marcadores.
* **Precondiciones:** El jugador inició sesión.
* **Postcondiciones:** Se muestra el marcador vigente sin alterar resultados.
* **Operación CRUD:** Leer (R)
* **Datos de entrada:** Solicitud de clasificación.
* **Datos consultados/creados/modificados/eliminados:** Se consultan resultados y posiciones.
* **Resultado esperado:** Se muestra el marcador vigente sin alterar resultados.

**Flujo normal:**
1. Al entrar al lobby registrado, el jugador ve la clasificación; también puede pulsar Actualizar para consultarla nuevamente.
2. El sistema consulta las victorias de partidas completadas de jugadores registrados con cuenta activa.
3. El sistema ordena a los jugadores por victorias descendentes y, en empate, por nombre; excluye las cuentas sin victorias que cumplan los criterios.
4. El sistema muestra hasta diez jugadores con su nombre, victorias y avatar, o indica que no hay resultados. [FA-01, EX-01]
5. El jugador consulta la clasificación o la actualiza desde el lobby, sin abrir otra pantalla.

**Flujos alternos:**
* **FA-01:** No hay resultados suficientes; se muestra un marcador vacío.
  1. El sistema no encuentra resultados suficientes para formar una clasificación.
  2. El sistema muestra un marcador vacío con una explicación y sin asignar posiciones ficticias.
  3. El jugador puede volver más tarde para consultar la lista actualizada.

**Excepciones:**
* **EX-01:** Falla la consulta; se informa sin presentar una clasificación anterior como recién actualizada.
  1. El sistema o la conexión no pueden completar la consulta.
  2. El sistema limpia las entradas y muestra el mensaje de error correspondiente.
  3. El jugador puede solicitar otra actualización cuando el servicio esté disponible.

**Reglas de negocio:**
* La clasificación cuenta victorias confirmadas en partidas completadas de cuentas registradas activas.
* Se muestran hasta diez jugadores, por victorias descendentes y nombre como desempate; una cuenta sin victorias elegibles no aparece.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.25 CU-025 Reportar jugador

* **Nombre:** Reportar jugador
* **Autor:** Equipo AtariGO
* **Objetivo:** Reportar una vez por partida al rival registrado en una categoría.
* **Descripción:** El jugador registrado reporta al rival de la partida desde el tablero, con categoría y descripción opcional. El sistema identifica al rival a partir de la participación, evita duplicados y cuenta denunciantes distintos por categoría para crear la sanción temporal que corresponda.
* **Actor Primario:** Jugador registrado
* **Disparador:** El jugador registrado selecciona la función «Reportar jugador».
* **Precondiciones:** Ambos participantes son registrados y comparten una partida reconocida por el sistema.
* **Postcondiciones:** El reporte queda registrado y puede activar una sanción automática.
* **Operación CRUD:** Consultar la participación, reportes y sanciones; crear el reporte y, cuando corresponde, una sanción $(R/C)$.
* **Datos de entrada:** Categoría y descripción opcional de hasta 200 caracteres; el reporte corresponde al rival de la partida actual.
* **Datos consultados/creados/modificados/eliminados:** Se consulta la participación y los reportes previos, se crea el reporte y se aplica una sanción si se cumple el límite correspondiente.
* **Resultado esperado:** El reporte queda registrado y puede activar una sanción automática.

**Flujo normal:**
1. El jugador abre Reportar jugador desde el tablero de su partida.
2. El sistema muestra al rival y las categorías chat, inactividad y manipulación; permite una descripción opcional de hasta 200 caracteres.
3. El jugador elige la categoría y confirma el reporte. [FA-01]
4. El sistema comprueba que ambos sean registrados, compartan la partida y que el denunciante no haya reportado ya en ella. Para chat, verifica además que el rival no esté silenciado. [FA-02]
5. El sistema guarda el reporte y cuenta los denunciantes distintos del rival en esa categoría durante los últimos treinta días, considerando solo los reportes posteriores al que activó la última sanción de esa categoría. [EX-01]
6. Al reunir tres denunciantes distintos en ese grupo, aplica veinticuatro horas de silenciamiento por chat o suspensión por inactividad o manipulación; no interrumpe la partida ni acorta una sanción activa del mismo tipo que termine más tarde.
7. El sistema confirma el reporte; si ya existía uno del jugador en esa partida, impide duplicarlo.

**Flujos alternos:**
* **FA-01:** El jugador cancela; no se crea reporte.
  1. Antes de confirmar el reporte, el jugador cierra el formulario o selecciona cancelar.
  2. El sistema descarta la categoría y el motivo capturados en la vista.
  3. No se guarda un reporte ni se modifica ningún contador de sanciones.
* **FA-02:** Ya reportó en esa partida, el rival es invitado o está silenciado para la categoría de chat; se rechaza el reporte.
  1. El sistema revisa que ambos participantes sean registrados, que compartan la partida y que el remitente no haya reportado antes en ella.
  2. Si el rival es invitado, ya existe un reporte del remitente o el rival está silenciado para la categoría de chat, rechaza la solicitud.
  3. El sistema explica la condición aplicable, no duplica reportes y deja al jugador en la partida.

**Excepciones:**
* **EX-01:** Falla el registro o la sanción; el sistema no confirma un resultado que no pueda verificar.
  1. Falla la escritura del reporte o la aplicación de una sanción al alcanzar el umbral.
  2. El sistema no afirma que se registró o aplicó una acción que no se haya podido comprobar.
  3. Una respuesta perdida no demuestra que el reporte no se guardó; al reintentar, el sistema puede informar que ya existe sin crear un duplicado.

**Reglas de negocio:**
* Solo registrados reportan o son reportados; máximo un reporte al rival por partida.
* Las categorías se cuentan por separado en ventanas de treinta días.
* Cada grupo requiere tres denunciantes distintos para el mismo jugador y categoría, con reportes dentro de los últimos treinta días y posteriores al reporte que activó la última sanción de esa categoría. No se exigen seis o nueve denunciantes distintos acumulados para las sanciones siguientes.
* Inactividad y manipulación generan suspensión temporal de veinticuatro horas; chat genera silenciamiento de veinticuatro horas. No existe escalamiento a tres o siete días ni bloqueo permanente en este flujo.
* Una nueva sanción no reduce la fecha de fin de otra activa del mismo tipo que termine más tarde.
* El silenciamiento impide nuevos reportes de chat contra el jugador durante su vigencia.
* El abandono voluntario y una desconexión dentro del plazo de gracia no son motivos de reporte.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.26 CU-026 Gestionar idioma y opciones de juego

* **Nombre:** Gestionar idioma y opciones de juego
* **Autor:** Equipo AtariGO
* **Objetivo:** Elegir idioma y demás opciones disponibles.
* **Descripción:** El jugador elige español, inglés o alemán y activa o desactiva música y efectos desde Opciones. Los cambios se aplican a la aplicación en uso, sin guardarse como preferencias de su cuenta. Desde el inicio también puede cambiar únicamente el idioma.
* **Actor Primario:** Jugador
* **Disparador:** El jugador selecciona la función «Gestionar idioma y opciones de juego».
* **Precondiciones:** El jugador puede abrir la configuración.
* **Postcondiciones:** La aplicación utiliza el idioma y las opciones seleccionadas.
* **Operación CRUD:** Consultar y cambiar las opciones de la aplicación en uso, sin guardarlas por cuenta.
* **Datos de entrada:** Idioma y activación de música y efectos; en el selector del inicio, únicamente idioma.
* **Datos consultados/creados/modificados/eliminados:** Se consultan y cambian el idioma y las opciones de audio de la aplicación en uso.
* **Resultado esperado:** Interfaz y audio actualizados; no se garantiza conservar la selección después de cerrar la aplicación.

**Flujo normal:**
1. El jugador abre Opciones desde su lobby.
2. El sistema muestra el idioma y la activación de música y efectos actuales.
3. El jugador modifica las opciones y pulsa Guardar y cerrar.
4. El sistema comprueba que el idioma sea español, inglés o alemán. [FA-01]
5. El sistema aplica el idioma y las opciones de audio sin reiniciar la aplicación y cierra el diálogo; los cambios se utilizan durante la ejecución actual.
6. Desde el inicio de sesión el jugador también puede cambiar únicamente el idioma mediante su selector. [FA-01]

**Flujos alternos:**
* **FA-01:** La selección de idioma no es válida o se cancela el selector del inicio.
  1. Si la selección de Opciones no corresponde a un idioma admitido, el sistema informa el error y no completa Guardar y cerrar.
  2. El jugador corrige el idioma y confirma una selección válida.
  3. En el selector del inicio, Cancelar conserva el idioma anterior; el diálogo general de Opciones expone Guardar y cerrar, sin un botón propio de Cancelar.

**Excepciones:**
* Además de la validación descrita en FA-01, este flujo no requiere conexión con el servidor para aplicar las opciones.

**Reglas de negocio:**
* Idiomas disponibles: español, inglés y alemán; el diálogo permite activar música de fondo y efectos de sonido.
* Las selecciones se aplican a la aplicación en uso; no se guardan por cuenta ni se garantiza conservarlas después de cerrarla.
* **Incluye:** No aplica
* **Extiende:** No aplica

---

## 2.5.27 Correspondencia entre las fichas y los límites vigentes

Las fichas aplican la política de contraseña vigente: de 8 a 64 caracteres, al menos una mayúscula, caracteres de texto válidos y confirmación idéntica. Las 26 fichas vigentes se numeran de CU-001 a CU-026; sus referencias en requisitos, prototipos, diagramas y pruebas siguen el mismo catálogo.

El registro de CU-001 exige verificar el correo antes de crear la cuenta: el código tiene seis dígitos y dura diez minutos; el registro pendiente admite tres intentos incorrectos acumulados y dura treinta minutos, con sesenta segundos entre solicitudes de correo y hasta cinco por hora para el mismo correo. CU-003 verifica cada acceso con un código de seis dígitos y diez minutos de vigencia; tres fallos contabilizables de contraseña o código bloquean el acceso durante cinco minutos. CU-004 admite cinco intentos incorrectos de código. Inicio de sesión y recuperación muestran el contador de treinta segundos para reenviar y respetan cualquier espera mayor indicada por el servidor.

Las salas en espera duran una hora desde su creación y sus códigos son únicos entre salas activas. Las invitaciones internas duran como máximo dos minutos y las enviadas por correo vencen junto con la sala; ninguna reserva una plaza. Sus estados son pendiente, aceptada, rechazada, vencida y no disponible. El correo permite diez solicitudes por hora por cuenta del anfitrión, compartidas entre sus salas, y una cada sesenta segundos para la misma combinación de anfitrión, sala y destinatario.

En cada partida, tres vencimientos acumulados del turno de un jugador producen su derrota, sin reiniciar el conteo al colocar ficha ni al reconectarse. El chat admite cien caracteres por mensaje, conserva los últimos cien mensajes disponibles en el chat y en su vista y limita cada jugador a un envío aceptado cada dos segundos. Los reportes se agrupan por jugador y categoría con tres denunciantes distintos dentro de treinta días, posteriores a la última sanción de esa categoría, y generan silenciamiento o suspensión de veinticuatro horas según corresponda.

## 2.6 Prototipos

Las Figuras 2.10 a 2.28 muestran los 19 marcos originales de Prototipo-AtariGo.pdf. Sus controles y botones de simulación corresponden al diseño de la interfaz. El alcance de entrega se define en 2.1 y 2.2; las variaciones del tablero muestran cambios de turno y posición.
