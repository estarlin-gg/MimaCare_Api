namespace MimaCare.Domain.Enums
{
    public enum AppointmentStatus
    {
        Pending = 1,
        Confirmed = 2,
        Completed = 3,
        Cancelled = 4,
        Rejected = 5,

        /// <summary>
        /// El paciente solicitó cambiar la cita (por ejemplo, respondiendo
        /// "Cambiar" al recordatorio de WhatsApp). Queda pendiente de que
        /// elija un nuevo horario o de que la clínica la reprograme.
        /// </summary>
        RescheduleRequested = 6
    }
}
