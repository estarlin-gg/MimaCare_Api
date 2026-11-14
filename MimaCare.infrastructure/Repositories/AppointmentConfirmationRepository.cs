using Microsoft.EntityFrameworkCore;
using MimaCare.Domain.Entities;
using MimaCare.Domain.Enums;
using MimaCare.Domain.Interfaces;
using MimaCare.Infrastructure.Context;

namespace MimaCare.Infrastructure.Repositories
{
    public class AppointmentConfirmationRepository : IAppointmentConfirmationRepository
    {
        private readonly MimaCareContext _context;

        public AppointmentConfirmationRepository(MimaCareContext context)
        {
            _context = context;
        }

        public async Task AddAsync(AppointmentConfirmation confirmation)
        {
            await _context.AppointmentConfirmations.AddAsync(confirmation);
        }

        public async Task<AppointmentConfirmation?> GetByTokenAsync(string token)
        {
            return await BaseQuery()
                .FirstOrDefaultAsync(x => x.Token == token);
        }

        public async Task<AppointmentConfirmation?> GetLatestByAppointmentIdAsync(Guid appointmentId)
        {
            return await _context.AppointmentConfirmations
                .Where(x => x.AppointmentId == appointmentId)
                .OrderByDescending(x => x.SentAt)
                .FirstOrDefaultAsync();
        }

        public async Task<IReadOnlyList<AppointmentConfirmation>> GetByAppointmentIdAsync(Guid appointmentId)
        {
            return await _context.AppointmentConfirmations
                .Include(x => x.Patient)
                .Where(x => x.AppointmentId == appointmentId)
                .OrderByDescending(x => x.SentAt)
                .ToListAsync();
        }

        public async Task<IReadOnlyList<AppointmentConfirmation>> GetRecentPendingAsync(
            DateTime sinceUtc,
            Guid? clinicId = null,
            int take = 300)
        {
            return await BaseQuery()
                .Where(x =>
                    (x.Status == ConfirmationStatus.Sent ||
                     x.Status == ConfirmationStatus.RescheduleRequested) &&
                    x.SentAt >= sinceUtc &&
                    (clinicId == null || x.ClinicId == clinicId))
                .OrderByDescending(x => x.SentAt)
                .Take(take)
                .ToListAsync();
        }

        public async Task<IReadOnlyList<AppointmentConfirmation>> GetByStatusAsync(ConfirmationStatus status)
        {
            return await _context.AppointmentConfirmations
                .Include(x => x.Appointment)
                .Where(x => x.Status == status)
                .ToListAsync();
        }

        private IQueryable<AppointmentConfirmation> BaseQuery()
        {
            return _context.AppointmentConfirmations
                .Include(x => x.Patient)
                .Include(x => x.Clinic)
                .Include(x => x.Appointment)
                    .ThenInclude(a => a.Clinic)
                .Include(x => x.Appointment)
                    .ThenInclude(a => a.Patient)
                .Include(x => x.Appointment)
                    .ThenInclude(a => a.Doctor)
                        .ThenInclude(d => d.User)
                .Include(x => x.Appointment)
                    .ThenInclude(a => a.Branch);
        }
    }
}
