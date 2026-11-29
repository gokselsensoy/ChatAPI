using FluentValidation;

namespace Application.Features.BranchPolls.Commands.VoteBranchPoll
{
    public class VoteBranchPollCommandValidator : AbstractValidator<VoteBranchPollCommand>
    {
        public VoteBranchPollCommandValidator()
        {
            RuleFor(x => x.PollId).NotEmpty();
            RuleFor(x => x.UserId).NotEmpty();
            RuleFor(x => x.OptionId).NotEmpty();
        }
    }
}
