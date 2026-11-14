using MimaCare.Application.Dtos.WhatsApp;

namespace MimaCare.Application.Interface
{
    /// <summary>
    /// Procesa la respuesta del paciente (confirmar, cancelar o reprogramar)
    /// y actualiza la cita correspondiente.
    /// </summary>
    public interface IAppointmentResponseService
    {
        Task<AppointmentResponseResult> HandleAsync(
            WhatsAppInboundMessage message,
            CancellationToken cancellationToken = default);
    }
}
