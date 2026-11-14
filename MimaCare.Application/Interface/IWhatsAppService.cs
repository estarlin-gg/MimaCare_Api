using MimaCare.Application.Dtos.WhatsApp;

namespace MimaCare.Application.Interface
{
    /// <summary>
    /// Canal de mensajería. La implementación concreta (Meta Cloud API) vive
    /// en la capa de presentación. Cada envío recibe las credenciales de la
    /// clínica; si el canal global está apagado, trabaja en modo simulación y
    /// solo escribe el mensaje en el log.
    /// </summary>
    public interface IWhatsAppService
    {
        /// <summary>True cuando el canal global está apagado (solo log).</summary>
        bool IsSimulation { get; }

        /// <summary>"meta" cuando envía de verdad, "simulation" cuando solo registra.</summary>
        string Mode { get; }

        /// <summary>
        /// Envía el recordatorio con los botones Confirmar / Cancelar / Cambiar.
        /// </summary>
        Task<WhatsAppSendResult> SendConfirmationButtonsAsync(
            WhatsAppConfirmationRequest request,
            WhatsAppCredentials credentials,
            CancellationToken cancellationToken = default);

        /// <summary>Envía la lista de horarios disponibles para reprogramar.</summary>
        Task<WhatsAppSendResult> SendSlotListAsync(
            WhatsAppCredentials credentials,
            string phone,
            string body,
            string buttonText,
            IReadOnlyList<WhatsAppSlotOption> slots,
            CancellationToken cancellationToken = default);

        /// <summary>Envía un mensaje de texto simple.</summary>
        Task<WhatsAppSendResult> SendTextAsync(
            WhatsAppCredentials credentials,
            string phone,
            string body,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Consulta en Meta el número para comprobar que el id y el token son
        /// válidos. La usa el Super al guardar la configuración de la clínica.
        /// </summary>
        Task<WhatsAppNumberInfo> GetPhoneNumberInfoAsync(
            string phoneNumberId,
            string accessToken,
            CancellationToken cancellationToken = default);
    }
}
