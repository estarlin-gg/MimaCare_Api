namespace MimaCare.Application.Common
{
    /// <summary>
    /// Configuración del canal de WhatsApp y de los recordatorios de citas.
    /// Se enlaza desde la sección "WhatsApp" de appsettings.json y se puede
    /// sobrescribir con variables de entorno (WhatsApp__PhoneNumberId, etc.).
    /// </summary>
    public class WhatsAppOptions
    {
        /// <summary>
        /// Interruptor general. Si es false, no se envía nada (modo simulación).
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// Si es false, el proceso en segundo plano no corre (útil en local para
        /// no generar recordatorios automáticos).
        /// </summary>
        public bool WorkerEnabled { get; set; } = true;

        /// <summary>Id del número de WhatsApp Business (Meta Cloud API).</summary>
        public string PhoneNumberId { get; set; } = string.Empty;

        /// <summary>Token permanente de la app de Meta.</summary>
        public string AccessToken { get; set; } = string.Empty;

        /// <summary>App Secret de Meta: valida la firma de los webhooks.</summary>
        public string AppSecret { get; set; } = string.Empty;

        /// <summary>Token que se configura en el webhook de Meta.</summary>
        public string VerifyToken { get; set; } = string.Empty;

        public string ApiVersion { get; set; } = "v21.0";

        /// <summary>Código de país que se antepone a números locales (RD = 1).</summary>
        public string DefaultCountryCode { get; set; } = "1";

        /// <summary>Zona horaria con la que se calcula "hoy" y se muestran las citas.</summary>
        public string TimeZone { get; set; } = "America/Santo_Domingo";

        /// <summary>Nombre que aparece en el pie de los mensajes.</summary>
        public string DisplayName { get; set; } = "MimaCare";

        /// <summary>
        /// Plantilla aprobada por Meta para enviar el recordatorio fuera de la
        /// ventana de 24 h. Si está vacía se envía un mensaje interactivo
        /// (solo válido dentro de la ventana de 24 h o en simulación).
        /// Plantilla esperada (cuerpo): "Hola {{1}}, te recordamos tu cita en
        /// {{2}} el {{3}} a las {{4}}. ¿Podrás asistir?" con botones de
        /// respuesta rápida: Confirmar / Cancelar / Cambiar.
        /// </summary>
        public string TemplateName { get; set; } = string.Empty;

        public string TemplateLanguage { get; set; } = "es";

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

        public bool IsConfigured =>
            Enabled &&
            !string.IsNullOrWhiteSpace(PhoneNumberId) &&
            !string.IsNullOrWhiteSpace(AccessToken);

        public string Mode => IsConfigured ? "meta" : "simulation";
    }
}
