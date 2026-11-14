using MimaCare.Application.Dtos.Appointment;

namespace MimaCare.Application.Interface
{
    public interface IAppointmentReminderService
    {
        /// <summary>
        /// Recorre las citas pendientes y envía el recordatorio a las que
        /// cumplen los días de anticipación configurados por su clínica.
        /// Devuelve cuántos mensajes se enviaron.
        /// </summary>
        Task<int> SendDueRemindersAsync(CancellationToken cancellationToken = default);

        /// <summary>Envía (o reenvía) el recordatorio de una cita concreta.</summary>
        Task<AppointmentConfirmationDto> SendForAppointmentAsync(Guid appointmentId);

        /// <summary>Historial de recordatorios de una cita de la clínica actual.</summary>
        Task<IReadOnlyList<AppointmentConfirmationDto>> GetConfirmationsAsync(Guid appointmentId);
    }
}
