using Application.Abstractions.Messaging;
using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Application.Features.BranchPolls.Commands.CreateBranchPoll
{
    public class CreateBranchPollCommand : ICommand<Guid>
    {
        [JsonIgnore]
        public Guid BranchId { get; set; }

        [JsonIgnore]
        public Guid ActingUserId { get; set; }

        public string CategoryLabel { get; set; } = string.Empty;
        public string Question { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;
        public int DurationInMinutes { get; set; }
        public bool IsProximityVerified { get; set; } = true;
        public List<string> Options { get; set; } = new();
    }
}
