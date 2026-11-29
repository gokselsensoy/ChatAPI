using System;
using System.Collections.Generic;

namespace Application.Features.BranchPolls.DTOs
{
    public class BranchPollOptionDto
    {
        public Guid Id { get; set; }
        public string Label { get; set; } = string.Empty;
        public int Votes { get; set; }
    }

    public class BranchPollDto
    {
        public Guid Id { get; set; }
        public Guid BranchId { get; set; }
        public string CategoryLabel { get; set; } = string.Empty;
        public string Question { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;
        public int ClosesInMinutes { get; set; }
        public List<BranchPollOptionDto> Options { get; set; } = new();
        public Guid? SelectedOptionId { get; set; }
        public List<string> VoterInitials { get; set; } = new();
        public int AdditionalVotersCount { get; set; }
        public bool IsProximityVerified { get; set; }
    }

    public class PollVotesUpdatedPayload
    {
        public Guid BranchId { get; set; }
        public Guid PollId { get; set; }
        public List<BranchPollOptionDto> Options { get; set; } = new();
        public List<string> VoterInitials { get; set; } = new();
        public int AdditionalVotersCount { get; set; }
        public int ClosesInMinutes { get; set; }
    }

    public class VoteBranchPollResponseDto
    {
        public Guid PollId { get; set; }
        public Guid? SelectedOptionId { get; set; }
        public PollVotesUpdatedPayload Snapshot { get; set; } = new();
    }
}
