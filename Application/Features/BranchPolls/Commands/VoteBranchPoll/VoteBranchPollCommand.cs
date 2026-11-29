using Application.Abstractions.Messaging;
using Application.Features.BranchPolls.DTOs;
using System;
using System.Text.Json.Serialization;

namespace Application.Features.BranchPolls.Commands.VoteBranchPoll
{
    public class VoteBranchPollCommand : ICommand<VoteBranchPollResponseDto>
    {
        [JsonIgnore]
        public Guid PollId { get; set; }

        [JsonIgnore]
        public Guid UserId { get; set; }

        public Guid OptionId { get; set; }
    }
}
