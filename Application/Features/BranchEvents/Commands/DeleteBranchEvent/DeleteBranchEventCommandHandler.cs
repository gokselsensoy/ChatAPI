using Application.Exceptions;
using Domain.Entities;
using Domain.Repositories;
using Domain.SeedWork;
using Hangfire;
using MediatR;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.BranchEvents.Commands.DeleteBranchEvent
{
    public class DeleteBranchEventCommandHandler : IRequestHandler<DeleteBranchEventCommand, bool>
    {
        private readonly IBranchEventRepository _branchEventRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IBackgroundJobClient _backgroundJobClient;

        public DeleteBranchEventCommandHandler(
            IBranchEventRepository repository,
            IUnitOfWork unitOfWork,
            IBackgroundJobClient backgroundJobClient)
        {
            _branchEventRepository = repository;
            _unitOfWork = unitOfWork;
            _backgroundJobClient = backgroundJobClient;
        }

        public async Task<bool> Handle(DeleteBranchEventCommand request, CancellationToken cancellationToken)
        {
            var branchEvent = await _branchEventRepository.GetByIdWithParticipantsAsync(request.EventId, cancellationToken);
            if (branchEvent == null || branchEvent.IsDeleted)
                throw new NotFoundException(nameof(BranchEvent), request.EventId);

            foreach (var participant in branchEvent.Participants.Where(p => !p.IsDeleted && p.IsReminderSet))
            {
                if (!string.IsNullOrEmpty(participant.HangfireJobId))
                {
                    _backgroundJobClient.Delete(participant.HangfireJobId);
                }
                participant.CancelReminder();
            }

            branchEvent.MarkAsDeleted();

            _branchEventRepository.Update(branchEvent);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return true;
        }
    }
}
