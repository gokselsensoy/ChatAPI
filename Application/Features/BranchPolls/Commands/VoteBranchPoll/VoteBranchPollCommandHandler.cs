using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.BranchPolls.DTOs;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.BranchPolls.Commands.VoteBranchPoll
{
    public class VoteBranchPollCommandHandler : IRequestHandler<VoteBranchPollCommand, VoteBranchPollResponseDto>
    {
        private const string PollVotesUpdatedEvent = "PollVotesUpdated";

        private readonly IBranchPollRepository _branchPollRepository;
        private readonly IBranchPollQueryRepository _branchPollQueryRepository;
        private readonly IUserLocationQueryRepository _userLocationQueryRepository;
        private readonly IBranchQueryRepository _branchQueryRepository;
        private readonly INotificationService _notificationService;
        private readonly IUnitOfWork _unitOfWork;

        public VoteBranchPollCommandHandler(
            IBranchPollRepository branchPollRepository,
            IBranchPollQueryRepository branchPollQueryRepository,
            IUserLocationQueryRepository userLocationQueryRepository,
            IBranchQueryRepository branchQueryRepository,
            INotificationService notificationService,
            IUnitOfWork unitOfWork)
        {
            _branchPollRepository = branchPollRepository;
            _branchPollQueryRepository = branchPollQueryRepository;
            _userLocationQueryRepository = userLocationQueryRepository;
            _branchQueryRepository = branchQueryRepository;
            _notificationService = notificationService;
            _unitOfWork = unitOfWork;
        }

        public async Task<VoteBranchPollResponseDto> Handle(
            VoteBranchPollCommand request,
            CancellationToken cancellationToken)
        {
            var poll = await _branchPollRepository.GetByIdWithOptionsAndVotesAsync(
                request.PollId,
                cancellationToken);

            if (poll == null)
                throw new BranchPollDomainException("Oylama bulunamadı.");

            var activeLocation = await _userLocationQueryRepository.GetActiveLocationByUserIdAsync(
                request.UserId,
                cancellationToken);

            var isCheckedIn = activeLocation != null && activeLocation.BranchId == poll.BranchId;
            if (!isCheckedIn)
            {
                var canManage = await _branchQueryRepository.CanUserManageBranchAsync(
                    request.UserId,
                    poll.BranchId,
                    cancellationToken);

                if (!canManage)
                    throw new BranchPollDomainException("Oy kullanabilmek için şubede check-in yapmış olmanız gerekir.");
            }

            var selectedOptionId = poll.CastOrToggleVote(request.UserId, request.OptionId);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var snapshot = await _branchPollQueryRepository.GetPollSnapshotAsync(poll.Id, cancellationToken)
                ?? new PollVotesUpdatedPayload
                {
                    BranchId = poll.BranchId,
                    PollId = poll.Id
                };

            await _notificationService.SendNotificationToGroupAsync(
                $"branch:{poll.BranchId}",
                PollVotesUpdatedEvent,
                snapshot);

            return new VoteBranchPollResponseDto
            {
                PollId = poll.Id,
                SelectedOptionId = selectedOptionId,
                Snapshot = snapshot
            };
        }
    }
}
