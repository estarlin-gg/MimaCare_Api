using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimaCare.Application.Common;
using MimaCare.Application.Dtos.WhatsApp;
using MimaCare.Application.Interface;
using MimaCare.Domain.Common;
using MimaCare.Domain.Entities;
using MimaCare.Domain.Enums;
using MimaCare.Domain.Interfaces;

namespace MimaCare.Application.Services
{
    /// <summary>
    /// Interpreta la respuesta del paciente a un recordatorio y actualiza la
    /// cita: confirmar, cancelar o reprogramar (con horarios disponibles).
    /// </summary>
    public class AppointmentResponseService : IAppointmentResponseService
    {
        private const string ConfirmAction = "confirm";
        private const string CancelAction = "cancel";
        private const string RescheduleAction = "reschedule";
        private const string SlotAction = "slot";

        private readonly IAppointmentConfirmationRepository _confirmationRepository;
        private readonly IAppointmentRepository _appointmentRepository;
        private readonly IDoctorScheduleRepository _scheduleRepository;
        private readonly IWhatsAppService _whatsApp;
        private readonly IUnitOfWork _unitOfWork;
        private readonly WhatsAppOptions _options;
        private readonly ILogger<AppointmentResponseService> _logger;
        private readonly TimeZoneInfo _timeZone;

        public AppointmentResponseService(
            IAppointmentConfirmationRepository confirmationRepository,
            IAppointmentRepository appointmentRepository,
            IDoctorScheduleRepository scheduleRepository,
            IWhatsAppService whatsApp,
            IUnitOfWork unitOfWork,
            IOptions<WhatsAppOptions> options,
            ILogger<AppointmentResponseService> logger)
        {
            _confirmationRepository = confirmationRepository;
            _appointmentRepository = appointmentRepository;
            _scheduleRepository = scheduleRepository;
            _whatsApp = whatsApp;
            _unitOfWork = unitOfWork;
            _options = options.Value;
            _logger = logger;
            _timeZone = ClinicTime.Resolve(_options.TimeZone);
        }

