namespace MimaCare.Application.Dtos.Clinic
{
    /// <summary>
    /// Alta/edición del WhatsApp de una clínica (solo Super).
    /// - AccessToken: si se omite (null) se conserva el token guardado.
    /// - TemplateName/TemplateLanguage: null = conservar; cadena vacía = usar
    ///   la plantilla global.
    /// </summary>
    public class UpdateClinicWhatsAppDto
    {
        public bool Enabled { get; set; }

        public string? Number { get; set; }

        public string? PhoneNumberId { get; set; }

        public string? AccessToken { get; set; }

        public string? TemplateName { get; set; }

        public string? TemplateLanguage { get; set; }
    }
}
