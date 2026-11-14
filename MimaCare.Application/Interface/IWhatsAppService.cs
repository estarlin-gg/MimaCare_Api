using MimaCare.Application.Dtos.WhatsApp;

namespace MimaCare.Application.Interface
{
    /// <summary>
    /// Canal de mensajería. La implementación concreta (Meta Cloud API) vive
    /// en la capa de presentación; si no hay credenciales, trabaja en modo
    /// simulación y solo escribe el mensaje en el log.
    /// </summary>
    public interface IWhatsAppService
    {
        bool IsConfigured { get; }

        /// <summary>"meta" cuando envía de verdad, "simulation" cuando solo registra.</summary>
        string Mode { get; }

        /// <summary>
        /// Envía el recordatorio con los botones Confirmar / Cancelar / Cambiar.
        /// </summary>
        Task<WhatsAppSendResult> SendConfirmationButtonsAsync(
            WhatsAppConfirmationRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>Envía la lista de horarios disponibles para reprogramar.</summary>
        Task<WhatsAppSendResult> SendSlotListAsync(
            string phone,
            string body,
            string buttonText,
            IReadOnlyList<WhatsAppSlotOption> slots,
            CancellationToken cancellationToken = default);

        /// <summary>Envía un mensaje de texto simple.</summary>
        Task<WhatsAppSendResult> SendTextAsync(
            string phone,
            string body,
            CancellationToken cancellationToken = default);
    }
}
