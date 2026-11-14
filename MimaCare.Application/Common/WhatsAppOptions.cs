namespace MimaCare.Application.Common
{
    /// <summary>
    /// Configuración global del canal de WhatsApp y de los recordatorios de
    /// citas. Cada clínica tiene su propio número y credenciales (se guardan en
    /// la entidad Clinic); aquí solo están los parámetros de la plataforma.
    /// Se enlaza desde la sección "WhatsApp" de appsettings.json y se puede
    /// sobrescribir con variables de entorno (WhatsApp__Enabled, etc.).
    /// </summary>
    public class WhatsAppOptions
    {
        /// <summary>
        /// Interruptor general del canal. Si es false, no se envía nada a Meta
        /// (modo simulación: los mensajes solo se escriben en el log). Es útil
        /// en local y para apagar el canal sin borrar las credenciales.
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// Si es false, el proceso en segundo plano no corre (útil en local para
        /// no generar recordatorios automáticos).
        /// </summary>
        public bool WorkerEnabled { get; set; } = true;

        /// <summary>App Secret de Meta: valida la firma de los webhooks.</summary>
        public string AppSecret { get; set; } = string.Empty;

        /// <summary>Token que se configura en el webhook de Meta.</summary>
        public string VerifyToken { get; set; } = string.Empty;

        public string ApiVersion { get; set; } = "v21.0";

        /// <summary>Código de país que se antepone a números locales (RD = 1).</summary>
        public string DefaultCountryCode { get; set; } = "1";

        /// <summary>Zona horaria con la que se calcula "hoy" y se muestran las citas.</summary>
        public string TimeZone { get; set; } = "America/Santo_Domingo";

        /// <summary>Nombre por defecto en el pie de los mensajes.</summary>
        public string DisplayName { get; set; } = "MimaCare";

        /// <summary>
        /// Plantilla aprobada por Meta para enviar el recordatorio fuera de la
        /// ventana de 24 h. Cada clínica puede definir la suya; si no, se usa
        /// esta. Si ambas están vacías se envía un mensaje interactivo (solo
        /// válido dentro de la ventana de 24 h o en simulación).
        /// Plantilla esperada (cuerpo): "Hola {{1}}, te recordamos tu cita en
        /// {{2}} el {{3}} a las {{4}}. ¿Podrás asistir?" con botones de
        /// respuesta rápida: Confirmar / Cancelar / Cambiar.
        /// </summary>
        public string TemplateName { get; set; } = string.Empty;

        public string TemplateLanguage { get; set; } = "es";

        /// <summary>
        /// Clave con la que se cifran los tokens de Meta de cada clínica antes
        /// de guardarlos en la BD. Acepta base64 de 32 bytes o cualquier texto
        /// (se deriva con SHA-256). En producción es OBLIGATORIA: si cambia, los
        /// tokens guardados dejan de poder descifrarse y hay que volver a
        /// cargarlos.
        /// </summary>
        public string TokenEncryptionKey { get; set; } = string.Empty;

        /// <summary>
        /// Si es true, al guardar el WhatsApp de una clínica se consulta la API
        /// de Meta para comprobar que el número y el token son válidos.
        /// </summary>
        public bool VerifyNumberOnSave { get; set; } = true;

        /// <summary>Cada cuántos minutos revisa el worker si hay recordatorios por enviar.</summary>
        public int WorkerIntervalMinutes { get; set; } = 30;

        /// <summary>Hasta cuántos días hacia adelante se buscan citas pendientes.</summary>
        public int MaxReminderLookaheadDays { get; set; } = 60;

        /// <summary>Máximo de reintentos de envío por cita.</summary>
        public int MaxSendAttempts { get; set; } = 3;

        /// <summary>Días hacia adelante en los que se buscan horarios al reprogramar.</summary>
        public int RescheduleSearchDays { get; set; } = 14;

        /// <summary>Duración por defecto de un espacio cuando la cita no trae hora fin.</summary>
        public int SlotDurationMinutes { get; set; } = 30;

        /// <summary>Separación entre horarios ofrecidos.</summary>
        public int SlotStepMinutes { get; set; } = 30;

        /// <summary>Antelación mínima para ofrecer un horario (minutos).</summary>
        public int MinimumNoticeMinutes { get; set; } = 60;

        /// <summary>Máximo de horarios que se ofrecen en un mensaje (Meta permite 10).</summary>
        public int MaxSlotsOffered { get; set; } = 10;

        /// <summary>Días hacia atrás que se revisan para asociar una respuesta de texto.</summary>
        public int ResponseLookbackDays { get; set; } = 14;

        /// <summary>
        /// True cuando el canal global está apagado: no se llama a Meta y los
        /// envíos solo se registran en el log.
        /// </summary>
        public bool IsSimulation => !Enabled;

        public string Mode => IsSimulation ? "simulation" : "meta";
    }
}
