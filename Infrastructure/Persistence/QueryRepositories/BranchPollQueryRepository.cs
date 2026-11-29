using Application.Abstractions.QueryRepositories;
using Application.Features.BranchPolls.DTOs;
using Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Infrastructure.Persistence.QueryRepositories
{
    public class BranchPollQueryRepository : IBranchPollQueryRepository
    {
        private const int MaxVisibleInitials = 3;
        private readonly ApplicationDbContext _context;

        public BranchPollQueryRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<BranchPollDto>> GetActivePollsByBranchIdAsync(
            Guid branchId,
            Guid currentUserId,
            CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;

            var polls = await _context.BranchPolls
                .AsNoTracking()
                .Where(p => p.BranchId == branchId && !p.IsDeleted && p.IsActive && p.ClosesAt > now)
                .OrderByDescending(p => p.CreatedDate)
                .Select(p => new
                {
                    p.Id,
                    p.BranchId,
                    p.CategoryLabel,
                    p.Question,
                    p.Subtitle,
                    p.ClosesAt,
                    p.IsProximityVerified,
                    Options = p.Options
                        .Where(o => !o.IsDeleted)
                        .OrderBy(o => o.SortOrder)
                        .Select(o => new
                        {
                            o.Id,
                            o.Label
                        })
                        .ToList(),
                    Votes = p.Votes
                        .Where(v => !v.IsDeleted)
                        .OrderByDescending(v => v.CreatedDate)
                        .Select(v => new
                        {
                            v.OptionId,
                            v.UserId,
                            FirstName = v.User != null ? v.User.FirstName : string.Empty,
                            LastName = v.User != null ? v.User.LastName : string.Empty,
                            UserName = v.User != null ? v.User.UserName : string.Empty
                        })
                        .ToList()
                })
                .ToListAsync(cancellationToken);

            var result = new List<BranchPollDto>(polls.Count);

            foreach (var poll in polls)
            {
                var voteCountsByOption = poll.Votes
                    .GroupBy(v => v.OptionId)
                    .ToDictionary(g => g.Key, g => g.Count());

                var selectedOptionId = poll.Votes
                    .Where(v => v.UserId == currentUserId)
                    .Select(v => (Guid?)v.OptionId)
                    .FirstOrDefault();

                var voterInitials = poll.Votes
                    .Take(MaxVisibleInitials)
                    .Select(v => BuildVoterDisplayName(v.FirstName, v.LastName, v.UserName))
                    .ToList();

                var totalVoters = poll.Votes.Count;
                var closesInMinutes = Math.Max(0, (int)Math.Ceiling((poll.ClosesAt - now).TotalMinutes));

                result.Add(new BranchPollDto
                {
                    Id = poll.Id,
                    BranchId = poll.BranchId,
                    CategoryLabel = poll.CategoryLabel,
                    Question = poll.Question,
                    Subtitle = poll.Subtitle,
                    ClosesInMinutes = closesInMinutes,
                    IsProximityVerified = poll.IsProximityVerified,
                    SelectedOptionId = selectedOptionId,
                    VoterInitials = voterInitials,
                    AdditionalVotersCount = Math.Max(0, totalVoters - voterInitials.Count),
                    Options = poll.Options
                        .Select(o => new BranchPollOptionDto
                        {
                            Id = o.Id,
                            Label = o.Label,
                            Votes = voteCountsByOption.TryGetValue(o.Id, out var count) ? count : 0
                        })
                        .ToList()
                });
            }

            return result;
        }

        public async Task<PollVotesUpdatedPayload?> GetPollSnapshotAsync(
            Guid pollId,
            CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;

            var poll = await _context.BranchPolls
                .AsNoTracking()
                .Where(p => p.Id == pollId && !p.IsDeleted)
                .Select(p => new
                {
                    p.Id,
                    p.BranchId,
                    p.ClosesAt,
                    Options = p.Options
                        .Where(o => !o.IsDeleted)
                        .OrderBy(o => o.SortOrder)
                        .Select(o => new
                        {
                            o.Id,
                            o.Label
                        })
                        .ToList(),
                    Votes = p.Votes
                        .Where(v => !v.IsDeleted)
                        .OrderByDescending(v => v.CreatedDate)
                        .Select(v => new
                        {
                            v.OptionId,
                            FirstName = v.User != null ? v.User.FirstName : string.Empty,
                            LastName = v.User != null ? v.User.LastName : string.Empty,
                            UserName = v.User != null ? v.User.UserName : string.Empty
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (poll == null)
                return null;

            var voteCountsByOption = poll.Votes
                .GroupBy(v => v.OptionId)
                .ToDictionary(g => g.Key, g => g.Count());

            var voterInitials = poll.Votes
                .Take(MaxVisibleInitials)
                .Select(v => BuildVoterDisplayName(v.FirstName, v.LastName, v.UserName))
                .ToList();

            var totalVoters = poll.Votes.Count;
            var closesInMinutes = Math.Max(0, (int)Math.Ceiling((poll.ClosesAt - now).TotalMinutes));

            return new PollVotesUpdatedPayload
            {
                BranchId = poll.BranchId,
                PollId = poll.Id,
                ClosesInMinutes = closesInMinutes,
                VoterInitials = voterInitials,
                AdditionalVotersCount = Math.Max(0, totalVoters - voterInitials.Count),
                Options = poll.Options
                    .Select(o => new BranchPollOptionDto
                    {
                        Id = o.Id,
                        Label = o.Label,
                        Votes = voteCountsByOption.TryGetValue(o.Id, out var count) ? count : 0
                    })
                    .ToList()
            };
        }

        private static string BuildVoterDisplayName(string firstName, string lastName, string userName)
        {
            var fullName = $"{firstName} {lastName}".Trim();
            if (!string.IsNullOrWhiteSpace(fullName))
                return fullName;

            if (!string.IsNullOrWhiteSpace(userName))
                return userName.Trim();

            return "?";
        }
    }
}
