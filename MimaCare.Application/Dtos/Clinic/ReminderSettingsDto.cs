namespace MimaCare.Application.Dtos.Clinic
{
    /// <summary>Configuración actual de recordatorios de la clínica.</summary>
    public class ReminderSettingsDto
    {
        public Guid ClinicId { get; set; }

        public string ClinicName { get; set; } = default!;

        public bool ReminderEnabled { get; set; }

        /// <summary>Días de anticipación con que se envía el recordatorio.</summary>
        public int ReminderDaysBefore { get; set; }

        /// <summary>Si el canal de WhatsApp está configurado (false = simulación).</summary>
        public bool WhatsAppEnabled { get; set; }

        public string WhatsAppMode { get; set; } = default!;

        public string TimeZone { get; set; } = default!;
    }
}
