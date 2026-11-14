namespace MimaCare.Application.Dtos.WhatsApp
{
    /// <summary>
    /// Mensaje entrante ya normalizado (venga de un botón, una lista o texto
    /// libre). El controlador traduce el payload de Meta a esta forma.
    /// </summary>
    public class WhatsAppInboundMessage
    {
        public string From { get; set; } = default!;

        public string? MessageId { get; set; }

        public string? Type { get; set; }

        /// <summary>Número de WhatsApp de la clínica que recibió el mensaje.</summary>
        public string? PhoneNumberId { get; set; }

        /// <summary>Id del botón/opción pulsada (confirm:{token}, slot:...).</summary>
        public string? ReplyId { get; set; }

        /// <summary>Cuerpo del mensaje cuando es texto libre.</summary>
        public string? Text { get; set; }
    }
}
