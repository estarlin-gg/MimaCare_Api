using System.Security.Cryptography;
using System.Text;
using MimaCare.Application.Common;

namespace MimaCare.Presentation.Security
{
    /// <summary>
    /// Cifra secretos con AES-256-GCM usando una clave fija de configuración
    /// (WhatsApp:TokenEncryptionKey). A diferencia de Data Protection, la clave
    /// no se regenera en cada despliegue, así que los tokens guardados en la BD
    /// siguen siendo descifrables después de reiniciar el servicio.
    /// Formato: base64(nonce[12] + cifrado + tag[16]).
    /// </summary>
    public class AesSecretProtector : ISecretProtector
    {
        private const int NonceSize = 12;
        private const int TagSize = 16;
        private const int KeySize = 32;

        private readonly byte[] _key;
        private readonly ILogger<AesSecretProtector> _logger;

        public AesSecretProtector(
            IConfiguration configuration,
            ILogger<AesSecretProtector> logger)
        {
            _logger = logger;

            var raw = configuration["WhatsApp:TokenEncryptionKey"];

            _key = ResolveKey(raw);

            if (_key.Length != KeySize)
            {
                _logger.LogWarning(
                    "WhatsApp:TokenEncryptionKey no está configurada: no se podrán guardar " +
                    "ni descifrar los tokens de Meta de las clínicas.");
            }
        }

        public string Protect(string plainText)
        {
            if (_key.Length != KeySize)
            {
                throw new InvalidOperationException(
                    "Falta configurar WhatsApp:TokenEncryptionKey (clave de 32 bytes en base64 " +
                    "o cualquier texto del que se deriva con SHA-256).");
            }

            var plainBytes = Encoding.UTF8.GetBytes(plainText);
            var nonce = RandomNumberGenerator.GetBytes(NonceSize);
            var cipher = new byte[plainBytes.Length];
            var tag = new byte[TagSize];

            using var aes = new AesGcm(_key, TagSize);

            aes.Encrypt(nonce, plainBytes, cipher, tag);

            var output = new byte[NonceSize + cipher.Length + TagSize];

            Buffer.BlockCopy(nonce, 0, output, 0, NonceSize);
            Buffer.BlockCopy(cipher, 0, output, NonceSize, cipher.Length);
            Buffer.BlockCopy(tag, 0, output, NonceSize + cipher.Length, TagSize);

            return Convert.ToBase64String(output);
        }

        public string Unprotect(string protectedText)
        {
            if (_key.Length != KeySize || string.IsNullOrWhiteSpace(protectedText))
            {
                return string.Empty;
            }

            try
            {
                var input = Convert.FromBase64String(protectedText);

                if (input.Length <= NonceSize + TagSize)
                {
                    return string.Empty;
                }

                var nonce = new byte[NonceSize];
                var cipher = new byte[input.Length - NonceSize - TagSize];
                var tag = new byte[TagSize];

                Buffer.BlockCopy(input, 0, nonce, 0, NonceSize);
                Buffer.BlockCopy(input, NonceSize, cipher, 0, cipher.Length);
                Buffer.BlockCopy(input, NonceSize + cipher.Length, tag, 0, TagSize);

                var plain = new byte[cipher.Length];

                using var aes = new AesGcm(_key, TagSize);

                aes.Decrypt(nonce, cipher, tag, plain);

                return Encoding.UTF8.GetString(plain);
            }
            catch (Exception ex) when (ex is FormatException or CryptographicException)
            {
                _logger.LogWarning(
                    "No se pudo descifrar un token guardado. ¿Cambió WhatsApp:TokenEncryptionKey?");
                return string.Empty;
            }
        }

        private static byte[] ResolveKey(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return Array.Empty<byte>();
            }

            try
            {
                var decoded = Convert.FromBase64String(raw);

                if (decoded.Length == KeySize)
                {
                    return decoded;
                }
            }
            catch (FormatException)
            {
                // No es base64: se deriva del texto con SHA-256.
            }

            return SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        }
    }
}
