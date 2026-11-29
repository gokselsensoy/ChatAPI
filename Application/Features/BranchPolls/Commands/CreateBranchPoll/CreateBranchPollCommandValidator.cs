using FluentValidation;
using System.Linq;

namespace Application.Features.BranchPolls.Commands.CreateBranchPoll
{
    public class CreateBranchPollCommandValidator : AbstractValidator<CreateBranchPollCommand>
    {
        public CreateBranchPollCommandValidator()
        {
            RuleFor(x => x.BranchId).NotEmpty();
            RuleFor(x => x.ActingUserId).NotEmpty();
            RuleFor(x => x.CategoryLabel).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Question).NotEmpty().MaximumLength(300);
            RuleFor(x => x.Subtitle).MaximumLength(500);
            RuleFor(x => x.DurationInMinutes).GreaterThan(0).LessThanOrEqualTo(1440);
            RuleFor(x => x.Options)
                .NotNull()
                .Must(opts => opts.Count(o => !string.IsNullOrWhiteSpace(o)) >= 2)
                .WithMessage("En az 2 seçenek girilmelidir.");
        }
    }
}
