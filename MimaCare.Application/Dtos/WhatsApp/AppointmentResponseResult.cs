namespace MimaCare.Application.Dtos.WhatsApp
{
    /// <summary>Qué hizo el sistema con un mensaje entrante del paciente.</summary>
    public class AppointmentResponseResult
    {
        public bool Handled { get; set; }

        /// <summary>confirm | cancel | reschedule | slot | help | none</summary>
        public string Action { get; set; } = "none";

        /// <summary>Detalle para el log (nunca incluye datos sensibles).</summary>
        public string Detail { get; set; } = string.Empty;
    }
}
