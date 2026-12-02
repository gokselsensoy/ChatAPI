using Application.Abstractions.Services;
using Domain.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.BranchEvents.Jobs
{
    public class EventNotificationJob : IEventNotificationJob
    {
        private readonly IBranchEventRepository _eventRepository;
        private readonly IUserDeviceTokenRepository _deviceTokenRepository;
        private readonly IPushNotificationService _pushNotificationService;

        public EventNotificationJob(
            IBranchEventRepository eventRepository,
            IUserDeviceTokenRepository deviceTokenRepository,
            IPushNotificationService pushNotificationService)
        {
            _eventRepository = eventRepository;
            _deviceTokenRepository = deviceTokenRepository;
            _pushNotificationService = pushNotificationService;
        }

        public async Task SendReminderAsync(Guid userId, Guid eventId)
        {
            var branchEvent = await _eventRepository.GetByIdWithParticipantsAsync(eventId, CancellationToken.None);
            if (branchEvent == null || branchEvent.IsDeleted)
                return;

            var endDateUtc = branchEvent.EndDate.Kind == DateTimeKind.Utc
                ? branchEvent.EndDate
                : DateTime.SpecifyKind(branchEvent.EndDate, DateTimeKind.Utc);

            if (endDateUtc <= DateTime.UtcNow)
                return;

            var participant = branchEvent.Participants
                .FirstOrDefault(p => p.UserId == userId && !p.IsDeleted);

            if (participant == null || !participant.IsAttending || !participant.IsReminderSet)
                return;

            var tokens = await _deviceTokenRepository.GetActiveTokensByUserIdsAsync(
                new[] { userId },
                CancellationToken.None);

            if (tokens.Count == 0)
                return;

            var startDateUtc = branchEvent.StartDate.Kind == DateTimeKind.Utc
                ? branchEvent.StartDate
                : DateTime.SpecifyKind(branchEvent.StartDate, DateTimeKind.Utc);

            var remainingMinutes = (int)Math.Round((startDateUtc - DateTime.UtcNow).TotalMinutes);

            string title = "Etkinlik Başlamak Üzere! ⏰";
            string body = remainingMinutes switch
            {
                <= 1 => $"'{branchEvent.Title}' etkinliği başlamak üzere. Yerin hazır mı?",
                < 55 => $"'{branchEvent.Title}' etkinliği {remainingMinutes} dakika sonra başlıyor. Yerin hazır mı?",
                _ => $"'{branchEvent.Title}' etkinliği 1 saat sonra başlıyor. Yerin hazır mı?"
            };

            var pushMessage = new PushMessage
            {
                Title = title,
                Body = body,
                Data = new Dictionary<string, string>
                {
                    ["type"] = "event_reminder",
                    ["eventId"] = branchEvent.Id.ToString(),
                    ["branchId"] = branchEvent.BranchId.ToString()
                }
            };

            await _pushNotificationService.SendToTokensAsync(
                tokens,
                pushMessage,
                CancellationToken.None);
        }
    }
}
