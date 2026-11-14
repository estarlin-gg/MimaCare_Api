namespace MimaCare.Application.Dtos.Clinic
{
    /// <summary>
    /// Cambia cuándo se envía el recordatorio. DaysBefore acepta cualquier
    /// valor entre 0 (el mismo día) y 60 (dos meses antes).
    /// </summary>
    public class UpdateReminderSettingsDto
    {
        public bool Enabled { get; set; } = true;

        public int DaysBefore { get; set; } = 3;
    }
}
