namespace MimaCare.Domain.Enums
{
    /// <summary>
    /// Estado de una solicitud de confirmación enviada al paciente
    /// (por ahora, por WhatsApp).
    /// </summary>
    public enum ConfirmationStatus
    {
        /// <summary>Mensaje enviado, esperando respuesta del paciente.</summary>
        Sent = 1,

        /// <summary>El paciente confirmó la cita.</summary>
        Confirmed = 2,

        /// <summary>El paciente canceló la cita.</summary>
        Cancelled = 3,

        /// <summary>El paciente pidió cambiarla y se le ofrecieron horarios.</summary>
        RescheduleRequested = 4,

        /// <summary>El paciente eligió un nuevo horario.</summary>
        Rescheduled = 5,

        /// <summary>No se pudo entregar el mensaje al proveedor.</summary>
        Failed = 6,

        /// <summary>La cita pasó sin respuesta del paciente.</summary>
        Expired = 7
    }
}