        public async Task<AppointmentResponseResult> HandleAsync(
            WhatsAppInboundMessage message,
            CancellationToken cancellationToken = default)
        {
            var phone = PhoneNumber.Normalize(message.From, _options.DefaultCountryCode);

            if (!PhoneNumber.IsUsable(phone))
            {
                return new AppointmentResponseResult
                {
                    Handled = false,
                    Action = "none",
                    Detail = "teléfono inválido"
                };
            }

            var (action, token, slot) = ParseReply(message);

            if (string.IsNullOrEmpty(action))
            {
                await SendTextAsync(
                    phone,
                    "No entendí tu respuesta. Responde CONFIRMAR, CANCELAR o CAMBIAR para actualizar tu cita.");

                return new AppointmentResponseResult
                {
                    Handled = false,
                    Action = "help",
                    Detail = "respuesta no reconocida"
                };
            }

            AppointmentConfirmation? confirmation = null;

            if (!string.IsNullOrEmpty(token))
            {
                confirmation = await _confirmationRepository.GetByTokenAsync(token);
            }

            if (confirmation == null &&
                action is ConfirmAction or CancelAction or RescheduleAction)
            {
                confirmation = await FindPendingByPhoneAsync(phone);
            }

            if (confirmation?.Appointment == null)
            {
                await SendTextAsync(
                    phone,
                    "No encontramos una cita pendiente de confirmar con este número. " +
                    "Si necesitas ayuda, comunícate con la clínica.");

                return new AppointmentResponseResult
                {
                    Handled = false,
                    Action = action,
                    Detail = "sin cita asociada"
                };
            }

            var appointment = confirmation.Appointment;
            var today = ClinicTime.Today(_timeZone);

            // Respuesta repetida (Meta puede reintentar el webhook).
            if (confirmation.Status is ConfirmationStatus.Confirmed
                or ConfirmationStatus.Cancelled
                or ConfirmationStatus.Rescheduled)
            {
                await SendTextAsync(
                    phone,
                    BuildAlreadyAnsweredMessage(appointment, confirmation.Status));

                return new AppointmentResponseResult
                {
                    Handled = true,
                    Action = action,
                    Detail = "respuesta duplicada"
                };
            }

            if (appointment.AppointmentDate < today && action != CancelAction)
            {
                confirmation.Status = ConfirmationStatus.Expired;
                await _unitOfWork.CommitAsync();

                await SendTextAsync(
                    phone,
                    $"La cita del {ClinicTime.FormatDateTime(appointment.AppointmentDate, appointment.StartTime)} " +
                    "ya pasó. Comunícate con la clínica para agendar una nueva.");

                return new AppointmentResponseResult
                {
                    Handled = true,
                    Action = action,
                    Detail = "cita pasada"
                };
            }

            try
            {
                switch (action)
                {
                    case ConfirmAction:
                        await ConfirmAsync(appointment, confirmation, phone, message);
                        break;

                    case CancelAction:
                        await CancelAsync(appointment, confirmation, phone, message);
                        break;

                    case RescheduleAction:
                        await OfferSlotsAsync(appointment, confirmation, phone, message);
                        break;

                    case SlotAction when !string.IsNullOrEmpty(slot):
                        await ApplySlotAsync(appointment, confirmation, phone, slot);
                        break;

                    default:
                        await SendTextAsync(
                            phone,
                            "Responde CONFIRMAR, CANCELAR o CAMBIAR para actualizar tu cita.");

                        return new AppointmentResponseResult
                        {
                            Handled = false,
                            Action = action,
                            Detail = "acción no soportada"
                        };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error procesando la respuesta de WhatsApp para la cita {AppointmentId}.",
                    appointment.Id);

                await SendTextAsync(
                    phone,
                    "Ocurrió un problema al actualizar tu cita. La clínica se comunicará contigo.");

                return new AppointmentResponseResult
                {
                    Handled = false,
                    Action = action,
                    Detail = "error interno"
                };
            }

            return new AppointmentResponseResult
            {
                Handled = true,
                Action = action,
                Detail = $"cita {appointment.Id}"
            };
        }

        private async Task ConfirmAsync(
            Appointment appointment,
            AppointmentConfirmation confirmation,
            string phone,
            WhatsAppInboundMessage message)
        {
            if (appointment.Status == AppointmentStatus.Cancelled)
            {
                await SendTextAsync(
                    phone,
                    $"Tu cita del {ClinicTime.FormatDateTime(appointment.AppointmentDate, appointment.StartTime)} " +
                    "ya estaba cancelada. Si deseas otra fecha, escribe CAMBIAR.");

                return;
            }

            appointment.Status = AppointmentStatus.Confirmed;

            confirmation.Status = ConfirmationStatus.Confirmed;
            confirmation.RespondedAt = DateTime.UtcNow;
            confirmation.ResponseText = Truncate(message.ReplyId ?? message.Text, 500);

            await ExpireOtherPendingAsync(appointment.Id, confirmation.Id);
            await _unitOfWork.CommitAsync();

            await SendTextAsync(
                phone,
                $"✅ ¡Gracias! Tu cita en {appointment.Clinic?.Name ?? _options.DisplayName} " +
                $"del {ClinicTime.FormatDateTime(appointment.AppointmentDate, appointment.StartTime)} " +
                "queda confirmada. ¡Te esperamos!");
        }

        private async Task CancelAsync(
            Appointment appointment,
            AppointmentConfirmation confirmation,
            string phone,
            WhatsAppInboundMessage message)
        {
            appointment.Status = AppointmentStatus.Cancelled;

            confirmation.Status = ConfirmationStatus.Cancelled;
            confirmation.RespondedAt = DateTime.UtcNow;
            confirmation.ResponseText = Truncate(message.ReplyId ?? message.Text, 500);

            await ExpireOtherPendingAsync(appointment.Id, confirmation.Id);
            await _unitOfWork.CommitAsync();

            await SendTextAsync(
                phone,
                $"❌ Tu cita del {ClinicTime.FormatDateTime(appointment.AppointmentDate, appointment.StartTime)} " +
                "fue cancelada. Si deseas agendar en otra fecha, responde CAMBIAR.");
        }

