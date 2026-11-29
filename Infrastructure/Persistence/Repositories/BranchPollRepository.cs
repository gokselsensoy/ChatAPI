using Domain.Entities;
using Domain.Repositories;
using Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Infrastructure.Persistence.Repositories
{
    public class BranchPollRepository : BaseRepository<BranchPoll>, IBranchPollRepository
    {
        public BranchPollRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<BranchPoll?> GetByIdWithOptionsAndVotesAsync(
            Guid pollId,
            CancellationToken cancellationToken = default)
        {
            return await _context.BranchPolls
                .Include(p => p.Options)
                .Include(p => p.Votes)
                .FirstOrDefaultAsync(p => p.Id == pollId && !p.IsDeleted, cancellationToken);
        }
    }
}
