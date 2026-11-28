using Application.Exceptions;
using Domain.Entities;
using Domain.Repositories;
using Domain.SeedWork;
using Hangfire;
using MediatR;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.BranchEvents.Commands.ToggleParticipation
{
    public class ToggleEventParticipationCommandHandler : IRequestHandler<ToggleEventParticipationCommand, bool>
    {
        private readonly IBranchEventRepository _eventRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IBackgroundJobClient _backgroundJobClient;

        public ToggleEventParticipationCommandHandler(
            IBranchEventRepository eventRepository,
            IUnitOfWork unitOfWork,
            IBackgroundJobClient backgroundJobClient)
        {
            _eventRepository = eventRepository;
            _unitOfWork = unitOfWork;
            _backgroundJobClient = backgroundJobClient;
        }

        public async Task<bool> Handle(ToggleEventParticipationCommand request, CancellationToken cancellationToken)
        {
            var branchEvent = await _eventRepository.GetByIdWithParticipantsAsync(request.EventId, cancellationToken);
            if (branchEvent == null || branchEvent.IsDeleted)
                throw new NotFoundException("Etkinlik bulunamadı.");

            var participant = branchEvent.Participants.FirstOrDefault(p => p.UserId == request.UserId && !p.IsDeleted);

            if (participant == null)
            {
                participant = BranchEventParticipant.Create(branchEvent.Id, request.UserId);
                branchEvent.Participants.Add(participant);
            }
            else
            {
                var existingJobId = participant.HangfireJobId;
                participant.ToggleParticipation();

                if (!participant.IsAttending && !string.IsNullOrEmpty(existingJobId))
                {
                    _backgroundJobClient.Delete(existingJobId);
                }
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return participant.IsAttending;
        }
    }
}
