# BREAKU

Proyecto de la materia SIS-227 (UCB). Plataforma web que detecta "puentes" (huecos libres de 45 minutos o más entre clases), recomienda lugares verificados del campus y forma comunidades efímeras.

## Stack

- Backend: C# con ASP.NET Core (.NET 10)
- Acceso a datos: EF Core
- Autenticación: JWT
- Base de datos: MySQL 8.4 LTS (propuesta, por confirmar)
- Frontend: Next.js 16 + React 19 con TypeScript
- Asistente de IA (HU7): cualquier LLM con API compatible con OpenAI; para desarrollo, [Ollama](https://ollama.com) en local (gratis). Ver [Asistente de IA](#asistente-de-ia-hu7-opcional).
- Planificado para el sprint 2: SignalR

## Estructura del repositorio

- `backend/` — proyecto ASP.NET Core único (`Breaku.csproj`, solución `Breaku.slnx`) con las capas como carpetas: `Presentation/`, `Application/`, `Domain/`, `Infrastructure/`
- `frontend/` — aplicación Next.js (TypeScript, App Router, `src/`)
- `docs/` — documentación
  - `docs/api/` — especificación OpenAPI de la API (`openapi.yaml`)
  - `docs/api-contract.md` — borrador del contrato de API del sprint 1 (la referencia vigente es `openapi.yaml`)
  - `docs/database/` — esquema (`schema.sql`), migraciones (`migraciones/`) y datos de prueba (`seed-dev.sql`, `seed-dev-catalogo.sql`, `seed-dev-cochabamba.sql`, `seed-dev-matching.sql`)

Archivos en la raíz: `README.md`, `.gitignore`.

## Arquitectura

- Cliente-servidor de 3 niveles.
- Backend: monolito modular en capas con inversión de dependencias, en un solo proyecto con las capas como carpetas (`Presentation`, `Application`, `Domain`, `Infrastructure`).
  - `Domain` no depende de nadie; `Application` solo de `Domain`; `Infrastructure` implementa las interfaces de `Application`; `Presentation` llama a `Application` y nunca a `Infrastructure`.
  - La regla la verifica `Breaku.Tests/ArquitecturaTests.cs`: si una capa usa otra de afuera (o `Domain` usa EF Core, ASP.NET o HTTP), la prueba falla con el archivo y la línea.
  - Cada capa registra lo suyo: `AddApplication()` (casos de uso), `AddInfrastructure()` (repositorios, IA, workers) y `Program.cs` solo compone (controladores, hub, canal en vivo).
  - Para agregar un módulo: reglas puras en `Domain/Reglas*.cs`, servicio e interfaz del repositorio en `Application/<Módulo>/` (registrado en `AddApplication`), repositorio en `Infrastructure/Persistence/` (en `AddInfrastructure`) y controlador en `Presentation/`.
  - Solo `Infrastructure` accede a la base de datos y a servicios externos.
  - El servidor de Next.js no accede a la base de datos; todo pasa por la API.

## Base de datos

Esquema completo (14 tablas): [`docs/database/schema.sql`](docs/database/schema.sql)

## Equipo

- Ariana Aylen Pita Vargas
- Maria Jose Sandoval Orellana
- Gabriela Maite Arauco Porrez
- Amira del Rocio Choque Carrasco

## Cómo ejecutarlo

### Backend

Necesitas el SDK de .NET 10 (lo probamos con la 10.0.401).

```bash
cd backend
dotnet run
```

`dotnet run` compila y usa el primer perfil de `Properties/launchSettings.json` (`http`, entorno `Development`). Desde la raíz del repositorio, usa `dotnet run --project backend`. Para detenerla: **Ctrl + C**. Al cambiar `backend/.env` hay que reiniciarla, porque se lee solo al arrancar.

La API queda en `http://localhost:5092`. Para ver si está corriendo:

```bash
curl -i http://localhost:5092/health
```

Tiene que responder `200 OK`.

### Documentación de la API (Swagger / OpenAPI)

La API está documentada con **OpenAPI 3** y se ve con **Swagger UI** (paquete Swashbuckle.AspNetCore). Con el backend corriendo:

| Qué | URL |
|---|---|
| Swagger UI (interactivo, con botón **Authorize**) | `http://localhost:5092/swagger` |
| Documento OpenAPI en JSON | `http://localhost:5092/swagger/v1/swagger.json` |
| Copia estática en YAML (para mirarla sin levantar el backend) | [`docs/api/openapi.yaml`](docs/api/openapi.yaml) |

Para probar los endpoints protegidos (`/api/horario`, `/api/puentes`, `/api/notificaciones`, `/api/recomendaciones` y, con el administrador de prueba, `/api/admin/*`):

1. En Swagger UI, abre `POST /api/auth/login`, pulsa **Try it out** y envía el usuario de prueba (mira más abajo) o uno que hayas registrado.
2. Copia el valor de `token` de la respuesta.
3. Pulsa **Authorize**, pega el token (sin escribir `Bearer`) y confirma. El token se queda guardado aunque recargues la página.

Swagger solo aparece en `Development` (el perfil `http` de `launchSettings.json` ya lo es). Para activarlo en otro entorno, pon `SWAGGER_ENABLED=true` en `backend/.env`.

La documentación sale de los comentarios `///` de los controladores y DTOs (el proyecto genera `Breaku.xml` al compilar). **Cuando agregues o cambies un endpoint**, actualiza sus comentarios y `docs/api/openapi.yaml` en el mismo PR. Para regenerar el YAML con la API corriendo, exporta `/swagger/v1/swagger.json`.

### Base de datos

Necesitas una instancia de MySQL con el esquema de [`docs/database/schema.sql`](docs/database/schema.sql) ya cargado (EF Core solo mapea; no hay migraciones de EF).

> **Ojo al actualizar:** si tu base la creaste con una versión vieja de `schema.sql`, ejecuta en orden los scripts de [`docs/database/migraciones/`](docs/database/migraciones/) que todavía no corriste (por ejemplo, `001-hu4-notificaciones.sql` para HU4, `002-hu5-ubicacion.sql` para HU5, `003-hu21-perfil.sql` para HU21, `004-horario-asistencia.sql` para las clases que coinciden y `005-sede-cochabamba.sql` para la sede activa y `006-hu12-matching.sql` para el matching de compañeros `007-hu9-feedback.sql` para la valoración de recomendaciones `008-hu2-rango-horario.sql` para el horario de clases de 07:15 a 21:00, `009-hu8-metricas.sql` para las métricas de las recomendaciones , `010-hu11-extraccion.sql` para la extracción de actividades , `011-hu13-comunidad-automatica.sql` para la creación automática de comunidades , `012-hu17-motivo-rechazo.sql` para el motivo de los rechazos de seguridad , `013-hu10-resumen-confirmado.sql` para crear la actividad con el resumen confirmado, `014-admin-catalogo-reportes.sql` para administrar el catálogo y recibir reportes `015-hu14-asistencia.sql` para confirmar o rechazar la asistencia a una comunidad, `016-reparar-tildes.sql` para corregir tildes mal guardadas por los seeds `017-hu3-despues-de-clases.sql` para el tiempo libre después de la última clase, `018-hu2-duracion-minima.sql` para que cada clase dure al menos 45 minutos , `019-admin-fotos-lugares.sql` para las fotos de los lugares `020-admin-auditoria-conversaciones.sql` para unir los turnos de una misma conversación en la auditoría y `021-auth-google.sql` para iniciar sesión con Google y `036-hu39-zonas-categorias.sql` para administrar zonas y categorías desde el panel), con tu base seleccionada, igual que `seed-dev.sql`. Una base nueva creada con `schema.sql` no los necesita. La versión de MySQL que usa el código es la 8.0.46, fija en `backend/Infrastructure/DependencyInjection.cs`. Falta confirmar la versión del equipo.

La conexión se configura en `backend/.env` (no se sube al repositorio):

```bash
cp backend/.env.example backend/.env
```

Completa `DB_HOST`, `DB_PORT`, `DB_NAME`, `DB_USER` y `DB_PASSWORD`, más `FRONTEND_ORIGIN` (el origen del frontend que permite CORS; ejemplo: `http://localhost:3000`) y `JWT_SECRET` (una clave de 32 caracteres o más para firmar los tokens). No hay valores por defecto: si falta alguna, la API no arranca y te dice cuál falta. El archivo `.env` se busca en la carpeta del proyecto (`backend/`), así que puedes ejecutar desde cualquier carpeta.

> **Ojo al actualizar:** cada uno tiene que agregar `FRONTEND_ORIGIN` y `JWT_SECRET` a su `backend/.env` (mira `backend/.env.example`); sin esas claves la API no arranca.

La ubicación de HU5 utiliza el catálogo `zona` de `docs/database/schema.sql`. Antes de usar la selección de campus, el catálogo tiene que incluir las zonas oficiales con centro (`latitud`, `longitud`) y radio (`radio_max_m`) configurados por el equipo administrador. La plataforma no incluye coordenadas de campus inventadas. Una base que ya tenías tiene que aplicar `docs/database/migraciones/002-hu5-ubicacion.sql`; una base nueva ya incluye estos cambios en `schema.sql`.

Para ver si conecta a MySQL, con la API corriendo:

```bash
curl -i http://localhost:5092/health/db
```

Responde `200 OK` si conecta y `503 Service Unavailable` si no.

Para despliegues y balanceadores, la API expone comprobaciones separadas:

```bash
curl -i http://localhost:5092/health/ready
curl -i http://localhost:5092/health/metrics
```

`/health/ready` comprueba la conexión a la base de datos con un límite de 2 segundos y devuelve `503` si la instancia todavía no está lista o la base no contesta a tiempo; además indica con `operativo` si es horario de servicio (07:00 a 21:00, hora de Bolivia). `/health/metrics` devuelve métricas Prometheus de solicitudes, errores 5xx y latencia media, P50 y P95 por ruta (agrupadas por plantilla, por ejemplo `GET api/comunidades/{id}`). El objetivo de la recomendación es un P95 menor a 3500 ms en `POST api/recomendaciones`. Las métricas se mantienen en memoria y se reinician al reiniciar la API.

#### Base compartida del equipo en Aiven (opcional)

Además de su MySQL local, el equipo tiene una base **compartida** en [Aiven](https://aiven.io) (MySQL 8.4, plan **Free**) para probar juntos con los mismos datos y para la demo. Sirve, por ejemplo, para que una comunidad que crea una integrante le aparezca a otra en **Comunidades → Descubrir**.

**Para el día a día sigue usando tu MySQL local.** La base compartida es de todos: lo que se crea, cambia o borra ahí lo ve el resto del equipo al instante, y una migración aplicada a destiempo rompe la app de las demás.

**Conectarte.** Pide los datos de conexión **por mensaje privado** a quien administra el servicio (nunca van en el repositorio, en un issue ni en un chat grupal) y reemplaza estas 5 líneas en tu `backend/.env`:

```
DB_HOST=<host de Aiven>.aivencloud.com
DB_PORT=<puerto de Aiven>
DB_NAME=breaku
DB_USER=avnadmin
DB_PASSWORD=<contraseña de Aiven>
```

Deja el resto de tu `.env` como está (`FRONTEND_ORIGIN`, tu propio `JWT_SECRET`, la configuración del LLM). Reinicia la API y comprueba con `curl -i http://localhost:5092/health/db` (en Windows, `curl.exe`): tiene que responder `200 OK`. Para volver a tu base local, cambia esas 5 líneas por las tuyas; conviene dejar las locales **comentadas con `#` en el mismo `.env`** y no en otro archivo (el `.gitignore` solo ignora el archivo llamado exactamente `.env`).

- **No hay que tocar el código.** La conexión cifra solo (Aiven exige SSL) y el esquema funciona con la configuración estricta de Aiven (`sql_mode` con `ANSI` y `sql_require_primary_key`): se probó con `schema.sql`, los 4 seeds y la API completa.
- La primera vez que alguien se conecta no hay que cargar nada: la base ya tiene `schema.sql` y los 4 seeds (usuario de prueba, catálogo, sede Cochabamba y compañeros del matching).

**Ver las tablas.** Cualquiera de estas, con los mismos datos de conexión y **SSL activado**:

| Herramienta | Cómo |
|---|---|
| Línea de comandos | `mysql -h <host> -P <puerto> -u avnadmin -p --ssl-mode=REQUIRED`, luego `USE breaku;` y `SHOW TABLES;`. En Windows usa la ruta completa a `mysql.exe` (por ejemplo `"C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe"`) |
| VS Code | Extensión **MySQL** de *Database Client*: nueva conexión MySQL con host, puerto, `avnadmin`, contraseña, base `breaku` y el interruptor **SSL** encendido |
| DBeaver | Conexión MySQL; en la pestaña **SSL**, marcar *Use SSL* |
| MySQL Workbench | Pestaña **SSL**: *Require* sin certificado, o *Require and Verify CA* con el `ca.pem` que se descarga en Aiven (**Overview → CA certificate**). Con *Require* y un certificado a la vez da el error «Invalid ssl-mode». Algunas versiones se quedan colgadas con Aiven: usa otra herramienta de esta tabla |

En la grilla de esas herramientas se puede editar o borrar con un clic: **úsalas para mirar** y avisa al equipo antes de cambiar datos.

**Reglas de la base compartida**

1. **Las migraciones las aplica una sola persona, y solo después de unir el PR a `main`.** Si tu código usa una columna que la base todavía no tiene (por ejemplo, tu rama trae una migración nueva que nadie aplicó), la API responde `500` en todo lo que use esa tabla y en su log aparece `Unknown column '…'`. Y si alguien aplica una migración que borra o renombra una columna, falla el código de quienes no actualizaron. Si te pasa, actualiza tu rama con `main` o avisa a quien administra la base.
2. **Solo datos de prueba**, nunca datos reales de estudiantes: todo el equipo tiene la contraseña.
3. **Respaldo antes de cada demo:** en Aiven, **Backups**, o desde tu herramienta exporta la base `breaku`.
4. **Si una contraseña o clave se filtra** (por ejemplo, en una captura o en un chat), se cambia ese mismo día: en Aiven, **Overview → Password → ↻**; después hay que pasar la nueva a cada integrante. Lo mismo con la clave del LLM.
5. Varias APIs pueden usar la base a la vez: los avisos de puente (HU4) no se duplican, porque la tabla lo impide con un `UNIQUE`. Para la demo, igual conviene que corra **una sola** API.

**Si algo falla**

| Síntoma | Causa probable |
|---|---|
| `/health/db` responde `503` | Datos de conexión mal copiados en el `.env` (sobre todo la contraseña) o el servicio no está **Running** en Aiven |
| La conexión se queda colgada | El servicio se está reconstruyendo (después de cambiar de plan) o tu red bloquea el puerto. Pruébalo en PowerShell con `Test-NetConnection <host> -Port <puerto>`: tiene que dar `TcpTestSucceeded : True` |
| `Access denied for user 'avnadmin'` | Contraseña equivocada o ya cambiada: pide la actual |
| `500` y `Unknown column` en el log | Base y código en versiones distintas: mira la regla 1 |
| El servicio está apagado | El plan Free puede apagarse si nadie lo usa por un tiempo: quien administra lo vuelve a encender desde la consola de Aiven |

#### Usuario de prueba (solo desarrollo)

> **Ojo:** solo para desarrollo local, nunca para producción. La contraseña del estudiante es pública en este repositorio; la del administrador se pide al equipo por privado.

| Rol | Correo | Contraseña |
|---|---|---|
| Estudiante | `dev.estudiante@ucb.edu.bo` | `Breaku-Dev-2026!` |
| Administrador | `dev.admin@ucb.edu.bo` | Pídela al equipo por privado |

El script [`docs/database/seed-dev.sql`](docs/database/seed-dev.sql) inserta esos dos usuarios (roles `ESTUDIANTE` y `ADMIN`, correo verificado, activos). El administrador entra al panel de administración del campus. Es idempotente: se puede ejecutar varias veces. **No incluye `USE`**: hay que ejecutarlo con tu base de datos ya seleccionada (el nombre es el de tu `DB_NAME`).

> **No lo ejecutes en la base compartida (Aiven):** volvería a poner las contraseñas iniciales de las dos cuentas.

**Opción 1: MySQL Workbench.** Abre `docs/database/seed-dev.sql`, deja tu base de datos como esquema por defecto (clic derecho sobre ella en el panel de esquemas → *Set as Default Schema*) y ejecuta el script.

**Opción 2: línea de comandos**, pasando el nombre de la base como parámetro:

```bash
mysql --default-character-set=utf8mb4 -u <usuario> -p <nombre_de_la_base> < docs/database/seed-dev.sql
```

En PowerShell el `<` no funciona; usa `mysql --default-character-set=utf8mb4 -u <usuario> -p <nombre_de_la_base> -e "source docs/database/seed-dev.sql"`. Sin `--default-character-set=utf8mb4` en Windows las tildes y las ñ quedan mal guardadas (por ejemplo `Cafeter├¡a` en vez de `Cafetería`); si ya te pasó, ejecuta `docs/database/migraciones/016-reparar-tildes.sql`, que las corrige.

En Windows, `mysql` puede no estar en el `PATH`; en ese caso usa la ruta completa a `mysql.exe` (carpeta `bin` de tu instalación de MySQL) o la opción 1.

Token de desarrollo: se obtiene con `POST /api/auth/login` usando ese usuario (campo `token` de la respuesta) y dura 24 horas. En Swagger, pegalo en **Authorize** (ver [Documentación de la API](#documentación-de-la-api-swagger--openapi)).

#### Catálogo de prueba (solo desarrollo)

[`docs/database/seed-dev-catalogo.sql`](docs/database/seed-dev-catalogo.sql) carga una zona (campus), cuatro categorías y siete lugares de ejemplo para probar las recomendaciones (`POST /api/recomendaciones`, HU7). Se ejecuta igual que `seed-dev.sql` y **después** de él, porque usa al usuario de prueba como autor. Es idempotente. Dos lugares están ahí para comprobar los filtros y nunca deben recomendarse: uno queda fuera del radio y otro está `EN_REVISION`.

Para probarlo: elige tu campus (en la app, `/configuracion/ubicacion`, o con `PUT /api/ubicacion/zona`), registra un horario con un hueco de 45 minutos o más y toma el `id` del puente en `GET /api/puentes`. Con ese `id` puedes ver los lugares viables en `GET /api/lugares/viables?puenteId=<id>` (HU6) o pedir recomendaciones enviando `{ "puenteId": <id> }` a `POST /api/recomendaciones` (HU7).

**Lugares viables (HU6).** Un lugar solo se muestra si está `ACTIVO` (aprobado por el administrador), queda dentro del radio de tu campus y el traslado de ida y vuelta (caminando, unos 80 m por minuto) más la actividad cabe en tu puente. Sin campus elegido la búsqueda responde `SIN_ZONA`; si ningún lugar cumple, responde `SIN_RESULTADOS` con el mensaje «No encontramos opciones cercanas para este tiempo disponible.». La misma búsqueda es la que usa el asistente de HU7.

**Zonas y categorías (HU39).** Desde el panel, en la pestaña «Zonas y categorías», el administrador crea, edita y desactiva las zonas (campus) y las categorías sin tocar la base: al crear o editar una zona carga su nombre, centro (`latitud`, `longitud`) y radio en metros. Desactivar no borra nada: los lugares se conservan, pero la zona deja de ofrecerse al elegir campus y la categoría deja de aparecer en formularios nuevos. Antes de confirmar se ve cuántos lugares tiene cada una. Los endpoints están en `GET /api/admin/catalogo`, `POST`/`PUT /api/admin/zonas` y `/api/admin/categorias`, y `PATCH /api/admin/{zonas|categorias}/{id}/activa`.

#### Sede UCB Cochabamba (solo desarrollo)

[`docs/database/seed-dev-cochabamba.sql`](docs/database/seed-dev-cochabamba.sql) carga la sede **Campus UCB Cochabamba** con los 13 lugares del relevamiento (`docs/datos/lugares_ucb_cochabamba.json`). Se ejecuta igual que los otros seeds y **después** de `seed-dev.sql`. Es idempotente y, al correrlo, deja las demás sedes (La Paz) guardadas pero **inactivas**: no aparecen para elegir ni reciben recomendaciones. Para volver a La Paz: `UPDATE zona SET activa = (nombre = 'Campus UCB La Paz');`. La sede activa se decide con el campo `zona.activa`; no hace falta ninguna variable de entorno.

- Los 13 lugares quedan con `validado = FALSE`: son datos del relevamiento que el equipo todavía tiene que revisar. La app los muestra con la etiqueta «Por validar», y el panel de administración también.
- Cinco son puntos de referencia (campus, parqueo, bloques A, B y C) con `recomendable = FALSE`: quedan guardados, pero nunca se recomiendan, así que su categoría no se ve.
- Las categorías del relevamiento se asignan a las de la app así: `comer` y `cafe_te` → Comida, `estudio` → Estudio, `descanso` → Descanso, `deporte_aire_libre` → Deporte y `campus` → Estudio (los puntos de referencia). No se crea ninguna categoría nueva.
- Si cambias el JSON, regenera el seed con `python docs/datos/generar_seed_cochabamba.py`.

#### Compañeros para el matching (HU12, solo desarrollo)

[`docs/database/seed-dev-matching.sql`](docs/database/seed-dev-matching.sql) crea cinco estudiantes de prueba en la sede Cochabamba, con horario y puentes, para probar el matching de compañeros con puente compatible. Se ejecuta **después** de `seed-dev.sql`, `seed-dev-cochabamba.sql` y la migración `006-hu12-matching.sql`. Es idempotente. Usan la misma contraseña que el estudiante de prueba.

- Ana, Diego, Lucía y Mateo aceptaron aparecer en el matching. Sofía **no**: tiene los mismos puentes que Ana, pero nunca debe aparecer.
- Para verlos: entra como el estudiante de prueba, elige la sede Cochabamba, activa «Dejar que compañeros con tiempo compatible me encuentren» y registra un horario con un puente, por ejemplo el lunes de 09:30 a 11:00.

#### Eventos y etiquetas de prueba (HU22 a HU30, solo desarrollo)

Después de aplicar las migraciones `022` a `028` (o de crear la base con el `schema.sql` actual) y los seeds anteriores:

- [`docs/database/seed-dev-etiquetas.sql`](docs/database/seed-dev-etiquetas.sql) asigna las etiquetas de tipo de actividad (el catálogo de 8 ya viene con la migración `027`) a los 14 lugares recomendables, por el nombre exacto del lugar. Se puede correr varias veces.
- [`docs/database/seed-dev-eventos.sql`](docs/database/seed-dev-eventos.sql) carga 6 eventos de ejemplo con `[Prueba]` en el título (3 de hoy, otros de esta semana y uno `PENDIENTE`), ligados a los usuarios de prueba. Vuelve a correrlo cuando quieras refrescar las fechas: actualiza esos eventos al día en que lo ejecutas, en hora de Bolivia.
- Ambos se ejecutan igual que los otros seeds, con `--default-character-set=utf8mb4` (los nombres llevan tildes).
- `docs/database/migraciones/reversa/` tiene la reversa de cada migración de la Fase 0, y `docs/database/pruebas/` el script que verifica todo en una base MySQL local (ver su `README.md`).

### Asistente de IA (HU7, opcional)

Las recomendaciones de `POST /api/recomendaciones` las redacta un LLM, que solo puede elegir entre los lugares recuperados del catálogo. **Es opcional:** sin configurarlo, la API arranca igual y usa un asistente simulado, sin LLM, que también recomienda solo lugares del catálogo (con explicaciones genéricas).

#### Con Ollama (recomendado para desarrollo)

Gratis, sin límite de consultas y sin enviar datos fuera de tu computadora.

1. Instala Ollama desde [ollama.com/download](https://ollama.com/download) o con `winget install Ollama.Ollama`. Queda corriendo en segundo plano en `http://localhost:11434` y arranca solo al prender la PC.
2. Descarga el modelo (unos 2 GB, una sola vez):

   ```bash
   ollama pull qwen2.5:3b
   ```

   Para comprobar que responde: `ollama run qwen2.5:3b "hola"`. Alternativa si recomienda poco: `llama3.2:3b`.
3. Agrega a `backend/.env`:

   ```bash
   LLM_API_KEY=ollama
   LLM_BASE_URL=http://localhost:11434/v1/
   LLM_MODEL=qwen2.5:3b
   LLM_TIMEOUT_SECONDS=90
   ```

   Ollama no usa clave, pero `LLM_API_KEY` es lo que activa el LLM: basta cualquier texto.
4. Reinicia el backend. En `log_auditoria_rag.modelo` debería aparecer `qwen2.5:3b` en vez de `simulado`.

Sin tarjeta gráfica dedicada el modelo corre en el procesador: cada recomendación tarda entre 10 y 40 segundos, y la primera más, porque carga el modelo en memoria. Por eso `LLM_TIMEOUT_SECONDS=90`.

Para cerrar Ollama: ícono de la llama junto al reloj → **Quit Ollama**, o `Get-Process ollama* | Stop-Process` en PowerShell. Con Ollama cerrado (y el LLM configurado), `POST /api/recomendaciones` responde `503` con `codigo` = `ASISTENTE_NO_DISPONIBLE`.

#### Protección del asistente (HU17)

Antes de llamar al modelo, la preferencia que escribe el estudiante pasa por unos guardrails (`backend/Domain/Rules/ReglasSeguridadIa.cs`). Se rechaza con `400` y el código `SOLICITUD_NO_PERMITIDA`, sin llamar al asistente, si:

- intenta cambiar las instrucciones del asistente o hacerlo actuar como otro (prompt injection);
- pide datos internos: contraseñas, claves, tokens de acceso, el prompt o el código fuente;
- habla de algo fuera del reglamento universitario: alcohol, drogas y tabaco, apuestas, contenido sexual, ocultismo, violencia, deshonestidad académica o lenguaje vulgar;
- menciona temas de bienestar (por ejemplo, hacerse daño): se responde con un mensaje de apoyo.

El texto se normaliza antes de comparar (sin tildes, sin mayúsculas, letras separadas vueltas a unir), y los signos `<` y `>` se quitan para que nadie pueda cerrar el bloque de la preferencia dentro del prompt. Cada intento rechazado queda en el registro de auditoría con el estado `RECHAZADO_SEGURIDAD`. Es una primera barrera: la validación de la respuesta del modelo (solo lugares del catálogo, sin cifras) sigue siendo la protección principal. Las pruebas están en `backend/Breaku.Tests`.

#### Variables y otros proveedores

| Variable | Obligatoria | Qué es |
|---|---|---|
| `LLM_API_KEY` | No | Activa el LLM. Sin ella se usa el asistente simulado |
| `LLM_BASE_URL` | Si hay `LLM_API_KEY` | URL base de la API del proveedor |
| `LLM_MODEL` | Si hay `LLM_API_KEY` | Nombre del modelo en ese proveedor |
| `LLM_MODEL_IMAGEN` | No (por defecto, `LLM_MODEL`) | Modelo con visión para leer la foto del horario (`POST /api/horario/foto`). Sin `LLM_API_KEY`, la foto no está disponible y el registro manual sigue igual |
| `LLM_TIMEOUT_SECONDS` | No (por defecto 20) | Segundos de espera al LLM antes de responder `503` |

Sirve cualquier proveedor con API compatible con OpenAI (Chat Completions) que soporte salida JSON con esquema:

| Proveedor | `LLM_BASE_URL` | Ejemplo de `LLM_MODEL` | Costo |
|---|---|---|---|
| Ollama | `http://localhost:11434/v1/` | `qwen2.5:3b` | Gratis |
| Google Gemini (clave en [aistudio.google.com](https://aistudio.google.com)) | `https://generativelanguage.googleapis.com/v1beta/openai/` | `gemini-2.5-flash` | Gratis, con límite de consultas |
| OpenAI (configuración del equipo) | `https://api.openai.com/v1/` | `gpt-6-luna` | Pago |

**El equipo usa OpenAI con el modelo de texto `gpt-6-luna` y el de imagen `gpt-6.1-terra`** (ver `backend/.env.example`). La clave se comparte por un medio privado y debe tener permiso de uso de modelos (*Model capabilities: Write*); si OpenAI responde `missing_scope`, a la clave le falta ese permiso. Las claves de Gemini u OpenAI van solo en `backend/.env`, nunca en el repositorio. Al LLM se le envían únicamente los lugares recuperados y la preferencia del estudiante, nunca su ubicación ni su identidad.

### Frontend

Necesitas Node.js 20.9 o superior y npm (lo probamos con Node 24.13.0 y npm 11.6.2).

```bash
cd frontend
cp .env.example .env.local
npm install
npm run dev
```

El frontend queda en `http://localhost:3000`. `NEXT_PUBLIC_API_URL` (en `frontend/.env.local`, no se sube al repositorio) es la URL base del backend; ejemplo: `http://localhost:5092`. Para que el navegador pueda llamar a la API, el backend tiene que tener `FRONTEND_ORIGIN=http://localhost:3000` en su `.env`.

Build de producción: `npm run build`. Linter: `npm run lint`.

### Pruebas

El backend tiene pruebas unitarias (xUnit) en [`backend/Breaku.Tests`](backend/Breaku.Tests). No usan red, ni base de datos, ni el asistente de IA, así que **no gastan crédito de OpenAI**:

```bash
cd backend/Breaku.Tests
dotnet test
```

Cubren la unión de intervalos, la detección de choques y los huecos libres con clases que coinciden (una sola clase, alternar por día y ambas marcadas).

Para probar la app completa sin gastar crédito, deja `LLM_API_KEY` sin definir en `backend/.env`: se usa el asistente simulado y la foto del horario responde «no disponible» sin llamar a ningún proveedor.

Estilos con CSS Modules (`*.module.css` junto a cada componente) y variables de color y tipografía en `src/app/globals.css`. No se usan librerías de UI ni de estado.

## Despliegue (publicar la app en internet)

La app tiene tres partes y cada una vive en un lugar distinto:

| Parte | Dónde | Qué hace |
|---|---|---|
| Frontend (Next.js) | **Vercel** | Las pantallas que ve el estudiante |
| Backend (.NET) | **Render** (Docker, plan gratis) | El login, las reglas y la IA |
| Base de datos (MySQL) | **Aiven** | Los datos del equipo (ya está en la nube) |

### Backend en Render

1. En [render.com](https://render.com), **New → Web Service**, conecta el repo (o tu fork) y elige:
   - **Language:** Docker · **Branch:** `main` · **Root Directory:** `backend` (usa [`backend/Dockerfile`](backend/Dockerfile)).
   - **Instance type:** Free · **Health Check Path:** `/health/ready`.
2. Variables de entorno (**Environment**), nunca en el repo:

| Variable | Valor |
|---|---|
| `DB_HOST`, `DB_PORT`, `DB_NAME`, `DB_USER`, `DB_PASSWORD` | Los de Aiven (pedirlos por privado) |
| `DB_SSL_MODE` | `Required` |
| `JWT_SECRET` | Botón **Generate** de Render (distinto del de desarrollo) |
| `FRONTEND_ORIGIN` | `http://localhost:3000,https://<tu-app>.vercel.app` (varios, separados por coma) |
| `GOOGLE_CLIENT_ID` | El Client ID de Google (opcional) |
| `BREVO_API_KEY`, `EMAIL_FROM`, `EMAIL_FROM_NAME` | Obligatorias (HU31): clave de la API de Brevo (por privado) y el remitente de los correos de verificación. El enlace usa el primer origen de `FRONTEND_ORIGIN` |
| `LLM_API_KEY` | Vacío = asistente simulado. Con la clave real, cualquiera que entre gasta tokens del equipo |

Render define `RENDER=true`: el backend lee la IP real del proxy (`X-Forwarded-For`) para que el límite de intentos de login sea por persona. En otro servicio con proxy, usar `DETRAS_DE_PROXY=true`. En el plan gratis el servicio se duerme tras 15 min sin uso: la primera visita tarda 30–50 s.

### Frontend en Vercel

**Add New → Project**, importa el repo y pon **Root Directory:** `frontend`. Variables (se leen al compilar: después de cambiarlas, **Redeploy**):

| Variable | Valor |
|---|---|
| `NEXT_PUBLIC_API_URL` | La URL de Render, por ejemplo `https://breaku-api.onrender.com` (sin barra final) |
| `NEXT_PUBLIC_GOOGLE_CLIENT_ID` | El mismo Client ID del backend |

### Google

En **Google Auth Platform → Clientes → (tu cliente web) → Orígenes de JavaScript autorizados**, agrega `https://<tu-app>.vercel.app` (además de `http://localhost` y `http://localhost:3000`).
