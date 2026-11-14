using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MimaCare.Application.Dtos.Clinic;
using MimaCare.Application.Interface;
using MimaCare.Presentation.Common;

namespace MimaCare.Presentation.Controllers
{
    [Route("api/clinic")]
    [ApiController]
    [Authorize(Roles = "Clinic,Super")]
    public class ClinicController : BaseController
    {
        private readonly IClinicService _clinicService;

        public ClinicController(IClinicService clinicService)
        {
            _clinicService = clinicService;
        }

        /// <summary>Configuración actual de recordatorios de la clínica.</summary>
        [HttpGet("reminders")]
        public async Task<IActionResult> GetReminders()
        {
            var settings = await _clinicService.GetReminderSettingsAsync();
            return Success(settings);
        }

        /// <summary>
        /// Define si se envían recordatorios y con cuántos días de anticipación
        /// (por ejemplo 3 días o una semana).
        /// </summary>
        [HttpPut("reminders")]
        public async Task<IActionResult> UpdateReminders(UpdateReminderSettingsDto dto)
        {
            var settings = await _clinicService.UpdateReminderSettingsAsync(dto);
            return Success(settings, "Reminder settings updated.");
        }
    }
}
