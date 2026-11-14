using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimaCare.Application.Common;
using MimaCare.Application.Common.Exceptions;
using MimaCare.Application.Dtos.Appointment;
using MimaCare.Application.Dtos.WhatsApp;
using MimaCare.Application.Interface;
using MimaCare.Domain.Common;
using MimaCare.Domain.Entities;
using MimaCare.Domain.Enums;
using MimaCare.Domain.Interfaces;
using MimaCare.Infrastructure.Constants;

namespace MimaCare.Application.Services
{
    /// <summary>
    /// Envía los recordatorios de cita por WhatsApp. Los días de anticipación
    /// los define cada clínica (Clinic.ReminderDaysBefore).
    /// </summary>
    public class AppointmentReminderService : IAppointmentReminderService
    {
        private readonly IAppointmentRepository _appointmentRepository;
        private readonly IAppointmentConfirmationRepository _confirmationRepository;
        private readonly IWhatsAppService _whatsApp;
        private readonly IWhatsAppCredentialsProvider _credentialsProvider;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly WhatsAppOptions _options;
        private readonly ILogger<AppointmentReminderService> _logger;
        private readonly TimeZoneInfo _timeZone;

        public AppointmentReminderService(
            IAppointmentRepository appointmentRepository,
            IAppointmentConfirmationRepository confirmationRepository,
            IWhatsAppService whatsApp,
            IWhatsAppCredentialsProvider credentialsProvider,
            IUnitOfWork unitOfWork,
            IHttpContextAccessor httpContextAccessor,
            IOptions<WhatsAppOptions> options,
            ILogger<AppointmentReminderService> logger)
        {
            _appointmentRepository = appointmentRepository;
            _confirmationRepository = confirmationRepository;
            _whatsApp = whatsApp;
            _credentialsProvider = credentialsProvider;
            _unitOfWork = unitOfWork;
            _httpContextAccessor = httpContextAccessor;
            _options = options.Value;
            _logger = logger;
            _timeZone = ClinicTime.Resolve(_options.TimeZone);
        }

        public async Task<int> SendDueRemindersAsync(CancellationToken cancellationToken = default)
        {
            var today = ClinicTime.Today(_timeZone);
            var lastDate = today.AddDays(Math.Max(1, _options.MaxReminderLookaheadDays));

            var appointments = await _appointmentRepository.GetPendingBetweenAsync(today, lastDate);

            var sent = 0;

            foreach (var appointment in appointments)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (appointment.Clinic == null || !appointment.Clinic.ReminderEnabled)
                {
                    continue;
                }

                if (!_credentialsProvider.IsEligible(appointment.Clinic))
                {
                    _logger.LogDebug(
                        "Cita {AppointmentId}: la clínica no puede enviar WhatsApp ({Reason}).",
                        appointment.Id,
                        _credentialsProvider.EligibilityError(appointment.Clinic));
                    continue;
                }

                var daysBefore = Math.Clamp(appointment.Clinic.ReminderDaysBefore, 0, 60);

                if (appointment.AppointmentDate != today.AddDays(daysBefore))
                {
                    continue;
                }

                var phone = PhoneNumber.Normalize(appointment.Patient?.Phone, _options.DefaultCountryCode);

                if (!PhoneNumber.IsUsable(phone))
                {
                    _logger.LogWarning(
                        "Cita {AppointmentId}: el paciente no tiene un teléfono utilizable; se omite el recordatorio.",
                        appointment.Id);
                    continue;
                }

                var latest = await _confirmationRepository.GetLatestByAppointmentIdAsync(appointment.Id);

                if (!CanSendAgain(latest))
                {
                    continue;
                }

                var confirmation = BuildConfirmation(
                    appointment,
                    (latest?.Attempts ?? 0) + 1);

                await _confirmationRepository.AddAsync(confirmation);
                await _unitOfWork.CommitAsync();

                await SendAndUpdateAsync(appointment, confirmation);

                if (confirmation.Status == ConfirmationStatus.Sent)
                {
                    sent++;
                }
            }

            await ExpireStaleAsync(today);

            return sent;
        }

