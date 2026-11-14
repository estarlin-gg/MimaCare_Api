using System.Globalization;

namespace MimaCare.Application.Common
{
    /// <summary>
    /// Utilidades de fecha/hora en la zona horaria de la clínica. La base de
    /// datos guarda DateOnly/TimeOnly sin zona: aquí se decide qué día es "hoy"
    /// para los recordatorios y cómo se formatea la cita en los mensajes.
    /// </summary>
    public static class ClinicTime
    {
        private static readonly CultureInfo Culture = ResolveCulture();

        public static TimeZoneInfo Resolve(string? timeZoneId)
        {
            if (string.IsNullOrWhiteSpace(timeZoneId))
            {
                return TimeZoneInfo.Utc;
            }

            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            }
            catch (TimeZoneNotFoundException)
            {
                return TryFallback(timeZoneId);
            }
            catch (InvalidTimeZoneException)
            {
                return TryFallback(timeZoneId);
            }
        }

        public static DateOnly Today(TimeZoneInfo timeZone)
            => DateOnly.FromDateTime(
                TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone));

        public static TimeOnly Now(TimeZoneInfo timeZone)
            => TimeOnly.FromDateTime(
                TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone));

        /// <summary>Ej: "viernes 20 de noviembre de 2026".</summary>
        public static string FormatDate(DateOnly date)
            => Capitalize(date.ToString("dddd d 'de' MMMM 'de' yyyy", Culture));

        /// <summary>Ej: "Vie 20 nov".</summary>
        public static string FormatShortDate(DateOnly date)
            => Capitalize(date.ToString("ddd d MMM", Culture));

        /// <summary>Ej: "9:00 a. m.". Si no hay hora, texto genérico.</summary>
        public static string FormatTime(TimeOnly? time)
            => time.HasValue
                ? time.Value.ToString("h:mm tt", Culture)
                : "hora por confirmar";

        public static string FormatDateTime(DateOnly date, TimeOnly? time)
            => $"{FormatDate(date)} a las {FormatTime(time)}";

        private static TimeZoneInfo TryFallback(string timeZoneId)
        {
            try
            {
                // Algunos contenedores Linux no traen la base IANA completa.
                return TimeZoneInfo.FindSystemTimeZoneById("America/Santo_Domingo");
            }
            catch
            {
                return TimeZoneInfo.Utc;
            }
        }

        private static CultureInfo ResolveCulture()
        {
            foreach (var name in new[] { "es-DO", "es-ES", "es" })
            {
                try
                {
                    return CultureInfo.GetCultureInfo(name);
                }
                catch (CultureNotFoundException)
                {
                    // Se prueba la siguiente.
                }
            }

            return CultureInfo.InvariantCulture;
        }

        private static string Capitalize(string value)
            => string.IsNullOrEmpty(value)
                ? value
                : char.ToUpper(value[0], Culture) + value.Substring(1);
    }
}