        private async Task OfferSlotsAsync(
            Appointment appointment,
            AppointmentConfirmation confirmation,
            string phone,
            WhatsAppInboundMessage message)
        {
            appointment.Status = AppointmentStatus.RescheduleRequested;

            confirmation.Status = ConfirmationStatus.RescheduleRequested;
            confirmation.RespondedAt = DateTime.UtcNow;
            confirmation.ResponseText = Truncate(message.ReplyId ?? message.Text, 500);

            await ExpireOtherPendingAsync(appointment.Id, confirmation.Id);
            await _unitOfWork.CommitAsync();

            await SendSlotsAsync(appointment, confirmation, phone);
        }

        private async Task ApplySlotAsync(
            Appointment appointment,
            AppointmentConfirmation confirmation,
            string phone,
            string slot)
        {
            if (!TryParseSlot(slot, out var date, out var time))
            {
                await SendTextAsync(
                    phone,
                    "No pudimos leer el horario seleccionado. Escribe CAMBIAR para ver las opciones de nuevo.");
                return;
            }

            var today = ClinicTime.Today(_timeZone);

            if (date < today)
            {
                await SendSlotsAsync(appointment, confirmation, phone);
                return;
            }

            var duration = GetDuration(appointment);
            var end = time.Add(TimeSpan.FromMinutes(duration));

            var schedules = await _scheduleRepository.GetSchedulesByDoctorId(appointment.DoctorId);

            var fitsSchedule = schedules
                .Where(s => s.IsActive && s.DayOfWeek == date.DayOfWeek)
                .Any(s => time >= s.StartTime && end <= s.EndTime);

            if (!fitsSchedule)
            {
                await SendTextAsync(
                    phone,
                    "Ese horario ya no está disponible. Te muestro otras opciones.");

                await SendSlotsAsync(appointment, confirmation, phone);
                return;
            }

            var existing = await _appointmentRepository.GetByDoctorInRangeAsync(
                appointment.DoctorId,
                date,
                date);

            var taken = existing.Any(a =>
                a.Id != appointment.Id &&
                Overlaps(time, end, a.StartTime, a.EndTime));

            if (taken)
            {
                await SendTextAsync(
                    phone,
                    "Ese horario acaba de ocuparse. Te muestro otras opciones.");

                await SendSlotsAsync(appointment, confirmation, phone);
                return;
            }

            appointment.AppointmentDate = date;
            appointment.StartTime = time;
            appointment.EndTime = end;
            appointment.Status = AppointmentStatus.Confirmed;

            confirmation.Status = ConfirmationStatus.Rescheduled;
            confirmation.RespondedAt = DateTime.UtcNow;
            confirmation.ResponseText = slot;

            await ExpireOtherPendingAsync(appointment.Id, confirmation.Id);
            await _unitOfWork.CommitAsync();

            await SendTextAsync(
                phone,
                $"✅ Tu cita quedó reprogramada para el " +
                $"{ClinicTime.FormatDateTime(appointment.AppointmentDate, appointment.StartTime)} " +
                $"en {appointment.Clinic?.Name ?? _options.DisplayName}. ¡Te esperamos!");
        }

        private async Task SendSlotsAsync(
            Appointment appointment,
            AppointmentConfirmation confirmation,
            string phone)
        {
            var slots = await BuildSlotsAsync(appointment, confirmation.Token);

            if (slots.Count == 0)
            {
                await SendTextAsync(
                    phone,
                    "Por ahora no hay horarios disponibles en los próximos días. " +
                    "La clínica te contactará para coordinar una nueva fecha.");
                return;
            }

            var body =
                $"Cita actual: {ClinicTime.FormatDateTime(appointment.AppointmentDate, appointment.StartTime)}\n\n" +
                "Elige el nuevo horario que prefieras:";

            var result = await _whatsApp.SendSlotListAsync(
                phone,
                body,
                "Ver horarios",
                slots);

            if (!result.Success)
            {
                _logger.LogWarning(
                    "No se pudo enviar la lista de horarios de la cita {AppointmentId}: {Error}",
                    appointment.Id,
                    result.Error);
            }
        }

