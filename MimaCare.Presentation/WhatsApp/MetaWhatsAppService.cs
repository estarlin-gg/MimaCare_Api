using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using MimaCare.Application.Common;
using MimaCare.Application.Dtos.WhatsApp;
using MimaCare.Application.Interface;

namespace MimaCare.Presentation.WhatsApp
{
    /// <summary>
    /// Envío por la API oficial de WhatsApp (Meta Cloud API).
    /// Si no hay PhoneNumberId/AccessToken configurados, entra en modo
    /// simulación: escribe el mensaje en el log y devuelve un id ficticio,
    /// de modo que todo el flujo (recordatorio → respuesta → cita) se pueda
    /// probar sin credenciales.
    /// </summary>
    public class MetaWhatsAppService : IWhatsAppService
    {
        private const int MaxButtonTitle = 20;
        private const int MaxRowTitle = 24;
        private const int MaxRowDescription = 72;
        private const int MaxBodyLength = 1024;

        private readonly HttpClient _httpClient;
        private readonly WhatsAppOptions _options;
        private readonly ILogger<MetaWhatsAppService> _logger;

        public MetaWhatsAppService(
            HttpClient httpClient,
            IOptions<WhatsAppOptions> options,
            ILogger<MetaWhatsAppService> logger)
        {
            _httpClient = httpClient;
            _options = options.Value;
            _logger = logger;
        }

        public bool IsConfigured => _options.IsConfigured;

        public string Mode => _options.Mode;

        public async Task<WhatsAppSendResult> SendConfirmationButtonsAsync(
            WhatsAppConfirmationRequest request,
            CancellationToken cancellationToken = default)
        {
            // Fuera de la ventana de 24 h Meta exige una plantilla aprobada.
            if (!string.IsNullOrWhiteSpace(_options.TemplateName))
            {
                return await SendTemplateReminderAsync(request, cancellationToken);
            }

            var payload = new Dictionary<string, object>
            {
                ["messaging_product"] = "whatsapp",
                ["recipient_type"] = "individual",
                ["to"] = request.Phone,
                ["type"] = "interactive",
                ["interactive"] = new Dictionary<string, object>
                {
                    ["type"] = "button",
                    ["header"] = new Dictionary<string, object>
                    {
                        ["type"] = "text",
                        ["text"] = "Recordatorio de cita"
                    },
                    ["body"] = new Dictionary<string, object>
                    {
                        ["text"] = Shorten(request.Body, MaxBodyLength)
                    },
                    ["footer"] = new Dictionary<string, object>
                    {
                        ["text"] = _options.DisplayName
                    },
                    ["action"] = new Dictionary<string, object>
                    {
                        ["buttons"] = new object[]
                        {
                            QuickReply($"confirm:{request.Token}", "Confirmar"),
                            QuickReply($"cancel:{request.Token}", "Cancelar"),
                            QuickReply($"reschedule:{request.Token}", "Cambiar")
                        }
                    }
                }
            };

            return await PostAsync(request.Phone, payload, cancellationToken);
        }

        private async Task<WhatsAppSendResult> SendTemplateReminderAsync(
            WhatsAppConfirmationRequest request,
            CancellationToken cancellationToken)
        {
            var payload = new Dictionary<string, object>
            {
                ["messaging_product"] = "whatsapp",
                ["recipient_type"] = "individual",
                ["to"] = request.Phone,
                ["type"] = "template",
                ["template"] = new Dictionary<string, object>
                {
                    ["name"] = _options.TemplateName,
                    ["language"] = new Dictionary<string, object>
                    {
                        ["code"] = _options.TemplateLanguage
                    },
                    ["components"] = new object[]
                    {
                        new Dictionary<string, object>
                        {
                            ["type"] = "body",
                            ["parameters"] = new object[]
                            {
                                TemplateParameter(request.PatientFirstName),
                                TemplateParameter(request.ClinicName),
                                TemplateParameter(request.DateText),
                                TemplateParameter(request.TimeText)
                            }
                        }
                    }
                }
            };

            return await PostAsync(request.Phone, payload, cancellationToken);
        }

