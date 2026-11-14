using FluentValidation;
using MimaCare.Application.Dtos.Clinic;

namespace MimaCare.Application.Validators.Clinic
{
    public class UpdateClinicWhatsAppDtoValidator
        : AbstractValidator<UpdateClinicWhatsAppDto>
    {
        public UpdateClinicWhatsAppDtoValidator()
        {
            RuleFor(x => x.Number)
                .MaximumLength(30)
                .WithMessage("El número de WhatsApp es demasiado largo.");

            RuleFor(x => x.PhoneNumberId)
                .MaximumLength(64)
                .WithMessage("El PhoneNumberId es demasiado largo.");

            RuleFor(x => x.AccessToken)
                .MaximumLength(4096)
                .WithMessage("El token de Meta es demasiado largo.");

            RuleFor(x => x.TemplateName)
                .MaximumLength(512)
                .Matches("^[a-zA-Z0-9_]+$")
                .When(x => !string.IsNullOrWhiteSpace(x.TemplateName))
                .WithMessage("El nombre de la plantilla solo admite letras, números y guiones bajos.");

            RuleFor(x => x.TemplateLanguage)
                .MaximumLength(10)
                .WithMessage("El idioma de la plantilla no es válido.");
        }
    }
}
