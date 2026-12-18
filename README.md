# MimaCare API

Backend de **MimaCare**, un sistema para clínicas odontológicas que permite gestionar clínicas, médicos (doctores), pacientes, especialidades, horarios de atención y citas, con la lógica de negocio del consultorio (validación de horarios, solapamientos de citas y cambios de estado) resuelta del lado del servidor.

- **Stack:** .NET 10 (ASP.NET Core Web API) · Entity Framework Core 10 · PostgreSQL (Npgsql) · ASP.NET Core Identity · JWT Bearer
- **Librerías clave:** FluentValidation (validación), Mapster (mapeo entidad→DTO), Scalar (documentación OpenAPI)
- **Arquitectura:** Clean Architecture en capas (Dominio → Aplicación → Infraestructura → Presentación)

---

## Características principales

- **Multi-clínica con aislamiento de datos**: cada clínica registrada administra sus propios doctores, pacientes, citas y horarios. Un usuario solo puede operar sobre los datos de la clínica a la que pertenece (aislamiento por claim `clinicId` en el JWT).
- **Planes de suscripción por clínica**: toda clínica tiene un plan obligatorio (`Básico`, `Profesional`, `Enterprise`, o planes custom creados por `Super`). Los límites se aplican sobre sucursales y doctores; las citas son ilimitadas.
- **Multi-sucursal**: cada clínica administra sucursales. Las sucursales se limitan según el plan (Básico = 1, Profesional = 3, Enterprise = ilimitadas). Los doctores pueden trabajar en **varias sucursales** (relación N–N).
- **Citas con sucursal**: cada cita registra la sucursal donde se atiende (`BranchId`) y la sucursal donde se creó (`CreatedBranchId`, por defecto igual a la de atención). Se valida que el doctor trabaje en la sucursal de la cita.
- **Roles**: `Clinic` (administrador de la clínica), `Doctor` (médico), `Super` (rol global/admin). Los endpoints se protegen por rol.
- **Autenticación completa**: registro de clínica, login, cambio de contraseña, "olvidé mi contraseña", reset de contraseña (autoservicio y por administración), y **logout con revocación de tokens** (blacklist por `jti`).
- **Gestión de doctores**: crear (con o sin contraseña; por defecto `123456`), actualizar, eliminar, consultar, resetear contraseña, asignar especialidades y configurar horarios por día de la semana.
- **Catálogo de especialidades odontológicas** (se siembra automáticamente) y asignación de especialidades por doctor.
- **Citas con reglas de negocio**:
  - Se valida que el doctor trabaje ese día y dentro de su horario (si tiene horario configurado; sin horario = disponibilidad libre).
  - No se permiten citas **solapadas** del mismo doctor (las canceladas/rechazadas no bloquean).
  - Estados: `Pending (1)`, `Confirmed (2)`, `Completed (3)`, `Cancelled (4)`, `Rejected (5)`, `RescheduleRequested (6)`.
  - Reasignación de cita a otro doctor, edición de cita y consultas por doctor/paciente/clínica o "mis citas" para el doctor.
