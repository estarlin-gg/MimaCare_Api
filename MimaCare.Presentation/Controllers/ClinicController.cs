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

        /// <summary>
        /// La propia clínica configura el número y las credenciales de su
        /// WhatsApp. El token se guarda cifrado y nunca se devuelve.
        /// </summary>
        [HttpPut("whatsapp")]
        [Authorize(Roles = "Clinic")]
        public async Task<IActionResult> UpdateMyWhatsApp(UpdateMyClinicWhatsAppDto dto)
        {
            var settings = await _clinicService.UpdateMyWhatsAppAsync(dto);
            return Success(settings, "WhatsApp settings updated.");
        }

        /// <summary>
        /// Lista de clínicas con el estado de su WhatsApp (solo Super). Con el
        /// ID de cada clínica se configura su número y credenciales.
        /// </summary>
        [HttpGet("all")]
        [Authorize(Roles = "Super")]
        public async Task<IActionResult> GetAllClinics()
        {
            var clinics = await _clinicService.GetAllClinicsAsync();
            return Success(clinics);
        }

        /// <summary>Estado del WhatsApp de una clínica (solo Super).</summary>
        [HttpGet("{clinicId:guid}/whatsapp")]
        [Authorize(Roles = "Super")]
        public async Task<IActionResult> GetClinicWhatsApp(Guid clinicId)
        {
            var clinic = await _clinicService.GetClinicWhatsAppAsync(clinicId);
            return Success(clinic);
        }

        /// <summary>
        /// Configura el número propio de WhatsApp de la clínica. El token se
        /// guarda cifrado y nunca se devuelve en las respuestas.
        /// </summary>
        [HttpPut("{clinicId:guid}/whatsapp")]
        [Authorize(Roles = "Super")]
        public async Task<IActionResult> UpdateClinicWhatsApp(
            Guid clinicId,
            UpdateClinicWhatsAppDto dto)
        {
            var clinic = await _clinicService.UpdateClinicWhatsAppAsync(clinicId, dto);
            return Success(clinic, "WhatsApp settings updated.");
        }
    }
}
