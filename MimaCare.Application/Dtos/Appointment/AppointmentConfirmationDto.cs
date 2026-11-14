using MimaCare.Domain.Enums;

namespace MimaCare.Application.Dtos.Appointment
{
    /// <summary>Historial de recordatorios de una cita.</summary>
    public class AppointmentConfirmationDto
    {
        public Guid Id { get; set; }

        public Guid AppointmentId { get; set; }

        public Guid PatientId { get; set; }

        public string PatientName { get; set; } = default!;

        public string PatientPhone { get; set; } = default!;

        public string Channel { get; set; } = "WhatsApp";

        public ConfirmationStatus Status { get; set; }

        public int Attempts { get; set; }

        public DateTime SentAt { get; set; }

        public DateTime? RespondedAt { get; set; }

        public string? ResponseText { get; set; }

        public string? ProviderMessageId { get; set; }

        public string? Error { get; set; }
    }
}