        public async Task<AppointmentConfirmationDto> SendForAppointmentAsync(Guid appointmentId)
        {
            var clinicId = GetClinicId();

            var appointment = await _appointmentRepository.GetAppointmentById(appointmentId);

            if (appointment == null || appointment.ClinicId != clinicId)
            {
                throw new NotFoundException("Appointment not found.");
            }

            if (appointment.Status is AppointmentStatus.Cancelled
                or AppointmentStatus.Completed
                or AppointmentStatus.Rejected)
            {
                throw new BadRequestException(
                    "No se puede enviar el recordatorio de una cita cancelada, rechazada o completada.");
            }

            if (appointment.Clinic == null ||
                !_credentialsProvider.IsEligible(appointment.Clinic))
            {
                var reason = appointment.Clinic == null
                    ? "La cita no tiene clínica asociada."
                    : _credentialsProvider.EligibilityError(appointment.Clinic);

                if (appointment.Clinic != null &&
                    !_credentialsProvider.PlanAllowsWhatsApp(appointment.Clinic))
                {
                    throw new ForbiddenException(reason);
                }

                throw new BadRequestException(reason);
            }

            if (GetUserRoles().Contains(Roles.Doctor))
            {
                var userId = Guid.Parse(GetUserId());

                if (appointment.Doctor == null || appointment.Doctor.UserId != userId)
                {
                    throw new ForbiddenException("You can only send reminders for your own appointments.");
                }
            }

            var phone = PhoneNumber.Normalize(appointment.Patient?.Phone, _options.DefaultCountryCode);

            if (!PhoneNumber.IsUsable(phone))
            {
                throw new BadRequestException("El paciente no tiene un teléfono válido para WhatsApp.");
            }

            var latest = await _confirmationRepository.GetLatestByAppointmentIdAsync(appointment.Id);

            // Un reenvío manual invalida el recordatorio anterior pendiente.
            if (latest != null && latest.Status == ConfirmationStatus.Sent)
            {
                latest.Status = ConfirmationStatus.Expired;
            }

            var confirmation = BuildConfirmation(
                appointment,
                (latest?.Attempts ?? 0) + 1);

            await _confirmationRepository.AddAsync(confirmation);
            await _unitOfWork.CommitAsync();

            await SendAndUpdateAsync(appointment, confirmation);

            return Map(confirmation, appointment);
        }

        public async Task<IReadOnlyList<AppointmentConfirmationDto>> GetConfirmationsAsync(Guid appointmentId)
        {
            var clinicId = GetClinicId();

            var appointment = await _appointmentRepository.GetAppointmentById(appointmentId);

            if (appointment == null || appointment.ClinicId != clinicId)
            {
                throw new NotFoundException("Appointment not found.");
            }

            var confirmations = await _confirmationRepository.GetByAppointmentIdAsync(appointmentId);

            return confirmations
                .Select(x => Map(x, appointment))
                .ToList();
        }

        private async Task SendAndUpdateAsync(Appointment appointment, AppointmentConfirmation confirmation)
        {
            var request = new WhatsAppConfirmationRequest
            {
                Phone = PhoneNumber.Normalize(
                    appointment.Patient.Phone,
                    _options.DefaultCountryCode),
                Body = BuildReminderBody(appointment),
                Token = confirmation.Token,
                PatientFirstName = appointment.Patient?.FirstName ?? "paciente",
                ClinicName = appointment.Clinic?.Name ?? _options.DisplayName,
                DateText = ClinicTime.FormatDate(appointment.AppointmentDate),
                TimeText = ClinicTime.FormatTime(appointment.StartTime)
            };

            var result = await _whatsApp.SendConfirmationButtonsAsync(
                request,
                _credentialsProvider.FromClinic(appointment.Clinic));

            if (result.Success)
            {
                confirmation.Status = ConfirmationStatus.Sent;
                confirmation.ProviderMessageId = result.MessageId;
                confirmation.Error = null;

                _logger.LogInformation(
                    "Recordatorio enviado para la cita {AppointmentId} ({Mode}).",
                    appointment.Id,
                    result.Simulated ? "simulación" : "meta");
            }
            else
            {
                confirmation.Status = ConfirmationStatus.Failed;
                confirmation.Error = Truncate(result.Error, 1000);

                _logger.LogWarning(
                    "No se pudo enviar el recordatorio de la cita {AppointmentId}: {Error}",
                    appointment.Id,
                    confirmation.Error);
            }

            await _unitOfWork.CommitAsync();
        }