        public async Task<WhatsAppSendResult> SendSlotListAsync(
            string phone,
            string body,
            string buttonText,
            IReadOnlyList<WhatsAppSlotOption> slots,
            CancellationToken cancellationToken = default)
        {
            var rows = slots
                .Take(10)
                .Select(slot =>
                {
                    var row = new Dictionary<string, object>
                    {
                        ["id"] = slot.Id,
                        ["title"] = Shorten(slot.Title, MaxRowTitle)
                    };

                    if (!string.IsNullOrWhiteSpace(slot.Description))
                    {
                        row["description"] = Shorten(slot.Description, MaxRowDescription);
                    }

                    return (object)row;
                })
                .ToArray();

            var payload = new Dictionary<string, object>
            {
                ["messaging_product"] = "whatsapp",
                ["recipient_type"] = "individual",
                ["to"] = phone,
                ["type"] = "interactive",
                ["interactive"] = new Dictionary<string, object>
                {
                    ["type"] = "list",
                    ["body"] = new Dictionary<string, object>
                    {
                        ["text"] = Shorten(body, MaxBodyLength)
                    },
                    ["footer"] = new Dictionary<string, object>
                    {
                        ["text"] = _options.DisplayName
                    },
                    ["action"] = new Dictionary<string, object>
                    {
                        ["button"] = Shorten(buttonText, MaxButtonTitle),
                        ["sections"] = new object[]
                        {
                            new Dictionary<string, object>
                            {
                                ["title"] = "Próximos horarios",
                                ["rows"] = rows
                            }
                        }
                    }
                }
            };

            return await PostAsync(phone, payload, cancellationToken);
        }

        public async Task<WhatsAppSendResult> SendTextAsync(
            string phone,
            string body,
            CancellationToken cancellationToken = default)
        {
            var payload = new Dictionary<string, object>
            {
                ["messaging_product"] = "whatsapp",
                ["recipient_type"] = "individual",
                ["to"] = phone,
                ["type"] = "text",
                ["text"] = new Dictionary<string, object>
                {
                    ["preview_url"] = false,
                    ["body"] = Shorten(body, MaxBodyLength)
                }
            };

            return await PostAsync(phone, payload, cancellationToken);
        }

        private async Task<WhatsAppSendResult> PostAsync(
            string phone,
            Dictionary<string, object> payload,
            CancellationToken cancellationToken)
        {
            if (!IsConfigured)
            {
                _logger.LogWarning(
                    "[WhatsApp · simulación] → {Phone} | {Payload}",
                    phone,
                    JsonSerializer.Serialize(payload));

                return new WhatsAppSendResult
                {
                    Success = true,
                    Simulated = true,
                    MessageId = $"sim-{Guid.NewGuid():N}"
                };
            }

            var url =
                $"https://graph.facebook.com/{_options.ApiVersion.Trim('/')}/{_options.PhoneNumberId}/messages";

            using var request = new HttpRequestMessage(HttpMethod.Post, url);

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", _options.AccessToken);

            request.Content = JsonContent.Create(payload);

            try
            {
                using var response = await _httpClient.SendAsync(request, cancellationToken);

                var raw = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "WhatsApp respondió {Status} al enviar a {Phone}: {Body}",
                        (int)response.StatusCode,
                        phone,
                        raw);

                    return new WhatsAppSendResult
                    {
                        Success = false,
                        Error = $"{(int)response.StatusCode}: {raw}"
                    };
                }

                return new WhatsAppSendResult
                {
                    Success = true,
                    MessageId = ExtractMessageId(raw)
                };
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error de red enviando WhatsApp a {Phone}.", phone);

                return new WhatsAppSendResult
                {
                    Success = false,
                    Error = ex.Message
                };
            }
        }

        private static Dictionary<string, object> QuickReply(string id, string title)
        {
            return new Dictionary<string, object>
            {
                ["type"] = "reply",
                ["reply"] = new Dictionary<string, object>
                {
                    ["id"] = id,
                    ["title"] = Shorten(title, MaxButtonTitle)
                }
            };
        }

        private static Dictionary<string, object> TemplateParameter(string? value)
        {
            return new Dictionary<string, object>
            {
                ["type"] = "text",
                ["text"] = Shorten(value, 120)
            };
        }

        private static string? ExtractMessageId(string raw)
        {
            try
            {
                using var document = JsonDocument.Parse(raw);

                if (document.RootElement.TryGetProperty("messages", out var messages) &&
                    messages.ValueKind == JsonValueKind.Array &&
                    messages.GetArrayLength() > 0 &&
                    messages[0].TryGetProperty("id", out var id))
                {
                    return id.GetString();
                }
            }
            catch (JsonException)
            {
                // El envío fue exitoso aunque no se pudo leer el id.
            }

            return null;
        }

        private static string Shorten(string? value, int maxLength)
        {
            var text = value ?? string.Empty;

            return text.Length <= maxLength
                ? text
                : text.Substring(0, maxLength);
        }
    }
}
