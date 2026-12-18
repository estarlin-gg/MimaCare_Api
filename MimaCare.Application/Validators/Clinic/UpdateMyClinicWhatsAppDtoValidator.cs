using FluentValidation;
using MimaCare.Application.Dtos.Clinic;

namespace MimaCare.Application.Validators.Clinic
{
    public class UpdateMyClinicWhatsAppDtoValidator
        : AbstractValidator<UpdateMyClinicWhatsAppDto>
    {
        public UpdateMyClinicWhatsAppDtoValidator()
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
        }
    }
}
