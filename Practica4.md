# Práctica programada 4: Pruebas y seguridad del API

Curso: **SC-701 Programación Avanzada Web (.NET)**

---

## Parte C: Investigación

### 1. ¿Qué es una sal (*salt*) en el hash de contraseñas y qué ataque evita? Nuestro código usa PBKDF2 con 100 000 iteraciones: investigue qué cantidad recomienda hoy la guía de OWASP para PBKDF2 con SHA-256 y diga qué opina de nuestro valor.

Una **sal (*salt*)** es una secuencia de bytes aleatorios y únicos por usuario (16 bytes generados con `RandomNumberGenerator.GetBytes(16)` en `HasherPassword`) que se combina con la contraseña antes de calcular el hash y se guarda junto al resultado. Su propósito es evitar ataques con **tablas arcoíris (*rainbow tables*)** o diccionarios precomputados, además de impedir que un atacante identifique qué usuarios comparten la misma contraseña al comparar hashes en la base de datos. Actualmente, la guía **OWASP Password Storage Cheat Sheet** recomienda **600 000 iteraciones** como mínimo para **PBKDF2-HMAC-SHA256** (o usar Argon2id como primera opción). Respecto a nuestras **100 000 iteraciones**, es un valor adecuado para un proyecto académico y pruebas rápidas porque demuestra el concepto de *key stretching*, pero en un sistema de producción actual queda 6 veces por debajo de la recomendación vigente y debería aumentarse al menos a 600 000 iteraciones.

- **Fuente:** [OWASP — Password Storage Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html) y [Microsoft Learn — `Rfc2898DeriveBytes.Pbkdf2`](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.rfc2898derivebytes.pbkdf2).

---

### 2. Compare JWT contra una sesión con cookie: una ventaja y un riesgo de cada uno.

Un **JWT** es un token firmado y autosuficiente (*stateless*) que el cliente envía en el encabezado `Authorization: Bearer`. Su principal **ventaja** es que no obliga al servidor a guardar sesiones en memoria o base de datos, lo que facilita escalar horizontalmente y atender clientes diversos (web, móvil, servicios); su principal **riesgo** es que no se puede revocar de inmediato antes de que expire sin mantener una lista negra en el servidor, por lo que un token robado (por ejemplo vía XSS si se guarda en `localStorage`) sigue siendo válido hasta su vencimiento. En cambio, una **sesión con cookie** tiene como **ventaja** que el servidor puede invalidarla al instante y protegerla de JavaScript con `HttpOnly`, `Secure` y `SameSite`; su principal **riesgo** es que el navegador la envía automáticamente en cada petición, exponiendo el sitio a ataques **CSRF** si no se usan tokens antiforgery y `SameSite`, además de requerir almacenamiento compartido de sesiones al escalar.

