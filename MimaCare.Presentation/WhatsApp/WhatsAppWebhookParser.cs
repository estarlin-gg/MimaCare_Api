using System.Text.Json;
using MimaCare.Application.Dtos.WhatsApp;

namespace MimaCare.Presentation.WhatsApp
{
    /// <summary>
    /// Traduce el payload del webhook de Meta (WhatsApp Cloud API) a mensajes
    /// entrantes normalizados. Ignora eventos de estado (sent/delivered/read).
    /// </summary>
    public static class WhatsAppWebhookParser
    {
        public static IReadOnlyList<WhatsAppInboundMessage> ParseMessages(string json)
        {
            var result = new List<WhatsAppInboundMessage>();

            if (string.IsNullOrWhiteSpace(json))
            {
                return result;
            }

            using var document = JsonDocument.Parse(json);

            if (!document.RootElement.TryGetProperty("entry", out var entries) ||
                entries.ValueKind != JsonValueKind.Array)
            {
                return result;
            }

            foreach (var entry in entries.EnumerateArray())
            {
                if (!entry.TryGetProperty("changes", out var changes) ||
                    changes.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (var change in changes.EnumerateArray())
                {
                    if (!change.TryGetProperty("value", out var value) ||
                        !value.TryGetProperty("messages", out var messages) ||
                        messages.ValueKind != JsonValueKind.Array)
                    {
                        continue;
                    }

                    var phoneNumberId = value.TryGetProperty("metadata", out var metadata)
                        ? GetString(metadata, "phone_number_id")
                        : null;

                    foreach (var message in messages.EnumerateArray())
                    {
                        var parsed = ParseMessage(message);

                        if (parsed != null)
                        {
                            parsed.PhoneNumberId = phoneNumberId;
                            result.Add(parsed);
                        }
                    }
                }
            }

            return result;
        }

        private static WhatsAppInboundMessage? ParseMessage(JsonElement message)
        {
            var from = GetString(message, "from");

            if (string.IsNullOrWhiteSpace(from))
            {
                return null;
            }

            var type = GetString(message, "type");

            var inbound = new WhatsAppInboundMessage
            {
                From = from!,
                MessageId = GetString(message, "id"),
                Type = type
            };

            switch (type)
            {
                case "interactive":
                    ParseInteractive(message, inbound);
                    break;

                case "button":
                    // Respuesta rápida de una plantilla (quick reply).
                    if (message.TryGetProperty("button", out var button))
                    {
                        inbound.ReplyId = GetString(button, "payload");
                    }
                    break;

                case "text":
                    if (message.TryGetProperty("text", out var text))
                    {
                        inbound.Text = GetString(text, "body");
                    }
                    break;
            }

            return inbound;
        }

        private static void ParseInteractive(JsonElement message, WhatsAppInboundMessage inbound)
        {
            if (!message.TryGetProperty("interactive", out var interactive))
            {
                return;
            }

            var interactiveType = GetString(interactive, "type");

            if (interactiveType == "button_reply" &&
                interactive.TryGetProperty("button_reply", out var buttonReply))
            {
                inbound.ReplyId = GetString(buttonReply, "id");
                inbound.Text = GetString(buttonReply, "title");
            }
            else if (interactiveType == "list_reply" &&
                     interactive.TryGetProperty("list_reply", out var listReply))
            {
                inbound.ReplyId = GetString(listReply, "id");
                inbound.Text = GetString(listReply, "title");
            }
            else if (interactiveType == "nfm_reply" &&
                     interactive.TryGetProperty("nfm_reply", out var nfmReply))
            {
                inbound.Text = GetString(nfmReply, "response_json");
            }
        }

        private static string? GetString(JsonElement element, string property)
        {
            return element.TryGetProperty(property, out var value) &&
                   value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
        }
    }
}
