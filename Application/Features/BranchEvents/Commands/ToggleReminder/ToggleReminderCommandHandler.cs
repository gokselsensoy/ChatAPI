using Application.Exceptions;
using Application.Features.BranchEvents.Jobs;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.SeedWork;
using Hangfire;
using MediatR;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.BranchEvents.Commands.ToggleReminder
{
    public class ToggleEventReminderCommandHandler : IRequestHandler<ToggleEventReminderCommand, bool>
    {
        private readonly IBranchEventRepository _eventRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IBackgroundJobClient _backgroundJobClient;

        public ToggleEventReminderCommandHandler(
            IBranchEventRepository eventRepository,
            IUnitOfWork unitOfWork,
            IBackgroundJobClient backgroundJobClient)
        {
            _eventRepository = eventRepository;
            _unitOfWork = unitOfWork;
            _backgroundJobClient = backgroundJobClient;
        }

        public async Task<bool> Handle(ToggleEventReminderCommand request, CancellationToken cancellationToken)
        {
            var branchEvent = await _eventRepository.GetByIdWithParticipantsAsync(request.EventId, cancellationToken);
            if (branchEvent == null || branchEvent.IsDeleted)
                throw new NotFoundException("Etkinlik bulunamadı.");

            var participant = branchEvent.Participants.FirstOrDefault(p => p.UserId == request.UserId && !p.IsDeleted);

            if (participant == null || !participant.IsAttending)
                throw new DomainException("Hatırlatıcı kurabilmek için önce etkinliğe katılmalısınız.");

            var startDateUtc = branchEvent.StartDate.Kind == DateTimeKind.Utc
                ? branchEvent.StartDate
                : DateTime.SpecifyKind(branchEvent.StartDate, DateTimeKind.Utc);

            if (startDateUtc <= DateTime.UtcNow)
                throw new DomainException("Başlamış veya bitmiş bir etkinlik için hatırlatıcı kurulamaz.");

            if (!participant.IsReminderSet)
            {
                var triggerTimeUtc = startDateUtc.AddHours(-1);

                if (triggerTimeUtc <= DateTime.UtcNow)
                    triggerTimeUtc = DateTime.UtcNow.AddSeconds(10);

                // Hangfire'a UTC DateTimeOffset ile görevi veriyoruz (Zamanı geldiğinde IEventNotificationJob çalışacak)
                var jobId = _backgroundJobClient.Schedule<IEventNotificationJob>(
                    job => job.SendReminderAsync(request.UserId, request.EventId),
                    new DateTimeOffset(triggerTimeUtc));

                participant.SetReminder(jobId);
            }
            else
            {
                if (!string.IsNullOrEmpty(participant.HangfireJobId))
                {
                    _backgroundJobClient.Delete(participant.HangfireJobId);
                }
                participant.CancelReminder();
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return participant.IsReminderSet;
        }
    }
}
