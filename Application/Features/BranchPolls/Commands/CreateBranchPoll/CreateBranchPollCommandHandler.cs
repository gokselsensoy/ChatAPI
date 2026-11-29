using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Domain.Entities;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.BranchPolls.Commands.CreateBranchPoll
{
    public class CreateBranchPollCommandHandler : IRequestHandler<CreateBranchPollCommand, Guid>
    {
        private const string BranchPollsChangedEvent = "BranchPollsChanged";

        private readonly IBranchPollRepository _branchPollRepository;
        private readonly IBranchQueryRepository _branchQueryRepository;
        private readonly INotificationService _notificationService;
        private readonly IUnitOfWork _unitOfWork;

        public CreateBranchPollCommandHandler(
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

        public async Task<Guid> Handle(CreateBranchPollCommand request, CancellationToken cancellationToken)
        {
            var canManage = await _branchQueryRepository.CanUserManageBranchAsync(
                request.ActingUserId,
                request.BranchId,
                cancellationToken);

            if (!canManage)
                throw new BranchPollDomainException("Bu şubede oylama oluşturma yetkiniz yok.");

            var closesAt = DateTime.UtcNow.AddMinutes(request.DurationInMinutes);

            var poll = BranchPoll.Create(
                request.BranchId,
                request.CategoryLabel,
                request.Question,
                request.Subtitle,
                closesAt,
                request.IsProximityVerified,
                request.Options);

            _branchPollRepository.Add(poll);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _notificationService.SendNotificationToGroupAsync(
                $"branch:{request.BranchId}",
                BranchPollsChangedEvent,
                new { BranchId = request.BranchId, PollId = poll.Id });

            return poll.Id;
        }
    }
}
