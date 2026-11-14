using Microsoft.Extensions.Options;
using MimaCare.Application.Common;
using MimaCare.Application.Dtos.WhatsApp;
using MimaCare.Application.Interface;
using MimaCare.Domain.Entities;

namespace MimaCare.Application.Services
{
    public class WhatsAppCredentialsProvider : IWhatsAppCredentialsProvider
    {
        private readonly ISecretProtector _secretProtector;
        private readonly WhatsAppOptions _options;

        public WhatsAppCredentialsProvider(
            ISecretProtector secretProtector,
            IOptions<WhatsAppOptions> options)
        {
            _secretProtector = secretProtector;
            _options = options.Value;
        }

        public bool PlanAllowsWhatsApp(Clinic clinic)
            => clinic.Plan?.AllowsWhatsAppReminders == true;

        public bool IsClinicConfigured(Clinic clinic)
            => clinic.WhatsAppEnabled &&
               !string.IsNullOrWhiteSpace(clinic.WhatsAppPhoneNumberId) &&
               !string.IsNullOrWhiteSpace(clinic.WhatsAppAccessToken);

        public bool IsEligible(Clinic clinic)
            => PlanAllowsWhatsApp(clinic) &&
               (_options.IsSimulation || IsClinicConfigured(clinic));

        public string EligibilityError(Clinic clinic)
        {
            if (!PlanAllowsWhatsApp(clinic))
            {
                return "Tu plan no incluye recordatorios por WhatsApp. Actualiza tu plan para activarlos.";
            }

            if (!clinic.WhatsAppEnabled)
            {
                return "La clínica no tiene el canal de WhatsApp habilitado. Contacta al administrador para configurarlo.";
            }

            if (string.IsNullOrWhiteSpace(clinic.WhatsAppPhoneNumberId) ||
                string.IsNullOrWhiteSpace(clinic.WhatsAppAccessToken))
            {
                return "La clínica no tiene un número de WhatsApp configurado. Contacta al administrador para configurarlo.";
            }

            return string.Empty;
        }

        public WhatsAppCredentials FromClinic(Clinic clinic)
        {
            var token = string.IsNullOrWhiteSpace(clinic.WhatsAppAccessToken)
                ? string.Empty
                : _secretProtector.Unprotect(clinic.WhatsAppAccessToken);

            return new WhatsAppCredentials
            {
                PhoneNumberId = clinic.WhatsAppPhoneNumberId ?? string.Empty,
                AccessToken = token,
                TemplateName = string.IsNullOrWhiteSpace(clinic.WhatsAppTemplateName)
                    ? _options.TemplateName
                    : clinic.WhatsAppTemplateName,
                TemplateLanguage = string.IsNullOrWhiteSpace(clinic.WhatsAppTemplateLanguage)
                    ? _options.TemplateLanguage
                    : clinic.WhatsAppTemplateLanguage,
                DisplayName = clinic.Name
            };
        }
    }
}