        private async Task<IReadOnlyList<WhatsAppSlotOption>> BuildSlotsAsync(
            Appointment appointment,
            string token)
        {
            var doctorId = appointment.DoctorId;

            var schedules = (await _scheduleRepository.GetSchedulesByDoctorId(doctorId))
                .Where(s => s.IsActive)
                .ToList();

            if (doctorId == Guid.Empty || schedules.Count == 0)
            {
                return Array.Empty<WhatsAppSlotOption>();
            }

            var today = ClinicTime.Today(_timeZone);
            var now = ClinicTime.Now(_timeZone);
            var lastDay = today.AddDays(Math.Max(1, _options.RescheduleSearchDays));

            var existing = await _appointmentRepository.GetByDoctorInRangeAsync(
                doctorId,
                today,
                lastDay);

            var busy = existing.Where(a => a.Id != appointment.Id).ToList();

            var duration = GetDuration(appointment);
            var step = Math.Max(5, _options.SlotStepMinutes);
            var limit = Math.Clamp(_options.MaxSlotsOffered, 1, 10);
            var notice = TimeSpan.FromMinutes(Math.Max(0, _options.MinimumNoticeMinutes));

            var doctorName = appointment.Doctor?.User == null
                ? null
                : $"{appointment.Doctor.User.FirstName} {appointment.Doctor.User.LastName}".Trim();

            var slots = new List<WhatsAppSlotOption>();

            for (var date = today; date <= lastDay && slots.Count < limit; date = date.AddDays(1))
            {
                foreach (var schedule in schedules.Where(s => s.DayOfWeek == date.DayOfWeek))
                {
                    for (var time = schedule.StartTime;
                         time.Add(TimeSpan.FromMinutes(duration)) <= schedule.EndTime;
                         time = time.Add(TimeSpan.FromMinutes(step)))
                    {
                        if (slots.Count >= limit)
                        {
                            break;
                        }

                        if (date == today && time < now.Add(notice))
                        {
                            continue;
                        }

                        var end = time.Add(TimeSpan.FromMinutes(duration));

                        var occupied = busy.Any(a =>
                            a.AppointmentDate == date &&
                            Overlaps(time, end, a.StartTime, a.EndTime));

                        if (occupied)
                        {
                            continue;
                        }

                        slots.Add(new WhatsAppSlotOption
                        {
                            Id = $"slot:{token}:{date:yyyyMMdd}{time:HHmm}",
                            Title = $"{ClinicTime.FormatShortDate(date)}, {ClinicTime.FormatTime(time)}",
                            Description = string.IsNullOrWhiteSpace(doctorName) ? null : doctorName
                        });
                    }

                    if (slots.Count >= limit)
                    {
                        break;
                    }
                }
            }

            return slots;
        }

        private async Task<AppointmentConfirmation?> FindPendingByPhoneAsync(string phone)
        {
            var since = DateTime.UtcNow.AddDays(-Math.Max(1, _options.ResponseLookbackDays));

            var candidates = await _confirmationRepository.GetRecentPendingAsync(since);

            var target = PhoneNumber.Last10(phone);

            return candidates.FirstOrDefault(c =>
                PhoneNumber.Last10(c.Patient?.Phone) == target);
        }

        private async Task ExpireOtherPendingAsync(Guid appointmentId, Guid exceptId)
        {
            var all = await _confirmationRepository.GetByAppointmentIdAsync(appointmentId);

            foreach (var other in all.Where(x =>
                         x.Id != exceptId &&
                         x.Status == ConfirmationStatus.Sent))
            {
                other.Status = ConfirmationStatus.Expired;
            }
        }

        private async Task SendTextAsync(string phone, string body)
        {
            var result = await _whatsApp.SendTextAsync(phone, body);

            if (!result.Success)
            {
                _logger.LogWarning("No se pudo responder por WhatsApp: {Error}", result.Error);
            }
        }