- **Recordatorios de cita por WhatsApp**: el plan de la clínica debe incluir WhatsApp (`AllowsWhatsAppReminders`) y la clínica debe tener un número propio habilitado (el número visible lo edita la clínica; el token y el canal los administra el `Super`). Cada clínica define con cuántos días de anticipación avisar (`0–60`; por ejemplo 3 días o una semana). Un proceso en segundo plano envía el recordatorio y el paciente puede **Confirmar / Cancelar / Cambiar** desde el mismo mensaje. La respuesta actualiza la cita; si pide cambiar, el bot le ofrece los horarios libres del doctor y al elegir uno la cita se reprograma automáticamente. Ver [Recordatorios por WhatsApp](#recordatorios-por-whatsapp).
- **Paginación y búsqueda** en todos los endpoints de listado (`Page`, `PageSize` máx. 100, por defecto 10; `Search` en doctores y pacientes).
- **Respuestas uniformes** `{ statusCode, message, data, success }` gracias a un middleware global de excepciones.

---

## Arquitectura

| Capa | Proyecto | Carpeta | Responsabilidad |
|---|---|---|---|
| **Dominio** | `MimaCare.Domain` | `MimaCare.Entities/` | Entidades (`Clinic`, `SubscriptionPlan`, `Branch`, `Doctor`, `Patient`, `Appointment`, `DoctorSchedule`, `DoctorSpecialty`, `DoctorBranch`, `Specialty`, `PatientFile`, `RevokedToken`, `ApplicationUser`), enums (`AppointmentStatus`) e interfaces de repositorios. |
| **Aplicación** | `MimaCare.Application` | `MimaCare.Application/` | DTOs, servicios de negocio (`*Service`), validadores FluentValidation (`Validators/`), mapeos Mapster (`Mappers/`) y excepciones de dominio (`Common/Exceptions`). |
| **Infraestructura** | `MimaCare.Infrastructure` | `MimaCare.infrastructure/` | `MimaCareContext` (DbContext), repositorios EF Core, `UnitOfWork`, migraciones, constantes (`Roles`) y seeders (roles, especialidades, planes/sucursales). |
| **Presentación** | `MimaCare.Presentation` | `MimaCare.Presentation/` | Controladores (API), middleware de excepciones y `Program.cs` (arranque, DI, JWT, migraciones). |

> Nota: la carpeta `MimaCare.Entities/` contiene el proyecto **`MimaCare.Domain`** (los namespaces usan `MimaCare.Domain.*`), y la carpeta `MimaCare.infrastructure/` contiene el proyecto `MimaCare.Infrastructure`.

---

## Modelo de datos

Relaciones principales:

- `Clinic` 1—N `ApplicationUser`, `Doctor`, `Patient`, `Appointment`, `Branch`.
- `SubscriptionPlan` 1—N `Clinic` (`Clinic.PlanId`); toda clínica tiene plan.
- `Clinic` 1—N `Branch` (sucursales); `Doctor` N—N `Branch` (tabla puente `DoctorBranch`).
- `Appointment` → `Branch` (sucursal de **atención**) y → `Branch` (sucursal de **creación**), vía `BranchId` / `CreatedBranchId`; `Patient` puede atenderse en cualquier sucursal de la clínica.
- `ApplicationUser` (Identity, GUID) 1—1 `Doctor` (por `Doctor.UserId`).
- `Doctor` N—N `Specialty` (tabla puente `DoctorSpecialty`).
- `Doctor` 1—N `DoctorSchedule` (bloques por `DayOfWeek` con `StartTime`/`EndTime`).
- `Doctor` 1—N `Appointment`; `Patient` 1—N `Appointment`; `Patient` 1—N `PatientFile` (expedientes/carillas subidas por un usuario).
- `RevokedToken` guarda el `Jti` de los JWT revocados en logout.
- `Clinic` 1—N `AppointmentConfirmation`; `Appointment` 1—N `AppointmentConfirmation`; `Patient` 1—N `AppointmentConfirmation`. Cada fila guarda el token del mensaje, estado, intentos, respuesta y error del envío de WhatsApp.
- `Clinic.ReminderEnabled` y `Clinic.ReminderDaysBefore` configuran los recordatorios por clínica.
- `SubscriptionPlan.AllowsWhatsAppReminders` decide qué planes incluyen WhatsApp (editable por `Super`).
- `Clinic.WhatsAppEnabled`, `WhatsAppNumber`, `WhatsAppPhoneNumberId` y `WhatsAppAccessToken` guardan el número propio de cada clínica. El token se cifra con `WhatsApp:TokenEncryptionKey` y nunca se devuelve en la API.

---

## Autenticación y seguridad

- **Registro** (`register-clinic`): crea la clínica **y** su usuario administrador con rol `Clinic` de forma transaccional, además de asignarle el plan **Básico** por defecto y crear su **sucursal principal** inicial.
- **Login**: valida credenciales (y que la cuenta esté **activa**), emite un JWT con claims `Sub`, `Email`, `NameIdentifier`, `clinicId`, `Jti` y los roles del usuario. Expira a los **2 meses**. Devuelve `{ fullName, clinicName, role, token, message }`.
- **JWT**: firmado con HMAC-SHA256 usando `Jwt:Key`; valida lifetime sin tolerancia de reloj (`ClockSkew = 0`). No usa HTTPS redirect (se eliminó: el 307 hacía perder el header `Authorization`).
- **Logout / revocación**: al hacer logout se guarda el `jti` del token en `RevokedTokens`; cada request valida en `OnTokenValidated` que el token no haya sido revocado.
- **Contraseñas**:
  - Política Identity mínima: largo mínimo 6, sin requisitos de mayúsculas/dígitos/símbolos.
  - `change-password` (autenticado): cambia la contraseña con la actual.
  - `forgot-password` + `reset-password` (flujo por token): como no hay proveedor de email configurado, el token se devuelve **solo en Development** (`PasswordResetOptions.ExposeResetToken`).
  - `reset-password/{userId}` (Clinic/Super): reseteo administrativo **solo de usuarios de la misma clínica**.
  - `PUT api/Doctor/{id}/reset-password` (Clinic/Super): fuerza la contraseña `123456` y **desbloquea** la cuenta (limpia `AccessFailedCount`/`LockoutEnd`).

---

## Lógica de negocio de citas (`AppointmentService`)

1. **Crear cita** (`POST api/Appointment`):
   - El paciente **debe** pertenecer a la clínica.
   - `branchId` es **obligatorio** y debe ser una sucursal de la clínica; el doctor de la cita **debe trabajar en esa sucursal** (relación `DoctorBranch`). `createdBranchId` es opcional (por defecto = `branchId`).
   - Rol `Clinic`/`Super` debe indicar `doctorId`; rol `Doctor` crea la cita sobre su propio perfil (resuelto por `UserId` vía JWT).
   - Se valida el **horario del doctor** si existe: el día de la cita debe ser laboral (por `DayOfWeek`) y la franja debe estar dentro del bloque. Sin horario configurado = "open schedule" (sin restricción).
   - Se rechaza con `409` si el doctor ya tiene una cita **solapada** (misma fecha y franjas que se cruzan), ignorando citas Cancelled/Rejected.
   - La cita nace siempre con estado `Pending`.
2. **Cambiar estado** (`PUT {id}/status`): un doctor solo puede cambiar el estado de **sus propias** citas.
3. **Editar cita** (`PUT {id}`): re-valida paciente, horario y solapamiento (excluyendo la cita en curso).
4. **Asignar doctor** (`PUT {id}/assign-doctor`, solo Clinic/Super): reasigna la cita validando el horario del doctor destino y que este trabaje en la sucursal de la cita.
5. **Consultas**: todas por clínica con paginación; `my` devuelve las citas del doctor autenticado (o las de su clínica si el rol es Clinic/Super).

---

## API Endpoints

Convención: `Bearer` token en el header `Authorization`. Los roles entre paréntesis restringen el acceso.

### Auth — `api/Auth`

| Método | Ruta | Acceso | Descripción |
|---|---|---|---|
| POST | `/register-clinic` | Público | Registra clínica + usuario `Clinic` |
| POST | `/login` | Público | Login, devuelve JWT |
| PUT | `/change-password` | Autenticado | Cambia contraseña (con la actual) |
| POST | `/forgot-password` | Público | Genera token de reset (expuesto solo en Development) |
| POST | `/reset-password` | Público | Aplica el token + nueva contraseña |
| PUT | `/reset-password/{userId}` | Clinic, Super | Reset administrativo (misma clínica) |
| POST | `/logout` | Autenticado | Revoca el token actual |

### Doctores — `api/Doctor` (acceso Clinic/Super en todo el controlador)

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/` | Lista paginada (+`search` por nombre/email/teléfono/especialidad/licencia) |
| GET | `/specialties` | Catálogo de especialidades |
| POST | `/` | Crea doctor (password opcional, default `123456`) |
| GET | `/{doctorId}` | Detalle de doctor |
| PUT | `/{id}` | Actualiza doctor |
| DELETE | `/{id}` | Elimina doctor |
| PUT | `/{id}/reset-password` | Resetea a `123456` y desbloquea |

### Pacientes — `api/Patient` (autenticado)

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/` | Lista paginada de pacientes de la clínica |
| GET | `/{id}` | Detalle |
| POST | `/` | Crea paciente |
| PUT | `/{id}` | Actualiza |
| DELETE | `/{id}` | Elimina |

### Citas — `api/Appointment` (autenticado)

| Método | Ruta | Acceso | Descripción |
|---|---|---|---|
| GET | `/` | — | Todas las citas de la clínica (paginadas) |
| GET | `/my` | — | Citas del doctor autenticado (o de la clínica) |
| GET | `/{id}` | — | Detalle |
| POST | `/` | — | Crea cita (reglas de horario/solapamiento) |
| PUT | `/{id}` | — | Edita cita |
| PUT | `/{id}/status` | — | Cambia estado (doctor solo sus citas) |
| PUT | `/{id}/assign-doctor` | Clinic, Super | Reasigna doctor |
| GET | `/by-doctor/{doctorId}` | — | Citas de un doctor (misma clínica) |
| GET | `/by-patient/{patientId}` | — | Citas de un paciente (misma clínica) |
| POST | `/{id}/send-confirmation` | — | Envía **ahora** el recordatorio de WhatsApp de esa cita |
| GET | `/{id}/confirmations` | — | Historial de recordatorios y respuestas de la cita |

### Planes de suscripción — `api/SubscriptionPlan`

| Método | Ruta | Acceso | Descripción |
|---|---|---|---|
| GET | `/` | Clinic, Super | Catálogo de planes activos |
| GET | `/my` | Clinic, Super | Plan de mi clínica + uso actual (`plan`, `branchCount`, `doctorCount`, `canCreateBranch`, `canCreateDoctor`, `allowsWhatsAppReminders`) |
| GET | `/clinic/{clinicId}/usage` | Super | Uso de plan de **cualquier** clínica |
| POST | `/` | Super | Crea un plan (`maxBranches`/`maxDoctors` nulos = ilimitado; `allowsWhatsAppReminders` define si incluye WhatsApp) |
| PUT | `/{planId}` | Super | Actualiza un plan (incluye `allowsWhatsAppReminders`) |
| PUT | `/{clinicId}/assign` | Super | Asigna un plan a una clínica (`{ planId }`) |

### Sucursales — `api/Branch` (Clinic/Super)

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/` | Sucursales de mi clínica |
| POST | `/` | Crea sucursal (valida límite de sucursales según plan) |
| PUT | `/{branchId}` | Actualiza sucursal |
| DELETE | `/{branchId}` | Elimina (bloqueado si tiene citas asociadas) |

### Sucursales por doctor — `api/doctors/{doctorId}/branches` (Clinic/Super)

| Método | Descripción |
|---|---|
| GET | Sucursales donde trabaja el doctor |
| PUT | Reemplaza la asignación (`{ branchIds: [uuid…] }`) — valida que pertenezcan a la clínica |

Los planes por defecto: **Básico** (1 sucursal, 3 doctores), **Profesional** (3 sucursales, doctores ilimitados) y **Enterprise** (ilimitado). Al crear un doctor se puede indicar opcionalmente `branchIds` para asignarlo a sus sucursales iniciales.

### Especialidades — `api/Specialty` (Clinic/Super)

GET `/` · POST `/` · GET `/{id}` · PUT `/{id}` · DELETE `/{id}`

### Horarios — `api/doctors/{doctorId}/schedule`

| Método | Acceso | Descripción |
|---|---|---|
| GET | Autenticado | Horarios del doctor |
| PUT | Clinic, Super | Reemplaza la parrilla (cuerpo: array de `{ dayOfWeek, startTime, endTime, isActive }`) |
| DELETE | Clinic, Super | Limpia horarios → doctor en "open schedule" |

### Especialidades por doctor — `api/doctors/{doctorId}/specialties`

| Método | Acceso | Descripción |
|---|---|---|
| GET | Autenticado | Especialidades del doctor |
| PUT | Clinic, Super | Asigna especialidades (`{ specialtyIds: [uuid…] }`) |

---

## Recordatorios por WhatsApp

### Cómo funciona

1. Cada clínica debe cumplir dos requisitos: su **plan** incluye WhatsApp (`SubscriptionPlan.AllowsWhatsAppReminders`) y tiene un **número propio habilitado** (el `Super` configura el canal y el token con `PUT /api/clinic/{clinicId}/whatsapp`; la clínica puede editar su número visible con `PUT /api/clinic/whatsapp`). Después la clínica elige `ReminderEnabled` y `ReminderDaysBefore` (0–60 días).
2. `AppointmentReminderWorker` revisa cada `WhatsApp:WorkerIntervalMinutes` (30 min por defecto) las citas **Pending** a las que les toca recordatorio según su clínica. Las clínicas sin plan o sin número habilitado se omiten.
3. Se envía un mensaje con 3 botones: **Confirmar**, **Cancelar**, **Cambiar**.
4. La respuesta del paciente la procesa el webhook (`POST /api/whatsapp/webhook`):
   - **Confirmar** → la cita pasa a `Confirmed`.
   - **Cancelar** → la cita pasa a `Cancelled`.
   - **Cambiar** → la cita pasa a `RescheduleRequested` y se le envían hasta 10 horarios libres del doctor (según sus `DoctorSchedule`, sin solapamientos y con antelación mínima). Al elegir uno, la cita se mueve de fecha/hora y queda `Confirmed`.
5. Cada envío queda auditado en `AppointmentConfirmations` (estado, intentos, respuesta, id del mensaje) y evita reenvíos.
6. Si el paciente escribe texto libre (`1`, `si`, `confirmar`, `2`, `no`, `cancelar`, `3`, `cambiar`…), se asocia al último recordatorio pendiente de su teléfono.

Los teléfonos se normalizan con `WhatsApp:DefaultCountryCode` (`809-555-1234` → `18095551234`).

### Simulación (sin credenciales)

`WhatsApp:Enabled=false` activa el **modo simulación**: no llama a Meta, escribe el mensaje completo en el log y el flujo funciona igual (se crean las confirmaciones y el webhook procesa respuestas). En `appsettings.Development.json` ya viene desactivado, así se prueba todo en local sin credenciales. `WhatsApp:WorkerEnabled=false` desactiva solo el envío automático (el envío manual y el webhook siguen funcionando).

En producción `WhatsApp:Enabled=true`: cada envío usa el número y el token de la clínica. Si una clínica no está configurada, el worker la omite y el envío manual responde con un error claro.

### Configuración

| Variable | Descripción |
|---|---|
| `WhatsApp__Enabled` | Interruptor global. `false` = simulación (solo log). En producción: `true`. |
| `WhatsApp__AppSecret` | App Secret; si está, se valida `X-Hub-Signature-256` en el webhook. |
| `WhatsApp__VerifyToken` | Token que se configura en el webhook de Meta. |
| `WhatsApp__TokenEncryptionKey` | Clave para cifrar los tokens de Meta de cada clínica. **Obligatoria en producción**; si cambia, hay que volver a cargar los tokens. Acepta base64 de 32 bytes o cualquier texto (se deriva con SHA-256). |
| `WhatsApp__VerifyNumberOnSave` | Si es `true`, al guardar el WhatsApp de una clínica se valida el número y el token contra Meta. |
| `WhatsApp__TemplateName` | Plantilla global. Cada clínica puede definir la suya; si ninguna existe, se envía el mensaje interactivo (válido en simulación o dentro de la ventana de 24 h). |
| `WhatsApp__TemplateLanguage` | Idioma de la plantilla (`es` por defecto). |
| `WhatsApp__WorkerEnabled` | `false` desactiva el worker. |
| `WhatsApp__WorkerIntervalMinutes` | Frecuencia del worker (30 por defecto, mínimo 1). |
| `WhatsApp__TimeZone` | Zona para "hoy" y para formatear la cita (`America/Santo_Domingo`). |
| `WhatsApp__DefaultCountryCode` | Código que se antepone a teléfonos locales (`1` = RD). |

Valores por defecto (no secretos): `ApiVersion` (`v21.0`), `DisplayName`, `MaxSendAttempts` (3), `RescheduleSearchDays` (14), `SlotStepMinutes`, `MinimumNoticeMinutes` (60), `MaxSlotsOffered` (10).

El número y las credenciales **no** van en variables de entorno: son por clínica y se guardan en la BD.

### Configurar Meta (producción)

1. Crea una app en [Meta for Developers](https://developers.facebook.com/) y agrega el producto **WhatsApp**. La app de la plataforma debe tener acceso a la WABA de cada clínica (agrega cada número a la app o usa un System User con acceso a todas).
2. Webhook: URL `https://<tu-servicio>.onrender.com/api/whatsapp/webhook`, verify token = `WhatsApp__VerifyToken`, y suscribe el campo **messages**. Copia el **App Secret** a `WhatsApp__AppSecret`.
3. Para cada clínica, un `Super` carga su número con `PUT /api/clinic/{clinicId}/whatsapp`:
   ```json
   {
     "enabled": true,
     "number": "+1 809 555 1234",
     "phoneNumberId": "123456789012345",
     "accessToken": "<token de Meta con acceso a esa WABA>",
     "templateName": "recordatorio_cita",
     "templateLanguage": "es"
   }
   ```
   Si `WhatsApp__VerifyNumberOnSave=true`, la API consulta Meta antes de guardar y rechaza números/tokens inválidos.
4. **Plantilla (obligatoria para recordatorios proactivos):** Meta solo permite mensajes libres dentro de las 24 h posteriores al último mensaje del paciente. Créala en la WABA de cada clínica con:
   - Cuerpo: `Hola {{1}}, te recordamos tu cita en {{2}} el {{3}} a las {{4}}. ¿Podrás asistir?`
   - Botones de respuesta rápida: `Confirmar`, `Cancelar`, `Cambiar`.
   - Si la clínica no define `templateName`, se usa `WhatsApp__TemplateName`. Si tampoco existe, se envía el mensaje interactivo.
5. Asigna a la clínica un plan con `allowsWhatsAppReminders=true` (`PUT /api/subscriptionplan/{planId}`) y activa los recordatorios con `PUT /api/clinic/reminders`.

> En el **plan free** de Render el servicio se duerme tras 15 min sin tráfico, así que el worker solo envía mientras está despierto. Para recordatorios puntuales puedes llamar `POST /api/whatsapp/reminders/run` (rol `Super`) o usar un plan pago.

### Endpoints

| Método | Ruta | Acceso | Descripción |
|---|---|---|---|
| GET | `/api/clinic/reminders` | Clinic, Super | Configuración de recordatorios + estado del canal |
| PUT | `/api/clinic/reminders` | Clinic, Super | `{ "enabled": true, "daysBefore": 3 }` (0–60). Falla si el plan no incluye WhatsApp o la clínica no tiene número habilitado |
| PUT | `/api/clinic/whatsapp` | Clinic | Edita el número visible de WhatsApp de la propia clínica (el token y el canal los administra el Super) |
| GET | `/api/clinic/all` | Super | Clínicas con el estado de su WhatsApp |
| GET | `/api/clinic/{clinicId}/whatsapp` | Super | Número y estado (el token nunca se devuelve) |
| PUT | `/api/clinic/{clinicId}/whatsapp` | Super | Configura número, `phoneNumberId`, token y plantilla |
| GET | `/api/whatsapp/status` | Autenticado | `{ enabled, mode, timeZone, workerEnabled, planGated }` |
| GET | `/api/whatsapp/webhook` | Público | Verificación de Meta (`hub.challenge`) |
| POST | `/api/whatsapp/webhook` | Público | Respuestas del paciente |
| POST | `/api/whatsapp/reminders/run` | Super | Ejecuta el envío de recordatorios pendientes ahora |

### Probar en local (simulación)

```bash
# 1. Envía el recordatorio de una cita (la respuesta incluye el historial)
curl -X POST http://localhost:5097/api/appointment/<id>/send-confirmation \
  -H "Authorization: Bearer <token>"

# 2. Simula la pulsación de "Confirmar" (el token sale en el log de simulación)
curl -X POST http://localhost:5097/api/whatsapp/webhook \
  -H "Content-Type: application/json" \
  -d '{"object":"whatsapp_business_account","entry":[{"changes":[{"field":"messages","value":{"metadata":{"phone_number_id":"<phoneNumberId de la clínica>"},"messages":[{"from":"18095551234","id":"wamid.TEST","type":"interactive","interactive":{"type":"button_reply","button_reply":{"id":"confirm:<token>","title":"Confirmar"}}}]}}]}]}'
```

`metadata.phone_number_id` identifica la clínica que recibió el mensaje: es obligatorio para las respuestas de texto libre o de plantilla (las que no traen token). En simulación puedes omitirlo si la respuesta trae el token del botón.

---

## Paginación y formato de respuesta

- Parámetros query en los endpoints de listado: `page` (default 1), `pageSize` (default 10, máx 100) y `search` (doctores/pacientes).
- Respuesta paginada en `data`: `{ items, page, pageSize, totalCount, totalPages }`.
- Envoltorio de respuestas (controladores `BaseController` y middleware):

```jsonc
// Éxito
{ "statusCode": 200, "message": "Success", "data": { ... }, "success": false }

// Error (middleware global)
{ "statusCode": 400, "message": "...", "data": null, "success": false }
```

> Los endpoints del módulo Auth devuelven el DTO directamente (`AuthResponseDto`, p. ej. `{ fullName, clinicName, role, token, message }`).

Días de semana (horarios/citas): `DayOfWeek` como `0 = Sunday … 6 = Saturday`.

---

## Configuración

La configuración se resuelve por capas (ASP.NET Core: `appsettings.json` → `appsettings.{Environment}.json` → variables de entorno, con separador `__`).

**`appsettings.json` no contiene credenciales** (van vacías), para que nunca se filtren al repositorio:

```jsonc
{
  "ConnectionStrings": { "DefaultConnection": "" },
  "Jwt": { "Key": "" },
  "AllowedHosts": "*"
}
```

| Entorno | Origen de `ConnectionStrings:DefaultConnection` y `Jwt:Key` |
|---|---|
| **Desarrollo local** (`dotnet run`) | `appsettings.Development.json` (PostgreSQL local `localhost:5432`) |
| **Desarrollo con Docker** | `.env` local (nunca commiteado) → interpola el `docker-compose.yml` |
| **Producción (Supabase)** | **Variables de entorno** de la plataforma de despliegue (no del repo) |

### Producción: Supabase (PostgreSQL gestionado) + Render

La API usa **PostgreSQL local en desarrollo** y **[Supabase](https://supabase.com) en producción** (y en Render). Como Supabase es PostgreSQL, la API funciona igual: solo cambia la cadena de conexión.

#### ⚠️ Conexión directa vs pooler (importante)

Supabase publica dos formas de conectarse:

| Forma | Host | Puerto | IPv4 | Migraciones EF Core |
|---|---|---|---|---|
| Direct connection | `db.<ref>.supabase.co` | 5432 | ❌ **solo IPv6** | Sí |
| Pooler – session mode | `aws-1-<region>.pooler.supabase.com` | 5432 | ✅ | Sí |
| Pooler – transaction mode | `aws-1-<region>.pooler.supabase.com` | 6543 | ✅ | No recomendado |

**Render no tiene salida IPv6**, así que la conexión directa `db.<ref>.supabase.co` **no funciona** desde Render (error de red inalcanzable). Hay que usar el **pooler en session mode (5432)**.

En el pooler el usuario lleva el `project-ref`:

```
SUPABASE_DB_HOST=aws-1-<region>.pooler.supabase.com      # NO commitear valores reales
SUPABASE_DB_PORT=5432                  # session mode (soporta migraciones)
SUPABASE_DB_NAME=postgres
SUPABASE_DB_USER=postgres.<project-ref>   # postgres.<project-ref>
SUPABASE_DB_PASSWORD=<db-password>
```

El host exacto está en el dashboard: **Connect → Connection pooling → Session mode**.

#### Resolución de la configuración en `Program.cs`

`AppConfiguration.Apply(...)` normaliza el entorno antes de registrar los servicios, en este orden:

1. `ConnectionStrings:DefaultConnection` (o `ConnectionStrings__DefaultConnection`).
2. `DATABASE_URL` en formato URI (`postgresql://usuario:pass@host:puerto/db`) — lo define automáticamente Render si se le asocia una base de datos.
3. Variables `SUPABASE_DB_*` (se construye la cadena con `SSL Mode=Require`; el `NpgsqlConnectionStringBuilder` escapa la contraseña, así que admite caracteres especiales).

Para la firma de los JWT: `Jwt__Key` → `SUPABASE_JWT_SECRET` → clave de desarrollo (solo en Development). En producción es **obligatorio** definir `Jwt__Key`: la API **falla al arrancar con un mensaje claro** si falta o si tiene menos de 32 caracteres (HS256 exige 256 bits).

### 🔐 Secretos y credenciales

Regla: **las credenciales nunca están en archivos del repositorio** (`appsettings*.json` solo tienen valores locales/vacíos).

| Entorno | Dónde viven los secretos | Cómo se leen |
|---|---|---|
| **Desarrollo local** (`dotnet run`) | `appsettings.Development.json` (PostgreSQL local) y, si necesitas Supabase, **user-secrets** | `dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=...;Password=..."` |
| **Docker local** | `.env` (chmod 600, ignorado por git) | `docker compose --env-file .env ...` |
| **Producción (Render)** | **Environment variables del servicio** (nunca en el repo) | El contenedor las recibe en runtime |

**En Render solo hace falta UN secreto: `SUPABASE_DB_PASSWORD`.** Host, puerto, base y usuario **no son secretos** y tienen valores por defecto en `appsettings.json` (sección `Supabase`), así que el despliegue no depende de acordarse de 4 variables más. Todo es sobrescribible con las variables `SUPABASE_DB_*` o `Supabase__*` si algún día cambias de proyecto en Supabase.

`dotnet user-secrets` guarda valores fuera del repo (`~/.microsoft/usersecrets/...`) y tiene prioridad sobre `appsettings.Development.json`, así que es la forma recomendada de probar Supabase sin tocar archivos versionados:

```bash
cd MimaCare.Presentation
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=aws-1-<region>.pooler.supabase.com;Port=5432;Database=postgres;Username=postgres.<ref>;Password=<pass>;SSL Mode=Require"
dotnet user-secrets set "Jwt:Key" "<clave-de-32+-caracteres>"
```

Otras protecciones activas:
- `.gitignore` ignora `.env` y **cualquier variante** (`.env*`, `.env.production`…), `secrets.json` y `Scripts/`.
- `.dockerignore` excluye `.env`, `.env.*` y `Scripts/`: los secretos no entran en la imagen.
- El arranque registra el destino de la BD **sin contraseña** (`Entorno Production | Base de datos host:puerto/db (usuario X)`), útil para depurar despliegues.
- `EnableSensitiveDataLogging` y los detalles de error de Npgsql están desactivados: las consultas y la contraseña no se registran en logs.
- `Scripts/` (siembra local) **ya no se versiona**: contenía contraseñas de usuarios de prueba. Si esos usuarios existen todavía, cámbiales la contraseña.

### Cuenta demo

En la base de datos de Supabase queda creada la clínica demo con plan **Enterprise** (el `SubscriptionPlanSeeder` se lo asigna automáticamente por su email):

| Email | Contraseña | Clínica | Plan |
|---|---|---|---|
| `mimacare@gmail.com` | `123456` | MimaCare | Enterprise |

> ⚠️ Es una cuenta de demostración: cámbiale la contraseña (o bórrala) antes de usar el sistema con datos reales.

### Despliegue en Render

El repositorio incluye `render.yaml` (Blueprint). Opción recomendada:

1. Render → **New +** → **Blueprint** → conecta `MimaCare_Api` (usa `render.yaml`).
2. Cuando lo pida, pega **`SUPABASE_DB_PASSWORD`** (la contraseña de la base de datos de Supabase). Es la **única** variable obligatoria: el host/puerto/base/usuario vienen de `appsettings.json` y `Jwt__Key` la genera Render.
3. Deploy. El contenedor escucha en `$PORT` (o 8080) y expone `/health`, que Render usa como health check.

Si creas el servicio **a mano** (Web Service → Language **Docker** → Dockerfile `./Dockerfile`), define en *Environment*:

| Variable | Valor |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `SUPABASE_DB_PASSWORD` | *(contraseña de Supabase — secreto)* |
| `Jwt__Key` | Cadena aleatoria de 32+ caracteres (o déjala que la genere Render) |
| `SuperUser__Email` | Email del usuario **Super** que administra planes y WhatsApp |
| `SuperUser__Password` | Contraseña de ese usuario (secreto) |
| `WhatsApp__AppSecret` | App Secret de Meta (secreto, para validar el webhook) |

Y en *Advanced → Health Check Path*: `/health`. Opcionalmente puedes sobreescribir `SUPABASE_DB_HOST`, `SUPABASE_DB_PORT`, `SUPABASE_DB_NAME` y `SUPABASE_DB_USER`.

> Si defines `SuperUser__Email` y `SuperUser__Password`, la API crea ese usuario con rol `Super` al arrancar (o promueve uno existente). Es necesario para configurar el número de WhatsApp de cada clínica.

> **No definas `PORT`**: Render la inyecta y el contenedor la respeta.

Al primer arranque la API aplica **las migraciones y todos los seeders** contra Supabase (roles, especialidades, planes, sucursal por defecto). Por eso no hace falta correr nada a mano; si prefieres hacerlo antes desde tu máquina:

```bash
# Con el .env apuntando al pooler de Supabase
docker compose -f docker-compose.supabase.yml up -d --build
```

Alternativa en el dashboard de Render (sin Blueprint): crear un **Web Service** con runtime **Docker** (`Dockerfile` en la raíz) y definir las env vars `ASPNETCORE_ENVIRONMENT=Production`, `SUPABASE_DB_*`, `SUPABASE_DB_PASSWORD` y `Jwt__Key`.

Consideraciones para producción:
- `ASPNETCORE_ENVIRONMENT` debe ser `Production` para no exponer `/scalar` ni el token de reset de contraseña.
- **CORS: abierto para cualquier origen** (por defecto). La API responde con el `Origin` de la petición, así que funciona desde cualquier frontend, dominio o puerto (`localhost:5173`, Vercel, Netlify, una app móvil vía webview…). Esto no expone sesiones porque la autenticación va por **Bearer token** (no cookies). Si algún día quieres restringirlo, define `Cors__AllowedOrigins=https://tu-frontend.com,http://localhost:5173` (lista exacta, sin barra final).
- RLS en Supabase: el aislamiento multi-clínica ya lo hace la API (claim `clinicId`); si además habilitas RLS en tablas, configura las policies con la misma regla.
- El pooler de Supabase tiene límite de conexiones (session mode): no hace falta tunear nada, EF Core abre las que necesita.

En `Program.cs`:
- Identity con requisitos mínimos de contraseña.
- `Jwt:Key` se usa para firmar/validar el token.
- En **Development** se exponen OpenAPI y **Scalar** (`/scalar`) y el token de `forgot-password`.

---

## Ejecución

Requisitos: .NET SDK 10 y PostgreSQL corriendo.

```bash
# 1. Compilar
dotnet build MimaCare.sln

# 2. Ejecutar la API (aplica migraciones automáticamente)
dotnet run --project MimaCare.Presentation
```

Al arrancar, la aplicación:
1. Aplica las migraciones pendientes (`Database.MigrateAsync()`), **con reintentos** ante fallos transitorios de red (5 intentos, 5 s entre ellos) — útil con el pooler de Supabase. Si la BD ya tiene tablas creadas por otro medio (por ejemplo al aplicar `MimaCare.infrastructure/migration_script.sql` a mano), marca todas las migraciones definidas como aplicadas y continúa (evita el error `42P07`).
2. Siembra los roles `Super`, `Clinic` y `Doctor` (`RoleSeeder`).
3. Siembra el catálogo de **10 especialidades odontológicas** (`SpecialtySeeder`).
4. `SubscriptionPlanSeeder`: garantiza los 3 planes por defecto, asigna un plan a toda clínica sin plan (y **Enterprise** a la clínica demo `mimacare@gmail.com`), crea una **sucursal por defecto** para clínicas sin sucursales y vincula cada doctor a la sucursal de su clínica. Idempotente.

La API queda en **`http://localhost:5097`** y la documentación en **`http://localhost:5097/scalar`** (Development).

Endpoints de infraestructura:
- `GET /health` — health check (usado por Render): `{ "status": "ok", "database": "up" }`, o `503` si la BD no responde.

> No hay redirección HTTPS por diseño (ver sección de seguridad).

### Migraciones (⚠️ regeneradas)

`InitialCreate` se regeneró el 2026-10-17: la versión anterior se había generado cuando el proyecto usaba SQLite (`TYPE TEXT` / `INTEGER`) mientras el modelo ya era PostgreSQL (`uuid`, `text`, `boolean`), lo que impedía crear las FK en una base nueva (`42804: foreign key constraint cannot be implemented`). Ahora hay una sola migración `20261017193334_InitialCreate` coherente con el modelo.

Consecuencia: **una base local creada con las migraciones anteriores queda desincronizada** (sus IDs son `text`). Al ser datos de desarrollo, lo más simple es recrearla:

```sql
-- en la BD local de desarrollo
DROP SCHEMA public CASCADE;
CREATE SCHEMA public;
```

y volver a arrancar la API (vuelve a migrar y sembrar todo). Si prefieres conservar los datos, aplica el cambio de tipos a mano o expórtalos/impórtalos con `Scripts/`.

---

## Scripts de datos (locales)

La carpeta `Scripts/` (sin subir al repositorio) contiene:

- `seed_directo.sql` — siembra directa por SQL: especialidades por doctor, horarios, 10 pacientes y 20 citas odontológicas con fechas en días laborables. Idempotente.
- `seed_via_api.ps1` — misma siembra pero **completamente por API** (flujo real: login → especialidades → doctores → horarios → pacientes → citas → estados → reasignación → edición → login de doctor).
- `seed_planes.sql` — aplicación de la lógica de `SubscriptionPlanSeeder` por SQL (planes, plan Enterprise para la clínica demo, sucursal por defecto y vinculación de doctores a sucursal). Idempotente.
- `seed_test_data.sql` — versión anterior de siembra SQL.

---

## Docker

El repositorio incluye `Dockerfile` (multi-stage .NET 10) y `docker-compose.yml` con dos servicios: **`db`** (PostgreSQL 17) y **`api`** (la API, que aplica migraciones y seeders al arrancar).

Las credenciales **no van en el YAML**: el compose interpola variables de entorno de un archivo **`.env`** local.

1. Crear el entorno local desde la plantilla (editar con valores reales):

   ```bash
   copy .env.example .env
   ```

   Mínimo: `POSTGRES_PASSWORD` y `JWT_KEY` (clave de firma del JWT, se usa `Jwt__Key` en el contenedor). Si ya tienes PostgreSQL local en el puerto 5432, el contenedor de BDs expone el `5433` (`POSTGRES_PORT_EXTERNO`) para no chocar; los servicios internos se hablan por la red de compose (`db:5432`).

2. Levantar (postgres + API en `http://localhost:5097`, docs en `/scalar`):

   ```bash
   docker compose up --build -d
   ```

3. Detener / ver logs:

   ```bash
   docker compose down
   docker compose logs -f api
   ```

> `.env` está en `.gitignore` (nunca se sube); `.env.example` es la plantilla. La API en el contenedor lee `ConnectionStrings__DefaultConnection` y `Jwt__Key` desde el entorno (convención de configuración de ASP.NET, separador `__`), por lo que `appsettings.json` conserva los valores locales de desarrollo.

---

## Repositorio

- GitHub: `https://github.com/estarlin-gg/MimaCare_Api.git`
- Rama por defecto: `master`