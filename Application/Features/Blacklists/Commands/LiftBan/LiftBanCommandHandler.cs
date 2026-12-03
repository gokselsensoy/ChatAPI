using Application.Abstractions.QueryRepositories;
using Domain.Entities;
using Domain.Exceptions;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Blacklists.Commands.LiftBan
{
    public class LiftBanCommandHandler : IRequestHandler<LiftBanCommand, bool>
    {
        private readonly IRepository<Blacklist> _blacklistRepo;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IBranchQueryRepository _branchQueryRepository;

        public LiftBanCommandHandler(
            IRepository<Blacklist> blacklistRepo,
            IUnitOfWork unitOfWork,
            IBranchQueryRepository branchQueryRepository)
        {
            _blacklistRepo = blacklistRepo;
            _unitOfWork = unitOfWork;
            _branchQueryRepository = branchQueryRepository;
        }

        public async Task<bool> Handle(LiftBanCommand request, CancellationToken cancellationToken)
        {
            if (!await _branchQueryRepository.CanUserManageBranchAsync(request.ActingUserId, request.BranchId, cancellationToken))
                throw new UnauthorizedAccessException("Bu şube için yasağı kaldırma yetkiniz yok.");

            var blacklist = await _blacklistRepo.GetAsync(
                b => b.BranchId == request.BranchId
                    && b.UserId == request.UserId
                    && !b.IsDeleted
                    && (b.FinishTime == null || b.FinishTime > DateTime.UtcNow),
                cancellationToken);

            if (blacklist == null)
                throw new BranchDomainException("Bu kullanıcının aktif bir yasağı bulunmamaktadır.");

            blacklist.LiftBan();

            _blacklistRepo.Update(blacklist);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return true;
        }
    }
}