        private static (string? Action, string? Token, string? Slot) ParseReply(
            WhatsAppInboundMessage message)
        {
            var reply = message.ReplyId?.Trim();

            if (!string.IsNullOrEmpty(reply))
            {
                var parts = reply.Split(':');

                if (parts.Length >= 2)
                {
                    var action = parts[0].ToLowerInvariant();

                    return action switch
                    {
                        ConfirmAction or CancelAction or RescheduleAction
                            => (action, parts[1], null),

                        SlotAction when parts.Length >= 3
                            => (SlotAction, parts[1], parts[2]),

                        _ => (null, null, null)
                    };
                }
            }

            // Respuesta rápida de una plantilla: el payload es el texto del
            // botón ("Confirmar", "Cancelar", "Cambiar").
            var text = message.Text?.Trim();

            if (string.IsNullOrEmpty(text))
            {
                text = reply;
            }

            return string.IsNullOrEmpty(text)
                ? (null, null, null)
                : (DetectTextAction(text), null, null);
        }

        private static string? DetectTextAction(string text)
        {
            var value = text.ToLowerInvariant();

            if (value is "1" or "si" or "sí" or "confirmar" or "confirmo" or "confirmado")
            {
                return ConfirmAction;
            }

            if (value is "2" or "no" or "cancelar" or "cancelo" or "cancelado")
            {
                return CancelAction;
            }

            if (value is "3" or "cambiar" or "reprogramar" or "reagendar")
            {
                return RescheduleAction;
            }

            if (value.Contains("cancel"))
            {
                return CancelAction;
            }

            if (value.Contains("confirm"))
            {
                return ConfirmAction;
            }

            if (value.Contains("cambi") ||
                value.Contains("reprogram") ||
                value.Contains("reagend"))
            {
                return RescheduleAction;
            }

            return null;
        }

        private static bool TryParseSlot(string slot, out DateOnly date, out TimeOnly time)
        {
            date = default;
            time = default;

            if (string.IsNullOrWhiteSpace(slot) || slot.Length != 12)
            {
                return false;
            }

            if (!DateTime.TryParseExact(
                    slot,
                    "yyyyMMddHHmm",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var parsed))
            {
                return false;
            }

            date = DateOnly.FromDateTime(parsed);
            time = TimeOnly.FromDateTime(parsed);

            return true;
        }

        private static bool Overlaps(
            TimeOnly start,
            TimeOnly end,
            TimeOnly? otherStart,
            TimeOnly? otherEnd)
        {
            if (!otherStart.HasValue || !otherEnd.HasValue)
            {
                return false;
            }

            return start < otherEnd.Value && end > otherStart.Value;
        }

        private int GetDuration(Appointment appointment)
        {
            if (appointment.StartTime.HasValue && appointment.EndTime.HasValue)
            {
                var minutes =
                    (appointment.EndTime.Value - appointment.StartTime.Value).TotalMinutes;

                if (minutes >= 15 && minutes <= 240)
                {
                    return (int)minutes;
                }
            }

            return Math.Max(15, _options.SlotDurationMinutes);
        }

        private static string BuildAlreadyAnsweredMessage(
            Appointment appointment,
            ConfirmationStatus status)
        {
            var when = ClinicTime.FormatDateTime(appointment.AppointmentDate, appointment.StartTime);

            return status switch
            {
                ConfirmationStatus.Confirmed =>
                    $"Tu cita del {when} ya está confirmada. ¡Te esperamos!",
                ConfirmationStatus.Cancelled =>
                    $"Tu cita del {when} ya fue cancelada. Si deseas otra fecha, escribe CAMBIAR.",
                _ =>
                    $"Tu cita del {when} ya fue reprogramada. ¡Te esperamos!"
            };
        }

        private static string? Truncate(string? value, int maxLength)
            => string.IsNullOrEmpty(value) || value.Length <= maxLength
                ? value
                : value.Substring(0, maxLength);
    }
}
