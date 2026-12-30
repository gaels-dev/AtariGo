# Instrucciones para trabajar en Atari Go

Estas instrucciones se aplican a todo este repositorio.

## Estándar obligatorio

Antes de modificar código, lee [CODING_STANDARD.md](CODING_STANDARD.md) completo y aplica
sus reglas vigentes. Consulta también cualquier `AGENTS.md` específico de la carpeta afectada.
El Markdown es la fuente vigente del estándar; no dependas del Word que pueda existir fuera
del repositorio. El código antiguo no autoriza repetir incumplimientos.

El estándar define los detalles de nomenclatura, formato, organización, límites de métodos,
excepciones, comentarios y pruebas. No los sustituyas por tus convenciones predeterminadas.
Las instrucciones explícitas del usuario tienen precedencia; explica las contradicciones
relevantes y no inventes restricciones o excepciones silenciosas.

## Antes de modificar archivos

Antes de cualquier cambio en código, pruebas, configuración o documentación, explica al
responsable qué piensas modificar, por qué y cómo lo verificarás. Si tienes dudas que puedan
afectar el alcance, el comportamiento o una decisión de diseño, pregúntalas antes de editar
los archivos afectados. Comunicar el plan no implica solicitar una autorización nueva para
trabajo que el usuario ya pidió; resuelve las decisiones rutinarias sin interrumpirlo.

Consulta [docs/ARQUITECTURA.md](docs/ARQUITECTURA.md) para conocer la estructura actual y
los límites propuestos entre proyectos. Su propuesta de ajustes no autoriza por sí sola una
refactorización fuera del alcance solicitado.

## Comentarios en código

Está prohibido añadir comentarios al código, incluidos los proyectos de pruebas.
Las fases de las pruebas se distinguen mediante estructura y líneas en blanco, sin
marcadores de comentarios. Cada método de prueba contiene exactamente una llamada de
aserción, conforme a la sección 9.4 del estándar. Los comentarios explicativos, XML, TODO
y FIXME también requieren autorización. Si un comentario específico resulta importante, solicitar
autorización explícita al usuario antes de añadirlo. Esta regla no exige eliminar los
comentarios existentes fuera del alcance de la tarea.

## Explicaciones al responsable del proyecto

Explica en español qué cambiaste, por qué y cómo funciona. Usa lenguaje claro, enlaces a los
archivos relevantes y el detalle necesario para que el usuario pueda comprender y mantener
el código. El código y los comentarios se escriben en inglés según el estándar.

Informa cómo verificaste el cambio y qué no pudiste comprobar. No afirmes que la conexión
entre computadoras, la presencia o el lobby funcionan solo porque compila el proyecto.

## Evolución del estándar

Sugiere mejoras cuando encuentres vacíos, contradicciones o necesidades nuevas. Si existe,
consulta el registro local de propuestas para evitar duplicar pendientes. Puedes registrar
propuestas con problema, regla sugerida e impacto; son pendientes, no obligaciones.
Incorpora reglas nuevas al estándar cuando el usuario las adopte o solicite modificarlas.
No detengas trabajo ya autorizado por decisiones rutinarias ni conviertas cada sugerencia
en una solicitud de permiso.

## Auditorías y ambigüedades

Distingue una lambda de un miembro con cuerpo de expresión o un brazo de `switch`, aunque
usen `=>`. Aplica los criterios de 3.14 y las convenciones de nombres de la sección 10.
Consulta los informes locales de auditoría y cambios si están disponibles. No presentes
estimaciones sintácticas como métricas semánticas exactas ni una regla nueva como si ya
hubiera sido obligatoria antes de su adopción.

## Informes locales del chat

`CODING_STANDARD.md` y `AGENTS.md` son documentación compartida del repositorio. Guarda los
nuevos informes de trabajo del chat en `docs/local/`, carpeta excluida por `.gitignore`.
Créala cuando necesites escribir un informe. No generes un archivo Markdown adicional si
la explicación en el chat es suficiente, salvo que el usuario solicite el archivo.

Los registros locales pueden llamarse `docs/local/PROPUESTAS_ESTANDAR.md`,
`docs/local/AUDITORIA_CODIGO.md` y `docs/local/CAMBIOS_ESTANDAR.md`. Los informes anteriores
con esos nombres en la raíz también son opcionales y están excluidos de Git. Consúltalos
si existen; no los exijas ni reconstruyas automáticamente al clonar el repositorio.

Las reglas adoptadas siempre deben quedar completas en `CODING_STANDARD.md` para que
puedan aplicarse sin los informes locales. No añadas enlaces obligatorios desde archivos
compartidos a documentos ignorados, no uses `git add -f` para publicar estos informes y no
los incluyas en un commit salvo una instrucción explícita que cambie esta política.

## Presencia y dúplex

La sesión y la presencia ya usan `Session.Connect` mediante un stream gRPC dúplex. El cliente
envía un evento inicial y el servidor publica el estado y los cambios de presencia. No hay
un heartbeat de aplicación; los pings `keep-alive` de HTTP/2 pertenecen al transporte y no
representan eventos de presencia. En esta guía de ajustes de arquitectura no refactorices
`MainViewModel`, `session.proto`, el mapeo de sesión, lobby ni partidas sin una solicitud
específica. La implementación de dúplex no demuestra por sí sola que funcione entre equipos.

## Cuidado del repositorio y verificación

Por decisión vigente del usuario, todo el trabajo se realiza directamente en `main`,
incluidos los commits y pushes autorizados. No crear nuevas ramas mientras el usuario no
indique expresamente otro flujo. Conservar `develop` hasta que el usuario autorice su eliminación,
después de verificar el análisis de SonarQube. Esta decisión está incorporada en la sección 8.2
del estándar.

Conserva los cambios locales del usuario y evita mezclar cambios ajenos a la tarea. Modifica
archivos generados mediante su fuente o generador. No incorpores secretos, claves privadas
ni configuración local. No hagas commit ni push salvo que el usuario lo solicite para la tarea vigente. Si lo pide,
los mensajes deben seguir la sección 8.1: frase en inglés con verbo inicial y sin prefijos
como `feat:`, `fix:`, `refactor:`, `docs:` ni variantes con alcance. Ejemplo:
`Update coding standard and document repository audit`. No reescribas commits publicados
para renombrarlos sin una solicitud específica.

Para cambios de código, ejecuta las comprobaciones pertinentes desde esta carpeta:

```powershell
dotnet build .\AtariGo.slnx
dotnet test .\AtariGo.slnx --no-build
```

El cliente y sus pruebas requieren Windows por WPF. Si no puedes ejecutar una comprobación,
explica la limitación. Para cambios solo documentales, revisa contenido, enlaces y diff;
no hace falta ejecutar la aplicación.
