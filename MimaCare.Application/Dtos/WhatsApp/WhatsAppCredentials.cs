namespace MimaCare.Application.Dtos.WhatsApp
{
    /// <summary>
    /// Credenciales con las que se envía un mensaje: cada clínica usa su propio
    /// número de WhatsApp Business. Las construye IWhatsAppCredentialsProvider a
    /// partir de la clínica (descifrando el token).
    /// </summary>
    public class WhatsAppCredentials
    {
        public string PhoneNumberId { get; set; } = string.Empty;

        public string AccessToken { get; set; } = string.Empty;

        public string? TemplateName { get; set; }

        public string? TemplateLanguage { get; set; }

        /// <summary>Nombre visible en el pie de los mensajes.</summary>
        public string DisplayName { get; set; } = "MimaCare";

        public bool HasCredentials =>
            !string.IsNullOrWhiteSpace(PhoneNumberId) &&
            !string.IsNullOrWhiteSpace(AccessToken);
    }

    /// <summary>Información del número que devuelve Meta al validarlo.</summary>
    public class WhatsAppNumberInfo
    {
        public bool Success { get; set; }

        public string? DisplayPhoneNumber { get; set; }

        public string? VerifiedName { get; set; }

        public string? Error { get; set; }
    }
}
