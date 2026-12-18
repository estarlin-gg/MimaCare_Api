namespace MimaCare.Application.Dtos.Clinic
{
    /// <summary>
    /// Configuración del WhatsApp propio de la clínica autenticada.
    /// - AccessToken: si se omite (null) se conserva el token guardado.
    /// - PhoneNumberId: si se omite se conserva el actual.
    /// </summary>
    public class UpdateMyClinicWhatsAppDto
    {
        public bool Enabled { get; set; }

        public string? Number { get; set; }

        public string? PhoneNumberId { get; set; }

        public string? AccessToken { get; set; }
    }
}
