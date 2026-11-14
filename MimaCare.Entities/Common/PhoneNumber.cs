namespace MimaCare.Domain.Common
{
    /// <summary>
    /// Utilidades para normalizar teléfonos al formato que exige WhatsApp
    /// (solo dígitos, con código de país).
    /// </summary>
    public static class PhoneNumber
    {
        /// <summary>Deja únicamente los dígitos del valor recibido.</summary>
        public static string Digits(string? value)
            => new string((value ?? string.Empty).Where(char.IsDigit).ToArray());

        /// <summary>
        /// Convierte un teléfono escrito de cualquier forma ("809-555-1234",
        /// "+1 (809) 555 1234", "08095551234") al formato internacional
        /// (ej. "18095551234"). Si el número ya incluye código de país, se
        /// respeta tal cual.
        /// </summary>
        public static string Normalize(string? value, string? defaultCountryCode)
        {
            var digits = Digits(value);

            if (digits.Length == 0)
            {
                return string.Empty;
            }

            var countryCode = Digits(defaultCountryCode);

            if (countryCode.Length == 0)
            {
                countryCode = "1";
            }

            // Prefijo internacional escrito como 00.
            if (digits.StartsWith("00"))
            {
                digits = digits.Substring(2);
            }

            if (digits.Length == 10)
            {
                return countryCode + digits;
            }

            // Número local con 0 inicial (ej. 08095551234).
            if (digits.Length == 11 && digits[0] == '0')
            {
                return countryCode + digits.Substring(1);
            }

            // Números muy cortos: se asume que les falta el código de país.
            if (digits.Length < 10)
            {
                return countryCode + digits;
            }

            return digits;
        }

        /// <summary>
        /// Un número es utilizable para WhatsApp si, ya normalizado, tiene
        /// al menos 10 dígitos.
        /// </summary>
        public static bool IsUsable(string? normalized)
            => Digits(normalized).Length >= 10;

        /// <summary>
        /// Últimos 10 dígitos: sirve para comparar teléfonos escritos con o sin
        /// código de país (ej. "8095551234" vs "18095551234").
        /// </summary>
        public static string Last10(string? value)
        {
            var digits = Digits(value);

            return digits.Length <= 10
                ? digits
                : digits.Substring(digits.Length - 10);
        }
    }
}
