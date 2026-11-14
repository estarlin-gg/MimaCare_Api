using MimaCare.Domain.Entities;
using MimaCare.Domain.Enums;

namespace MimaCare.Domain.Interfaces
{
    public interface IAppointmentConfirmationRepository
    {
        Task AddAsync(AppointmentConfirmation confirmation);

        /// <summary>Busca una solicitud por el token enviado en los botones.</summary>
        Task<AppointmentConfirmation?> GetByTokenAsync(string token);

        Task<AppointmentConfirmation?> GetLatestByAppointmentIdAsync(Guid appointmentId);

        Task<IReadOnlyList<AppointmentConfirmation>> GetByAppointmentIdAsync(Guid appointmentId);

        /// <summary>
        /// Solicitudes esperando respuesta (enviadas o en proceso de
        /// reprogramación) desde una fecha dada. Se usan para asociar
        /// respuestas de texto libre o de plantillas al paciente.
        /// </summary>
        Task<IReadOnlyList<AppointmentConfirmation>> GetRecentPendingAsync(
            DateTime sinceUtc,
            Guid? clinicId = null,
            int take = 300);

        /// <summary>Solicitudes por estado, con la cita cargada.</summary>
        Task<IReadOnlyList<AppointmentConfirmation>> GetByStatusAsync(ConfirmationStatus status);
    }
}
