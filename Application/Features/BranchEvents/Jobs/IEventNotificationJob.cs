using System;
using System.Threading.Tasks;

namespace Application.Features.BranchEvents.Jobs
{
    public interface IEventNotificationJob
    {
        Task SendReminderAsync(Guid userId, Guid eventId);
    }
}
