namespace MimaCare.Application.Dtos.Clinic
{
    /// <summary>
    /// Configuración del canal de WhatsApp de una clínica. Solo la usa el Super.
    /// El token nunca se devuelve: el DTO de lectura solo indica si existe.
    /// </summary>
    public class ClinicWhatsAppDto
    {
        public Guid ClinicId { get; set; }

        public string ClinicName { get; set; } = default!;

        public string ClinicEmail { get; set; } = default!;

        public Guid? PlanId { get; set; }

        public string? PlanName { get; set; }

        public bool PlanAllowsWhatsApp { get; set; }

        /// <summary>Canal habilitado por el Super para esta clínica.</summary>
        public bool Enabled { get; set; }

        /// <summary>Número visible (formato internacional).</summary>
        public string? Number { get; set; }

        public string? PhoneNumberId { get; set; }

        public bool HasAccessToken { get; set; }

        public DateTime? TokenUpdatedAt { get; set; }

        public DateTime? VerifiedAt { get; set; }

        public string? VerifiedName { get; set; }

        public string? TemplateName { get; set; }

        public string? TemplateLanguage { get; set; }

        public bool ReminderEnabled { get; set; }

        public int ReminderDaysBefore { get; set; }

        /// <summary>Puede enviar ahora: plan + número + credenciales.</summary>
        public bool Ready { get; set; }
    }
}
