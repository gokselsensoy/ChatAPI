using Application.Abstractions.Messaging;
using System;

namespace Application.Features.BranchPolls.Commands.DeleteBranchPoll
{
    public class DeleteBranchPollCommand : ICommand<bool>
    {
        public Guid PollId { get; set; }
        public Guid ActingUserId { get; set; }
    }
}
