using Application.Exceptions;
using Application.Features.BranchEvents.Jobs;
using Domain.Repositories;
using Domain.SeedWork;
using Hangfire;
using MediatR;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.BranchEvents.Commands.UpdateBranchEvent
{
    public class UpdateBranchEventCommandHandler : IRequestHandler<UpdateBranchEventCommand, bool>
    {
        private readonly IBranchEventRepository _branchEventRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IBackgroundJobClient _backgroundJobClient;

        public UpdateBranchEventCommandHandler(
            IBranchEventRepository repository,
            IUnitOfWork unitOfWork,
            IBackgroundJobClient backgroundJobClient)
        {
            _branchEventRepository = repository;
            _unitOfWork = unitOfWork;
            _backgroundJobClient = backgroundJobClient;
        }

        public async Task<bool> Handle(UpdateBranchEventCommand request, CancellationToken cancellationToken)
        {
            var branchEvent = await _branchEventRepository.GetByIdWithParticipantsAsync(request.EventId, cancellationToken);
            if (branchEvent == null || branchEvent.IsDeleted)
                throw new NotFoundException("Etkinlik bulunamadı.");

            var previousStartDateUtc = branchEvent.StartDate.Kind == DateTimeKind.Utc
                ? branchEvent.StartDate
                : DateTime.SpecifyKind(branchEvent.StartDate, DateTimeKind.Utc);

            var nextStartDateUtc = request.StartDate.Kind == DateTimeKind.Utc
                ? request.StartDate
                : DateTime.SpecifyKind(request.StartDate, DateTimeKind.Utc);

            branchEvent.UpdateDetails(
                request.Title,
                request.Description,
                nextStartDateUtc,
                request.EndDate.Kind == DateTimeKind.Utc
                    ? request.EndDate
                    : DateTime.SpecifyKind(request.EndDate, DateTimeKind.Utc),
                request.IsHighlighted,
                request.ImageUrl
            );

            if (previousStartDateUtc != nextStartDateUtc)
            {
                var activeReminders = branchEvent.Participants
                    .Where(p => !p.IsDeleted && p.IsAttending && p.IsReminderSet)
                    .ToList();

                foreach (var participant in activeReminders)
                {
                    if (!string.IsNullOrEmpty(participant.HangfireJobId))
                    {
                        _backgroundJobClient.Delete(participant.HangfireJobId);
                    }

                    if (nextStartDateUtc <= DateTime.UtcNow)
                    {
                        participant.CancelReminder();
                    }
                    else
                    {
                        var triggerTimeUtc = nextStartDateUtc.AddHours(-1);
                        if (triggerTimeUtc <= DateTime.UtcNow)
                            triggerTimeUtc = DateTime.UtcNow.AddSeconds(10);

                        var newJobId = _backgroundJobClient.Schedule<IEventNotificationJob>(
                            job => job.SendReminderAsync(participant.UserId, branchEvent.Id),
                            new DateTimeOffset(triggerTimeUtc));

                        participant.SetReminder(newJobId);
                    }
                }
            }

            _branchEventRepository.Update(branchEvent);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return true;
        }
    }
}
