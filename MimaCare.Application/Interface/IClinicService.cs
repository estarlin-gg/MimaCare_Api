using MimaCare.Application.Dtos.Clinic;

namespace MimaCare.Application.Interface
{
    public interface IClinicService
    {
        Task<ReminderSettingsDto> GetReminderSettingsAsync();

        Task<ReminderSettingsDto> UpdateReminderSettingsAsync(UpdateReminderSettingsDto dto);
    }
}
