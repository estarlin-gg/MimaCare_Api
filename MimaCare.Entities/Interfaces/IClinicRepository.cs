using MimaCare.Domain.Entities;

namespace MimaCare.Infrastructure.Repositories.Abstraction
{
    public interface IClinicRepository
    {
        Task CreateClinic(Clinic clinic);

        Task<Clinic?> GetByIdAsync(Guid id);

        Task<Clinic?> GetByIdWithPlanAsync(Guid id);

        /// <summary>Todas las clínicas con su plan (panel del Super).</summary>
        Task<IReadOnlyList<Clinic>> GetAllWithPlanAsync();

        /// <summary>Clínica dueña de un número de WhatsApp (Phone Number ID).</summary>
        Task<Clinic?> GetByWhatsAppPhoneNumberIdAsync(string phoneNumberId);
    }
}
