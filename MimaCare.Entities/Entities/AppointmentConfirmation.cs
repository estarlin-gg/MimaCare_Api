using MimaCare.Domain.Enums;

namespace MimaCare.Domain.Entities
{
    /// <summary>
    /// Traza de cada recordatorio de confirmación que se le envía al paciente
    /// por WhatsApp. Además de servir de historial, garantiza idempotencia:
    /// un mismo recordatorio no se reenvía si ya fue respondido.
    /// </summary>
    public class AppointmentConfirmation
    {
        public Guid Id { get; set; }

        public Guid ClinicId { get; set; }

        public Clinic Clinic { get; set; }
            = default!;

        public Guid AppointmentId { get; set; }

        public Appointment Appointment { get; set; }
            = default!;

        public Guid PatientId { get; set; }

        public Patient Patient { get; set; }
            = default!;

        /// <summary>
        /// Token único que viaja en los botones del mensaje
        /// (confirm:{token}, cancel:{token}, reschedule:{token}).
        /// </summary>
        public string Token { get; set; }
            = default!;

        public ConfirmationStatus Status { get; set; }
            = ConfirmationStatus.Sent;

        /// <summary>Id del mensaje devuelto por el proveedor (wamid... en Meta).</summary>
        public string? ProviderMessageId { get; set; }

        /// <summary>Número de intento de envío para esta cita (1, 2, 3...).</summary>
        public int Attempts { get; set; }
            = 1;

        public DateTime SentAt { get; set; }
            = DateTime.UtcNow;

        public DateTime? RespondedAt { get; set; }

        /// <summary>Texto o id de la respuesta original del paciente.</summary>
        public string? ResponseText { get; set; }

        /// <summary>Detalle del fallo de envío, si lo hubo.</summary>
        public string? Error { get; set; }
    }
}
