namespace MimaCare.Application.Dtos.WhatsApp
{
    /// <summary>Resultado de un envío por WhatsApp.</summary>
    public class WhatsAppSendResult
    {
        public bool Success { get; set; }

        public string? MessageId { get; set; }

        public string? Error { get; set; }

        /// <summary>True cuando no hay credenciales y solo se registró en el log.</summary>
        public bool Simulated { get; set; }
    }
}
