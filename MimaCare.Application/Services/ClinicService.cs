using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using MimaCare.Application.Common;
using MimaCare.Application.Common.Exceptions;
using MimaCare.Application.Dtos.Clinic;
using MimaCare.Application.Interface;
using MimaCare.Domain.Common;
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
        private readonly IWhatsAppCredentialsProvider _credentialsProvider;
        private readonly ISecretProtector _secretProtector;
        private readonly WhatsAppOptions _options;

        public ClinicService(
            IClinicRepository clinicRepository,
            IUnitOfWork unitOfWork,
            IHttpContextAccessor httpContextAccessor,
            IWhatsAppService whatsApp,
            IWhatsAppCredentialsProvider credentialsProvider,
            ISecretProtector secretProtector,
            IOptions<WhatsAppOptions> options)
        {
            _clinicRepository = clinicRepository;
            _unitOfWork = unitOfWork;
            _httpContextAccessor = httpContextAccessor;
            _whatsApp = whatsApp;
            _credentialsProvider = credentialsProvider;
            _secretProtector = secretProtector;
            _options = options.Value;
        }

        public async Task<ReminderSettingsDto> GetReminderSettingsAsync()
        {
            var clinic = await GetCurrentClinicAsync();

            return MapReminderSettings(clinic);
        }

        public async Task<ReminderSettingsDto> UpdateReminderSettingsAsync(UpdateReminderSettingsDto dto)
        {
            var clinic = await GetCurrentClinicAsync();

            // Activar recordatorios exige que el plan los incluya y que la
            // clínica tenga un número de WhatsApp habilitado.
            if (dto.Enabled && !_credentialsProvider.IsEligible(clinic))
            {
                var reason = _credentialsProvider.EligibilityError(clinic);

                if (!_credentialsProvider.PlanAllowsWhatsApp(clinic))
                {
                    throw new ForbiddenException(reason);
                }

                throw new BadRequestException(reason);
            }

            clinic.ReminderEnabled = dto.Enabled;
            clinic.ReminderDaysBefore = dto.DaysBefore;

            await _unitOfWork.CommitAsync();

            return MapReminderSettings(clinic);
        }

        /// <summary>
        /// Permite a la propia clínica configurar su canal de WhatsApp
        /// (número, PhoneNumberId y token). El token se guarda cifrado.
        /// </summary>
        public async Task<ReminderSettingsDto> UpdateMyWhatsAppAsync(
            UpdateMyClinicWhatsAppDto dto)
        {
            var clinic = await GetCurrentClinicAsync();

            await UpdateClinicWhatsAppAsync(clinic.Id, new UpdateClinicWhatsAppDto
            {
                Enabled = dto.Enabled,
                Number = dto.Number,
                PhoneNumberId = dto.PhoneNumberId,
                AccessToken = dto.AccessToken
            });

            var updated = await _clinicRepository.GetByIdWithPlanAsync(clinic.Id)
                ?? throw new NotFoundException("Clinic not found.");

            return MapReminderSettings(updated);
        }

        public async Task<IReadOnlyList<ClinicWhatsAppDto>> GetAllClinicsAsync()
        {
            var clinics = await _clinicRepository.GetAllWithPlanAsync();

            return clinics.Select(MapClinicWhatsApp).ToList();
        }

        public async Task<ClinicWhatsAppDto> GetClinicWhatsAppAsync(Guid clinicId)
        {
            var clinic = await _clinicRepository.GetByIdWithPlanAsync(clinicId)
                ?? throw new NotFoundException("Clinic not found.");

            return MapClinicWhatsApp(clinic);
        }

        public async Task<ClinicWhatsAppDto> UpdateClinicWhatsAppAsync(
            Guid clinicId,
            UpdateClinicWhatsAppDto dto)
        {
            var clinic = await _clinicRepository.GetByIdWithPlanAsync(clinicId)
                ?? throw new NotFoundException("Clinic not found.");

            var phoneNumberId = dto.PhoneNumberId == null
                ? clinic.WhatsAppPhoneNumberId
                : dto.PhoneNumberId.Trim();

            if (string.IsNullOrWhiteSpace(phoneNumberId))
            {
                phoneNumberId = null;
            }

            var normalizedNumber = dto.Number == null
                ? clinic.WhatsAppNumber
                : (string.IsNullOrWhiteSpace(dto.Number)
                    ? null
                    : PhoneNumber.Normalize(dto.Number, _options.DefaultCountryCode));

            if (dto.Enabled)
            {
                if (!PhoneNumber.IsUsable(normalizedNumber))
                {
                    throw new BadRequestException(
                        "El número de WhatsApp no es válido. Usa el formato internacional, por ejemplo +1 809 555 1234.");
                }

                if (string.IsNullOrWhiteSpace(phoneNumberId))
                {
                    throw new BadRequestException(
                        "Falta el PhoneNumberId del número en Meta.");
                }

                if (string.IsNullOrWhiteSpace(dto.AccessToken) &&
                    string.IsNullOrWhiteSpace(clinic.WhatsAppAccessToken))
                {
                    throw new BadRequestException(
                        "Falta el token de Meta para habilitar el canal.");
                }
            }
            else if (!string.IsNullOrWhiteSpace(dto.Number) &&
                     !PhoneNumber.IsUsable(normalizedNumber))
            {
                throw new BadRequestException(
                    "El número de WhatsApp no es válido. Usa el formato internacional, por ejemplo +1 809 555 1234.");
            }

            if (!string.IsNullOrWhiteSpace(phoneNumberId))
            {
                var owner = await _clinicRepository
                    .GetByWhatsAppPhoneNumberIdAsync(phoneNumberId);

                if (owner != null && owner.Id != clinic.Id)
                {
                    throw new ConflictException(
                        $"El PhoneNumberId ya está asignado a la clínica {owner.Name}.");
                }
            }

            var providedToken = string.IsNullOrWhiteSpace(dto.AccessToken)
                ? null
                : dto.AccessToken.Trim();

            var plainToken = providedToken;

            if (plainToken == null && !string.IsNullOrWhiteSpace(clinic.WhatsAppAccessToken))
            {
                plainToken = _secretProtector.Unprotect(clinic.WhatsAppAccessToken);

                if (dto.Enabled && string.IsNullOrWhiteSpace(plainToken))
                {
                    throw new BadRequestException(
                        "El token guardado no se pudo descifrar (cambió WhatsApp:TokenEncryptionKey). " +
                        "Vuelve a cargar el token de Meta.");
                }
            }

            var credentialsChanged =
                providedToken != null ||
                (!string.IsNullOrWhiteSpace(phoneNumberId) &&
                 phoneNumberId != clinic.WhatsAppPhoneNumberId);

            // Validación real contra Meta: comprueba que el número y el token
            // existan y pertenezcan a la misma cuenta.
            if (dto.Enabled &&
                _options.VerifyNumberOnSave &&
                !_options.IsSimulation &&
                !string.IsNullOrWhiteSpace(plainToken) &&
                !string.IsNullOrWhiteSpace(phoneNumberId))
            {
                var info = await _whatsApp.GetPhoneNumberInfoAsync(phoneNumberId, plainToken);

                if (!info.Success)
                {
                    throw new BadRequestException(
                        $"Meta rechazó el número o el token: {info.Error}");
                }

                clinic.WhatsAppVerifiedAt = DateTime.UtcNow;
                clinic.WhatsAppVerifiedName = info.VerifiedName;

                if (!string.IsNullOrWhiteSpace(info.DisplayPhoneNumber))
                {
                    normalizedNumber = info.DisplayPhoneNumber;
                }
            }
            else if (credentialsChanged)
            {
                clinic.WhatsAppVerifiedAt = null;
                clinic.WhatsAppVerifiedName = null;
            }

            clinic.WhatsAppEnabled = dto.Enabled;
            clinic.WhatsAppNumber = string.IsNullOrWhiteSpace(normalizedNumber)
                ? null
                : normalizedNumber;
            clinic.WhatsAppPhoneNumberId = string.IsNullOrWhiteSpace(phoneNumberId)
                ? null
                : phoneNumberId;

            if (providedToken != null)
            {
                clinic.WhatsAppAccessToken = _secretProtector.Protect(providedToken);
                clinic.WhatsAppTokenUpdatedAt = DateTime.UtcNow;
            }

            if (dto.TemplateName != null)
            {
                clinic.WhatsAppTemplateName = string.IsNullOrWhiteSpace(dto.TemplateName)
                    ? null
                    : dto.TemplateName.Trim();
            }

            if (dto.TemplateLanguage != null)
            {
                clinic.WhatsAppTemplateLanguage = string.IsNullOrWhiteSpace(dto.TemplateLanguage)
                    ? null
                    : dto.TemplateLanguage.Trim();
            }

            await _unitOfWork.CommitAsync();

            return MapClinicWhatsApp(clinic);
        }

        private async Task<Clinic> GetCurrentClinicAsync()
        {
            var claim = _httpContextAccessor.HttpContext?.User?.FindFirst("clinicId")?.Value;

            if (string.IsNullOrEmpty(claim) || !Guid.TryParse(claim, out var clinicId))
            {
                throw new UnauthorizedException("Clinic not found.");
            }

            var clinic = await _clinicRepository.GetByIdWithPlanAsync(clinicId);

            if (clinic == null)
            {
                throw new NotFoundException("Clinic not found.");
            }

            return clinic;
        }

        private ReminderSettingsDto MapReminderSettings(Clinic clinic)
        {
            var planAllows = _credentialsProvider.PlanAllowsWhatsApp(clinic);
            var configured = _credentialsProvider.IsClinicConfigured(clinic);
            var eligible = _credentialsProvider.IsEligible(clinic);

            return new ReminderSettingsDto
            {
                ClinicId = clinic.Id,
                ClinicName = clinic.Name,
                PlanName = clinic.Plan?.Name,
                PlanAllowsWhatsApp = planAllows,
                ReminderEnabled = clinic.ReminderEnabled,
                ReminderDaysBefore = clinic.ReminderDaysBefore,
                ReminderActive = clinic.ReminderEnabled && eligible,
                WhatsAppEnabled = eligible,
                WhatsAppConfigured = configured,
                WhatsAppNumber = clinic.WhatsAppNumber,
                WhatsAppChannelEnabled = clinic.WhatsAppEnabled,
                WhatsAppPhoneNumberId = clinic.WhatsAppPhoneNumberId,
                HasAccessToken = !string.IsNullOrWhiteSpace(clinic.WhatsAppAccessToken),
                WhatsAppMode = _whatsApp.Mode,
                TimeZone = _options.TimeZone,
                WhatsAppIssue = eligible ? null : _credentialsProvider.EligibilityError(clinic)
            };
        }

        private ClinicWhatsAppDto MapClinicWhatsApp(Clinic clinic)
        {
            return new ClinicWhatsAppDto
            {
                ClinicId = clinic.Id,
                ClinicName = clinic.Name,
                ClinicEmail = clinic.Email,
                PlanId = clinic.PlanId,
                PlanName = clinic.Plan?.Name,
                PlanAllowsWhatsApp = _credentialsProvider.PlanAllowsWhatsApp(clinic),
                Enabled = clinic.WhatsAppEnabled,
                Number = clinic.WhatsAppNumber,
                PhoneNumberId = clinic.WhatsAppPhoneNumberId,
                HasAccessToken = !string.IsNullOrWhiteSpace(clinic.WhatsAppAccessToken),
                TokenUpdatedAt = clinic.WhatsAppTokenUpdatedAt,
                VerifiedAt = clinic.WhatsAppVerifiedAt,
                VerifiedName = clinic.WhatsAppVerifiedName,
                TemplateName = clinic.WhatsAppTemplateName,
                TemplateLanguage = clinic.WhatsAppTemplateLanguage,
                ReminderEnabled = clinic.ReminderEnabled,
                ReminderDaysBefore = clinic.ReminderDaysBefore,
                Ready = _credentialsProvider.PlanAllowsWhatsApp(clinic) &&
                        _credentialsProvider.IsClinicConfigured(clinic)
            };
        }
    }
}
