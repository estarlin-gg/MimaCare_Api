using MimaCare.Domain.Common;
using MimaCare.Domain.Entities;

namespace MimaCare.Domain.Interfaces
{
    public interface IAppointmentRepository
    {
        Task CreateAppointment(Appointment appointment);

        Task<Appointment?> GetAppointmentById(Guid id);

        Task<PagedResult<Appointment>> GetAppointmentsByPatientId(Guid patientId, int page, int pageSize);
        Task<IEnumerable<Appointment>> GetAppointmentsByDoctorId(Guid doctorId);
        Task<PagedResult<Appointment>> GetAppointmentsByDoctorId(Guid doctorId, int page, int pageSize);
        Task<PagedResult<Appointment>> GetAppointmentsByClinicId(Guid clinicId, int page, int pageSize);

        /// <summary>
        /// Citas pendientes entre dos fechas (inclusive), con clínica, paciente,
        /// doctor y sucursal cargados. Lo usa el proceso de recordatorios.
        /// </summary>
        Task<IReadOnlyList<Appointment>> GetPendingBetweenAsync(DateOnly from, DateOnly to);

        /// <summary>
        /// Citas de un doctor en un rango de fechas (para calcular horarios
        /// disponibles al reprogramar).
        /// </summary>
        Task<IReadOnlyList<Appointment>> GetByDoctorInRangeAsync(Guid doctorId, DateOnly from, DateOnly to);
    }
}
