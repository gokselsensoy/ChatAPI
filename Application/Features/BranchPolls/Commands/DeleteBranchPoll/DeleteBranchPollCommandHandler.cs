using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.BranchPolls.Commands.DeleteBranchPoll
{
    public class DeleteBranchPollCommandHandler : IRequestHandler<DeleteBranchPollCommand, bool>
    {
        private const string BranchPollsChangedEvent = "BranchPollsChanged";

        private readonly IBranchPollRepository _branchPollRepository;
        private readonly IBranchQueryRepository _branchQueryRepository;
        private readonly INotificationService _notificationService;
        private readonly IUnitOfWork _unitOfWork;

        public DeleteBranchPollCommandHandler(
            IBranchPollRepository branchPollRepository,
            IBranchQueryRepository branchQueryRepository,
            INotificationService notificationService,
            IUnitOfWork unitOfWork)
        {
            _branchPollRepository = branchPollRepository;
            _branchQueryRepository = branchQueryRepository;
            _notificationService = notificationService;
            _unitOfWork = unitOfWork;
        }

        public async Task<bool> Handle(DeleteBranchPollCommand request, CancellationToken cancellationToken)
        {
            var poll = await _branchPollRepository.GetByIdAsync(request.PollId, cancellationToken);
            if (poll == null || poll.IsDeleted)
                throw new BranchPollDomainException("Silinecek oylama bulunamadı.");

            var canManage = await _branchQueryRepository.CanUserManageBranchAsync(
                request.ActingUserId,
                poll.BranchId,
                cancellationToken);

            if (!canManage)
                throw new BranchPollDomainException("Bu şubedeki oylamayı silme yetkiniz yok.");

            poll.MarkAsDeleted();
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _notificationService.SendNotificationToGroupAsync(
                $"branch:{poll.BranchId}",
                BranchPollsChangedEvent,
                new { BranchId = poll.BranchId, PollId = poll.Id });

            return true;
        }
    }
}
