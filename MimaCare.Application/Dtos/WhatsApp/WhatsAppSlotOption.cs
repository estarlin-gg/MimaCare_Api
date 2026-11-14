namespace MimaCare.Application.Dtos.WhatsApp
{
    /// <summary>Una opción de horario que se le muestra al paciente.</summary>
    public class WhatsAppSlotOption
    {
        /// <summary>Id que viaja en el mensaje: slot:{token}:{yyyyMMddHHmm}.</summary>
        public string Id { get; set; } = default!;

        public string Title { get; set; } = default!;

        public string? Description { get; set; }
    }
}
