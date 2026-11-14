namespace MimaCare.Application.Dtos.WhatsApp
{
    /// <summary>
    /// Datos necesarios para enviar el recordatorio. Si hay una plantilla
    /// configurada (WhatsApp:TemplateName) se envían los campos por separado,
    /// porque los parámetros de la plantilla son posicionales; si no, se usa
    /// Body para el mensaje interactivo.
    /// </summary>
    public class WhatsAppConfirmationRequest
    {
        public string Phone { get; set; } = default!;

        /// <summary>Texto completo del recordatorio (modo interactivo/simulación).</summary>
        public string Body { get; set; } = default!;

        /// <summary>Token único para los botones (modo interactivo).</summary>
        public string Token { get; set; } = default!;

        public string PatientFirstName { get; set; } = default!;

        public string ClinicName { get; set; } = default!;

        public string DateText { get; set; } = default!;

        public string TimeText { get; set; } = default!;
    }
}
