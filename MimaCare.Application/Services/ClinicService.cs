using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using MimaCare.Application.Common;
using MimaCare.Application.Common.Exceptions;
using MimaCare.Application.Dtos.Clinic;
using MimaCare.Application.Interface;
using MimaCare.Domain.Entities;
using MimaCare.Domain.Interfaces;
using MimaCare.Infrastructure.Repositories.Abstraction;

namespace MimaCare.Application.Services
{
    public class ClinicService : IClinicService
    {
        private readonly IClinicRepository _clinicRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IWhatsAppService _whatsApp;
        private readonly WhatsAppOptions _options;

        public ClinicService(
            IClinicRepository clinicRepository,
            IUnitOfWork unitOfWork,
            IHttpContextAccessor httpContextAccessor,
            IWhatsAppService whatsApp,
            IOptions<WhatsAppOptions> options)
        {
            _clinicRepository = clinicRepository;
            _unitOfWork = unitOfWork;
            _httpContextAccessor = httpContextAccessor;
            _whatsApp = whatsApp;
            _options = options.Value;
        }

        public async Task<ReminderSettingsDto> GetReminderSettingsAsync()
        {
            var clinic = await GetCurrentClinicAsync();

            return Map(clinic);
        }

        public async Task<ReminderSettingsDto> UpdateReminderSettingsAsync(UpdateReminderSettingsDto dto)
        {
            var clinic = await GetCurrentClinicAsync();

            clinic.ReminderEnabled = dto.Enabled;
            clinic.ReminderDaysBefore = dto.DaysBefore;

            await _unitOfWork.CommitAsync();

            return Map(clinic);
        }

        private async Task<Clinic> GetCurrentClinicAsync()
        {
            var claim = _httpContextAccessor.HttpContext?.User?.FindFirst("clinicId")?.Value;

            if (string.IsNullOrEmpty(claim) || !Guid.TryParse(claim, out var clinicId))
            {
                throw new UnauthorizedException("Clinic not found.");
            }

            var clinic = await _clinicRepository.GetByIdAsync(clinicId);

            if (clinic == null)
            {
                throw new NotFoundException("Clinic not found.");
            }

            return clinic;
        }

        private ReminderSettingsDto Map(Clinic clinic)
        {
            return new ReminderSettingsDto
            {
                ClinicId = clinic.Id,
                ClinicName = clinic.Name,
                ReminderEnabled = clinic.ReminderEnabled,
                ReminderDaysBefore = clinic.ReminderDaysBefore,
                WhatsAppEnabled = _whatsApp.IsConfigured,
                WhatsAppMode = _whatsApp.Mode,
                TimeZone = _options.TimeZone
            };
        }
    }
}