        private async Task ExpireStaleAsync(DateOnly today)
        {
            var open = await _confirmationRepository.GetByStatusAsync(ConfirmationStatus.Sent);

            var changed = false;

            foreach (var confirmation in open)
            {
                var appointment = confirmation.Appointment;

                if (appointment == null)
                {
                    continue;
                }

                var isPast = appointment.AppointmentDate < today;

                var isClosed = appointment.Status is AppointmentStatus.Cancelled
                    or AppointmentStatus.Completed
                    or AppointmentStatus.Rejected;

                if (isPast || isClosed)
                {
                    confirmation.Status = ConfirmationStatus.Expired;
                    changed = true;
                }
            }

            if (changed)
            {
                await _unitOfWork.CommitAsync();
            }
        }

        private bool CanSendAgain(AppointmentConfirmation? latest)
        {
            if (latest == null)
            {
                return true;
            }

            if (latest.Status == ConfirmationStatus.Failed)
            {
                return latest.Attempts < Math.Max(1, _options.MaxSendAttempts);
            }

            return false;
        }

        private AppointmentConfirmation BuildConfirmation(
            Appointment appointment,
            int attempts)
        {
            return new AppointmentConfirmation
            {
                Id = Guid.NewGuid(),
                ClinicId = appointment.ClinicId,
                AppointmentId = appointment.Id,
                PatientId = appointment.PatientId,
                Token = GenerateToken(),
                Status = ConfirmationStatus.Sent,
                Attempts = attempts,
                SentAt = DateTime.UtcNow
            };
        }

        private string BuildReminderBody(Appointment appointment)
        {
            var patientName = appointment.Patient?.FirstName ?? "paciente";
            var clinicName = appointment.Clinic?.Name ?? _options.DisplayName;
            var doctorName = BuildDoctorName(appointment);
            var branchName = appointment.Branch?.Name;

            var lines = new List<string>
            {
                $"Hola {patientName}, te recordamos tu cita en {clinicName}:",
                string.Empty,
                $"📅 {ClinicTime.FormatDate(appointment.AppointmentDate)}",
                $"🕒 {ClinicTime.FormatTime(appointment.StartTime)}"
            };

            if (!string.IsNullOrWhiteSpace(doctorName))
            {
                lines.Add($"👨‍⚕️ {doctorName}");
            }

            if (!string.IsNullOrWhiteSpace(branchName))
            {
                lines.Add($"📍 {branchName}");
            }

            lines.Add(string.Empty);
            lines.Add("¿Podrás asistir?");

            return string.Join("\n", lines);
        }

        private static string BuildDoctorName(Appointment appointment)
        {
            var user = appointment.Doctor?.User;

            return user == null
                ? string.Empty
                : $"{user.FirstName} {user.LastName}".Trim();
        }

        private static string GenerateToken()
            => Guid.NewGuid().ToString("N").Substring(0, 16);

        private static string? Truncate(string? value, int maxLength)
            => string.IsNullOrEmpty(value) || value.Length <= maxLength
                ? value
                : value.Substring(0, maxLength);

        private static AppointmentConfirmationDto Map(
            AppointmentConfirmation confirmation,
            Appointment appointment)
        {
            return new AppointmentConfirmationDto
            {
                Id = confirmation.Id,
                AppointmentId = confirmation.AppointmentId,
                PatientId = confirmation.PatientId,
                PatientName = appointment.Patient == null
                    ? string.Empty
                    : $"{appointment.Patient.FirstName} {appointment.Patient.LastName}".Trim(),
                PatientPhone = appointment.Patient?.Phone ?? string.Empty,
                Channel = "WhatsApp",
                Status = confirmation.Status,
                Attempts = confirmation.Attempts,
                SentAt = confirmation.SentAt,
                RespondedAt = confirmation.RespondedAt,
                ResponseText = confirmation.ResponseText,
                ProviderMessageId = confirmation.ProviderMessageId,
                Error = confirmation.Error
            };
        }

        private Guid GetClinicId()
        {
            var claim = _httpContextAccessor.HttpContext?.User?.FindFirst("clinicId")?.Value;

            if (string.IsNullOrEmpty(claim) || !Guid.TryParse(claim, out var clinicId))
            {
                throw new UnauthorizedException("Clinic not found.");
            }

            return clinicId;
        }

        private string GetUserId()
        {
            var claim = _httpContextAccessor.HttpContext?.User?
                .FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(claim))
            {
                throw new UnauthorizedException("User not found.");
            }

            return claim;
        }

        private List<string> GetUserRoles()
        {
            var claims = _httpContextAccessor.HttpContext?.User?
                .FindAll(System.Security.Claims.ClaimTypes.Role);

            return claims?.Select(c => c.Value).ToList() ?? new List<string>();
        }
    }
}
