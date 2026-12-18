using MimaCare.Application.Dtos.Clinic;

namespace MimaCare.Application.Interface
{
    public interface IClinicService
    {
        Task<ReminderSettingsDto> GetReminderSettingsAsync();

        Task<ReminderSettingsDto> UpdateReminderSettingsAsync(UpdateReminderSettingsDto dto);

        Task<ReminderSettingsDto> UpdateMyWhatsAppAsync(UpdateMyClinicWhatsAppDto dto);

        /// <summary>Todas las clínicas con el estado de su WhatsApp (Super).</summary>
        Task<IReadOnlyList<ClinicWhatsAppDto>> GetAllClinicsAsync();

        /// <summary>Estado del WhatsApp de una clínica (Super).</summary>
        Task<ClinicWhatsAppDto> GetClinicWhatsAppAsync(Guid clinicId);

        /// <summary>Configura el número y las credenciales de Meta (Super).</summary>
        Task<ClinicWhatsAppDto> UpdateClinicWhatsAppAsync(
            Guid clinicId,
            UpdateClinicWhatsAppDto dto);
    }
}
