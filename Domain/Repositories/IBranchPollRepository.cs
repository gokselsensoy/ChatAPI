using Domain.Entities;
using Domain.SeedWork;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Domain.Repositories
{
    public interface IBranchPollRepository : IRepository<BranchPoll>
    {
        Task<BranchPoll?> GetByIdWithOptionsAndVotesAsync(Guid pollId, CancellationToken cancellationToken = default);
    }
}
