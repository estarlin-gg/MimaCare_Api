namespace MimaCare.Application.Dtos.Clinic
{
    /// <summary>Configuración actual de recordatorios de la clínica.</summary>
    public class ReminderSettingsDto
    {
        public Guid ClinicId { get; set; }

        public string ClinicName { get; set; } = default!;

        public string? PlanName { get; set; }

        /// <summary>El plan contratado incluye recordatorios por WhatsApp.</summary>
        public bool PlanAllowsWhatsApp { get; set; }

        /// <summary>La clínica eligió recibir recordatorios.</summary>
        public bool ReminderEnabled { get; set; }

        /// <summary>Días de anticipación con que se envía el recordatorio.</summary>
        public int ReminderDaysBefore { get; set; }

        /// <summary>
        /// Efectivo: el plan lo permite, la clínica lo activó y el canal está
        /// disponible.
        /// </summary>
        public bool ReminderActive { get; set; }

        /// <summary>
        /// El canal puede usarse ahora (plan + número habilitado). En modo
        /// simulación basta con que el plan lo permita.
        /// </summary>
        public bool WhatsAppEnabled { get; set; }

        /// <summary>
        /// La clínica tiene número habilitado y credenciales guardadas.
        /// </summary>
        public bool WhatsAppConfigured { get; set; }

        /// <summary>Número visible que verá el paciente.</summary>
        public string? WhatsAppNumber { get; set; }

        /// <summary>Canal de WhatsApp habilitado para la clínica.</summary>
        public bool WhatsAppChannelEnabled { get; set; }

        /// <summary>Id del número en Meta (no es un secreto).</summary>
        public string? WhatsAppPhoneNumberId { get; set; }

        /// <summary>Indica si hay un token de Meta guardado (nunca se devuelve).</summary>
        public bool HasAccessToken { get; set; }

        /// <summary>"meta" cuando envía de verdad, "simulation" cuando solo registra.</summary>
        public string WhatsAppMode { get; set; } = default!;

        public string TimeZone { get; set; } = default!;

        /// <summary>Motivo por el que el canal no está disponible (null si sí lo está).</summary>
        public string? WhatsAppIssue { get; set; }
    }
}
