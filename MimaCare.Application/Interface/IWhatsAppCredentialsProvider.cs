using MimaCare.Application.Dtos.WhatsApp;
using MimaCare.Domain.Entities;

namespace MimaCare.Application.Interface
{
    /// <summary>
    /// Decide si una clínica puede enviar WhatsApp (plan + número habilitado) y
    /// construye las credenciales de envío descifrando el token guardado.
    /// </summary>
    public interface IWhatsAppCredentialsProvider
    {
        /// <summary>El plan de la clínica incluye recordatorios por WhatsApp.</summary>
        bool PlanAllowsWhatsApp(Clinic clinic);

        /// <summary>La clínica tiene un número habilitado y sus credenciales.</summary>
        bool IsClinicConfigured(Clinic clinic);

        /// <summary>
        /// Puede enviarse ahora mismo: el plan lo permite y, si el canal global
        /// no está en simulación, la clínica tiene credenciales.
        /// </summary>
        bool IsEligible(Clinic clinic);

        /// <summary>Mensaje de error (en español) que explica por qué no aplica.</summary>
        string EligibilityError(Clinic clinic);

        /// <summary>
        /// Credenciales de envío. En simulación puede devolver un objeto sin
        /// token; fuera de simulación solo se llama si IsClinicConfigured es true.
        /// </summary>
        WhatsAppCredentials FromClinic(Clinic clinic);
    }
}
