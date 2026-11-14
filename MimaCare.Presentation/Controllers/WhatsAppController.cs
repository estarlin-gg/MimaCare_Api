using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using MimaCare.Application.Common;
using MimaCare.Application.Dtos.WhatsApp;
using MimaCare.Application.Interface;
using MimaCare.Presentation.WhatsApp;

namespace MimaCare.Presentation.Controllers
{
    /// <summary>
    /// Webhook de WhatsApp (Meta Cloud API) y utilidades del canal.
    /// </summary>
    [ApiController]
    [Route("api/whatsapp")]
    public class WhatsAppController : ControllerBase
    {
        private readonly IAppointmentResponseService _responseService;
        private readonly IAppointmentReminderService _reminderService;
        private readonly IWhatsAppService _whatsApp;
        private readonly WhatsAppOptions _options;
        private readonly ILogger<WhatsAppController> _logger;

        public WhatsAppController(
            IAppointmentResponseService responseService,
            IAppointmentReminderService reminderService,
            IWhatsAppService whatsApp,
            IOptions<WhatsAppOptions> options,
            ILogger<WhatsAppController> logger)
        {
            _responseService = responseService;
            _reminderService = reminderService;
            _whatsApp = whatsApp;
            _options = options.Value;
            _logger = logger;
        }

        /// <summary>
        /// Verificación del webhook que hace Meta al configurarlo.
        /// </summary>
        [HttpGet("webhook")]
        [AllowAnonymous]
        public IActionResult Verify(
            [FromQuery(Name = "hub.mode")] string? mode,
            [FromQuery(Name = "hub.verify_token")] string? token,
            [FromQuery(Name = "hub.challenge")] string? challenge)
        {
            var valid =
                mode == "subscribe" &&
                !string.IsNullOrWhiteSpace(_options.VerifyToken) &&
                token == _options.VerifyToken;

            if (!valid)
            {
                _logger.LogWarning("Verificación de webhook de WhatsApp rechazada.");
                return Unauthorized();
            }

            return Content(challenge ?? string.Empty, "text/plain");
        }

        /// <summary>
        /// Recibe las respuestas del paciente (confirmar / cancelar / cambiar).
        /// Meta reintenta si no se responde 200, así que siempre se contesta Ok
        /// salvo que la firma no sea válida.
        /// </summary>
        [HttpPost("webhook")]
        [AllowAnonymous]
        public async Task<IActionResult> Receive(CancellationToken cancellationToken)
        {
            Request.EnableBuffering();

            string body;

            using (var reader = new StreamReader(
                       Request.Body,
                       Encoding.UTF8,
                       detectEncodingFromByteOrderMarks: false,
                       leaveOpen: true))
            {
                body = await reader.ReadToEndAsync(cancellationToken);
            }

            Request.Body.Position = 0;

            if (!IsSignatureValid(body, Request.Headers["X-Hub-Signature-256"].FirstOrDefault()))
            {
                _logger.LogWarning("Webhook de WhatsApp con firma inválida.");
                return Unauthorized();
            }

            IReadOnlyList<WhatsAppInboundMessage> messages;

            try
            {
                messages = WhatsAppWebhookParser.ParseMessages(body);
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Webhook de WhatsApp con JSON inválido.");
                return Ok();
            }

            foreach (var message in messages)
            {
                if (string.IsNullOrWhiteSpace(message.From))
                {
                    continue;
                }

                var result = await _responseService.HandleAsync(message, cancellationToken);

                _logger.LogInformation(
                    "WhatsApp {MessageId}: acción {Action} ({Detail}).",
                    message.MessageId ?? "(sin id)",
                    result.Action,
                    result.Detail);
            }

            return Ok(new { received = true });
        }

        /// <summary>
        /// Estado global del canal. El detalle por clínica (plan, número y si
        /// está habilitado) está en GET /api/clinic/reminders.
        /// </summary>
        [HttpGet("status")]
        [Authorize]
        public IActionResult Status()
        {
            return Ok(new
            {
                enabled = !_whatsApp.IsSimulation,
                mode = _whatsApp.Mode,
                timeZone = _options.TimeZone,
                workerEnabled = _options.WorkerEnabled,
                planGated = true
            });
        }

        /// <summary>
        /// Ejecuta ahora el envío de recordatorios pendientes (útil para probar
        /// sin esperar al proceso en segundo plano).
        /// </summary>
        [HttpPost("reminders/run")]
        [Authorize(Roles = "Super")]
        public async Task<IActionResult> RunReminders(CancellationToken cancellationToken)
        {
            var sent = await _reminderService.SendDueRemindersAsync(cancellationToken);

            return Ok(new { sent });
        }

        private bool IsSignatureValid(string payload, string? header)
        {
            // Sin AppSecret configurado no se puede validar la firma.
            if (string.IsNullOrWhiteSpace(_options.AppSecret))
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(header) ||
                !header.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_options.AppSecret));

            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));

            var expected = Convert.ToHexString(hash).ToLowerInvariant();
            var provided = header.Substring("sha256=".Length).Trim().ToLowerInvariant();

            return CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(expected),
                Encoding.ASCII.GetBytes(provided));
        }
    }
}
