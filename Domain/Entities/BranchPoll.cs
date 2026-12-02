using Domain.Exceptions;
using Domain.SeedWork;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Domain.Entities
{
    public class BranchPoll : Entity, IAggregateRoot
    {
        public Guid BranchId { get; private set; }
        public string CategoryLabel { get; private set; }
        public string Question { get; private set; }
        public string Subtitle { get; private set; }
        public DateTime ClosesAt { get; private set; }
        public bool IsProximityVerified { get; private set; }

        public Branch? Branch { get; private set; }

        private readonly List<BranchPollOption> _options = new();
        public IReadOnlyCollection<BranchPollOption> Options => _options.AsReadOnly();

        private readonly List<BranchPollVote> _votes = new();
        public IReadOnlyCollection<BranchPollVote> Votes => _votes.AsReadOnly();

        private BranchPoll() { }

        public static BranchPoll Create(
            Guid branchId,
            string categoryLabel,
            string question,
            string? subtitle,
            DateTime closesAt,
            bool isProximityVerified,
            IEnumerable<string> optionLabels)
        {
            if (branchId == Guid.Empty)
                throw new BranchPollDomainException("Oylama bir şubeye bağlı olmalıdır.");

            if (string.IsNullOrWhiteSpace(categoryLabel))
                throw new BranchPollDomainException("Kategori etiketi boş olamaz.");

            if (string.IsNullOrWhiteSpace(question))
                throw new BranchPollDomainException("Oylama sorusu boş olamaz.");

            if (closesAt <= DateTime.UtcNow)
                throw new BranchPollDomainException("Oylama kapanış zamanı gelecekte olmalıdır.");

            var normalizedLabels = (optionLabels ?? Enumerable.Empty<string>())
                .Where(label => !string.IsNullOrWhiteSpace(label))
                .Select(label => label.Trim())
                .ToList();

            if (normalizedLabels.Count < 2)
                throw new BranchPollDomainException("En az 2 geçerli seçenek girilmelidir.");

            var poll = new BranchPoll
            {
                Id = Guid.NewGuid(),
                BranchId = branchId,
                CategoryLabel = categoryLabel.Trim(),
                Question = question.Trim(),
                Subtitle = subtitle?.Trim() ?? string.Empty,
                ClosesAt = closesAt,
                IsProximityVerified = isProximityVerified,
                CreatedDate = DateTime.UtcNow,
                IsActive = true,
                IsDeleted = false
            };

            for (var index = 0; index < normalizedLabels.Count; index++)
            {
                poll._options.Add(BranchPollOption.Create(poll.Id, normalizedLabels[index], index));
            }

            return poll;
        }

        public Guid? CastOrToggleVote(Guid userId, Guid optionId)
        {
            if (userId == Guid.Empty)
                throw new BranchPollDomainException("Kullanıcı kimliği geçersiz.");

            if (IsDeleted || !IsActive || ClosesAt <= DateTime.UtcNow)
                throw new BranchPollDomainException("Bu oylama sona ermiş veya aktif değil.");

            if (!_options.Any(o => o.Id == optionId))
                throw new BranchPollDomainException("Seçilen şık bu oylamaya ait değil.");

            var existingVote = _votes.FirstOrDefault(v => v.UserId == userId);
            if (existingVote != null)
            {
                if (existingVote.OptionId == optionId)
                {
                    _votes.Remove(existingVote);
                    UpdatedDate = DateTime.UtcNow;
                    return null;
                }

                existingVote.ChangeOption(optionId);
                UpdatedDate = DateTime.UtcNow;
                return optionId;
            }

            var newVote = BranchPollVote.Create(Id, optionId, userId);
            _votes.Add(newVote);
            UpdatedDate = DateTime.UtcNow;
            return optionId;
        }

        public void MarkAsDeleted()
        {
            IsDeleted = true;
            IsActive = false;
            UpdatedDate = DateTime.UtcNow;
        }
    }
}
