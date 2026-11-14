namespace MimaCare.Application.Common
{
    /// <summary>
    /// Cifra y descifra secretos que se guardan en la BD (por ejemplo el token
    /// de Meta de cada clínica). La implementación concreta vive en la capa de
    /// presentación.
    /// </summary>
    public interface ISecretProtector
    {
        string Protect(string plainText);

        /// <summary>
        /// Devuelve el texto original. Si el valor está vacío o no se puede
        /// descifrar (clave distinta), devuelve string.Empty.
        /// </summary>
        string Unprotect(string protectedText);
    }
}
