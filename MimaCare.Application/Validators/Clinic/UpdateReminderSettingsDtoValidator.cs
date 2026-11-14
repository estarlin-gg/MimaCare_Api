using FluentValidation;
using MimaCare.Application.Dtos.Clinic;

namespace MimaCare.Application.Validators.Clinic
{
    public class UpdateReminderSettingsDtoValidator
        : AbstractValidator<UpdateReminderSettingsDto>
    {
        public UpdateReminderSettingsDtoValidator()
        {
            RuleFor(x => x.DaysBefore)
                .InclusiveBetween(0, 60)
                .WithMessage("Los días de anticipación deben estar entre 0 y 60.");
        }
    }
}