- **Fuente:** [IETF RFC 7519 — JSON Web Token (JWT)](https://www.rfc-editor.org/rfc/rfc7519) y [OWASP — Session Management Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Session_Management_Cheat_Sheet.html).

---

### 3. ¿Qué es un *claim*? Nombre los que lleva nuestro token (los verá en `GeneradorTokenJwt`) y explique por qué nunca debe ir una contraseña ni su hash dentro de un token.

Un ***claim*** es una afirmación en formato clave-valor incluida en el *payload* del JWT que describe datos de identidad o permisos del usuario autenticado. En `API/Seguridad/GeneradorTokenJwt.cs`, nuestro token incluye cuatro claims de usuario —**`ClaimTypes.NameIdentifier`** (`Id`), **`ClaimTypes.Name`** (`Nombre`), **`ClaimTypes.Email`** (`Correo`) y **`ClaimTypes.Role`** (`Rol`)— además de los claims estándar del descriptor: emisor (`iss`), audiencia (`aud`) y expiración (`exp`). Nunca debe incluirse una contraseña ni su hash dentro de un JWT porque un token firmado (JWS) **no está cifrado**, solo está codificado en Base64Url y cualquiera que lo intercepte (en el navegador, proxies o logs) puede leer su contenido sin conocer la clave secreta. Exponer la contraseña compromete la cuenta de inmediato, y exponer el hash permite que un atacante realice intentos de descifrado fuera de línea (*offline brute-force*) sin límites de velocidad.

- **Fuente:** [IETF RFC 7519 — Section 4: JWT Claims](https://www.rfc-editor.org/rfc/rfc7519#section-4) y [Microsoft Learn — Claims-based authorization in ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/authorization/claims).

---

### 4. Explique la diferencia entre 401 y 403 con un ejemplo concreto del propio API (use sus evidencias de la parte B).

El código **`401 Unauthorized`** indica falta de **autenticación**: el API no sabe quién realiza la petición porque no se envió un token, el token es inválido/expirado o las credenciales de inicio de sesión fallaron. El código **`403 Forbidden`** indica falta de **autorización**: el API sí validó el token y sabe quién es el usuario, pero su rol no tiene permiso para ejecutar esa operación. En nuestras evidencias de la Parte B sobre `PUT /api/clientes/1` (protegido con `[Authorize(Roles = "Admin,Supervisor")]`), la petición **sin token** devuelve **`401`** porque no hay identidad autenticada; en cambio, la petición con el token válido de **`agente@soporte.local` (rol `Agente`)** devuelve **`403`** porque el usuario está autenticado pero no pertenece a los roles permitidos, mientras que con el token de **`Supervisor`** o **`Admin`** responde **`204 No Content`**.

- **Fuente:** [IETF RFC 9110 — HTTP Semantics (401 y 403)](https://www.rfc-editor.org/rfc/rfc9110#section-15.5.2) y [Microsoft Learn — Role-based authorization in ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/authorization/roles).

---

### 5. ¿Por qué la clave de firma del JWT no se escribe en `appsettings.json`? ¿Dónde se guarda en desarrollo y dónde se guardaría en un servidor real?

`Jwt:Clave` nunca debe escribirse en `appsettings.json` porque ese archivo forma parte del repositorio Git y quedaría visible para cualquier persona con acceso al código o a su historial de commits. Si alguien obtiene la clave simétrica HMAC-SHA256, podría firmar tokens JWT propios con cualquier identidad y rol (por ejemplo `Admin`) sin pasar por el login. En **desarrollo local**, ASP.NET Core utiliza **User Secrets** (`dotnet user-secrets set "Jwt:Clave" ... --project API`), que almacena los secretos en una carpeta local del perfil del sistema operativo fuera del repositorio. En un **servidor real (producción)**, la clave se configura mediante **variables de entorno** seguras del entorno de ejecución (como `Jwt__Clave` en Azure App Service) o se lee desde un almacén dedicado como **Azure Key Vault** usando identidades administradas (*Managed Identity*), permitiendo rotarla sin modificar el código.

- **Fuente:** [Microsoft Learn — Safe storage of app secrets in development in ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets) y [Microsoft Learn — Azure Key Vault configuration provider in ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/key-vault-configuration).

---

## Evidencias (Parte B — `API/API.http`)

Las cuatro capturas de respuesta sobre `PUT /api/clientes/1` se encuentran en `docs/evidencia/`:

1. **`PUT /api/clientes/1` sin token → `401 Unauthorized`:**
   ![PUT sin token 401](docs/evidencia/p4-01-put-sin-token-401.png)
2. **`PUT /api/clientes/1` con token de Agente → `403 Forbidden`:**
   ![PUT con Agente 403](docs/evidencia/p4-02-put-agente-403.png)
3. **`PUT /api/clientes/1` con token de Supervisor → `204 No Content`:**
   ![PUT con Supervisor 204](docs/evidencia/p4-03-put-supervisor-204.png)
4. **`PUT /api/clientes/1` con token de Admin → `204 No Content`:**
   ![PUT con Admin 204](docs/evidencia/p4-04-put-admin-204.png)

---

## Extra: Pruebas de integración con `WebApplicationFactory<Program>`

Para los puntos extra se creó el proyecto `Pruebas.Integracion` (agregado a `API.slnx`) usando `Microsoft.AspNetCore.Mvc.Testing`, con dos pruebas en `SeguridadIntegracionTests.cs`:

1. `POST /api/auth/login` con credenciales incorrectas devuelve **`401 Unauthorized`** con `Content-Type: application/problem+json` y un cuerpo `ProblemDetails` válido (`Status = 401`, `Title` y `Detail`).
2. `PUT /api/clientes/1` sin encabezado `Authorization` devuelve **`401 Unauthorized`**.

### Qué se investigó y qué problemas se resolvieron

- **Visibilidad de `Program` con *top-level statements*:** al crear `WebApplicationFactory<Program>`, el compilador no encontraba `Program` como tipo público porque las instrucciones de nivel superior generan una clase `internal`. Se investigó la guía oficial de pruebas de integración de ASP.NET Core y se resolvió agregando `public partial class Program { }` al final de `API/Program.cs`.
- **Aislamiento de la base de datos y secretos locales:** por defecto `API/appsettings.json` tiene `Base:MigrarAlIniciar = true` y depende de `Jwt:Clave` en User Secrets. Si las pruebas se ejecutaban tal cual, intentaban conectarse a LocalDB al arrancar el servidor de pruebas y fallarían en una máquina sin esos secretos. Se resolvió en `ApiWebFactory` sobrescribiendo la configuración en memoria con `builder.UseSetting("Base:MigrarAlIniciar", "false")`, `Almacenamiento:Tickets = Memoria`, una clave JWT exclusiva de pruebas y reemplazando `IUsuarioDA` mediante `ConfigureTestServices` por un simulacro de Moq, logrando probar el pipeline HTTP completo en memoria sin depender de la base de datos real ni de la red.

- **Fuente:** [Microsoft Learn — Integration tests in ASP.NET Core (`WebApplicationFactory`)](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests).

---

## Declaración de uso de herramientas de apoyo (Sección 9)

Para esta práctica se consultó la documentación oficial de Microsoft Learn, OWASP y los RFC 7519/9110, y se utilizó la herramienta de inteligencia artificial **Antigravity (Gemini)** como apoyo para estructurar las pruebas unitarias con xUnit y Moq, refactorizar la semilla idempotente del rol `Supervisor`, configurar `WebApplicationFactory<Program>` sin dependencias de base de datos en `Pruebas.Integracion` y preparar el borrador de `Practica4.md`. Todo el código, las pruebas y las respuestas de la Parte C fueron revisados y comprendidos para poder explicar cualquier línea si se solicita.
